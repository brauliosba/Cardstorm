using System;
using Cardstorm.Core;
using UnityEngine;

namespace Cardstorm.Player
{
    public enum HitKind { Contact, Projectile }

    [RequireComponent(typeof(CircleCollider2D))]
    public class PlayerHealth : MonoBehaviour
    {
        [Tooltip("Vida máxima.")]
        [SerializeField] float maxHealth = 100f;

        [Tooltip("Invulnerabilidad tras recibir un golpe.")]
        [SerializeField] float invulnerabilityTime = 0.5f;

        [Tooltip("Intervalo del parpadeo durante la invulnerabilidad.")]
        [SerializeField] float blinkInterval = 0.08f;

        [SerializeField] SpriteRenderer[] blinkRenderers;

        [Tooltip("Fracción de la vida máxima con la que se revive.")]
        [SerializeField, Range(0.05f, 1f)] float reviveHealthFraction = 0.5f;

        [Tooltip("Invulnerabilidad tras revivir.")]
        [SerializeField] float reviveInvulnerability = 2f;

        // Margen sobre el radio del collider para detectar el contacto.
        const float ContactMargin = 0.05f;

        readonly Collider2D[] contacts = new Collider2D[16];
        ContactFilter2D enemyFilter;
        CircleCollider2D body;
        float invulnerableUntil;
        float shieldGuardUntil;
        float maxHealthBonus;
        Shield shield;

        public float BaseMaxHealth => maxHealth;
        public float MaxHealth => maxHealth + maxHealthBonus;
        public float Current { get; private set; }

        // Bonificación de la carta Vitalidad. Si la vida máxima baja, la vida actual se ajusta.
        public float MaxHealthBonus
        {
            get => maxHealthBonus;
            set
            {
                maxHealthBonus = value;
                Current = Mathf.Min(Current, MaxHealth);
            }
        }

        // Vida por segundo (carta Regeneración). Avanza con Time.deltaTime, así que se para con la pausa.
        public float RegenPerSecond { get; set; }

        // Último golpe que quitó vida: id del enemigo y tipo. null si nadie le ha dado.
        public string LastHitSourceId { get; private set; }
        public HitKind LastHitKind { get; private set; }

        // «rondador:contacto», «tirador:proyectil»…
        public string LastDamageCause => LastHitSourceId == null ? null
            : LastHitSourceId + (LastHitKind == HitKind.Projectile ? ":proyectil" : ":contacto");
        public bool IsDead { get; private set; }

        // Veces que puede revivir en esta partida (árbol de desbloqueos). ResetHealth no las toca.
        public int Revives { get; set; }

        // Truco de depuración (F6)
        public bool GodMode { get; set; }

        public bool IsInvulnerable => Time.time < invulnerableUntil;

        public float ShieldAmount => shield.Amount;
        public float ShieldFraction => shield.Fraction;
        public float ShieldRemaining => shield.Remaining;
        public bool HasShield => shield.Active;

        // Tras un golpe absorbido entero se ignoran los siguientes durante un momento, sin parpadeo.
        bool IsShieldGuarded => Time.time < shieldGuardUntil;

        public event Action<float> Damaged;
        public event Action Died;
        public event Action Revived;
        public event Action ShieldGranted;
        public event Action ShieldHit;
        public event Action ShieldBroken;

        void Awake()
        {
            body = GetComponent<CircleCollider2D>();
            enemyFilter = new ContactFilter2D { useTriggers = false };
            enemyFilter.SetLayerMask(Layers.EnemyMask);
            // Los que empiezan apagados (el círculo del greybox si hay sprite) no parpadean.
            if (blinkRenderers == null || blinkRenderers.Length == 0)
                blinkRenderers = Array.FindAll(GetComponentsInChildren<SpriteRenderer>(), r => r.enabled);
            Current = maxHealth;
        }

        void OnEnable() => DamageEvents.EnemyDamaged += OnEnemyDamaged;
        void OnDisable() => DamageEvents.EnemyDamaged -= OnEnemyDamaged;

        // Gema Vampírica: cada enemigo dañado cura.
        void OnEnemyDamaged(DamageSource source, float dealt, float overkill, bool killed)
        {
            if (dealt > 0f && source.HealPerHit > 0f) Heal(source.HealPerHit);
        }

        void FixedUpdate()
        {
            if (IsDead || IsInvulnerable || IsShieldGuarded) return;

            float radius = body.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.y) + ContactMargin;
            int count = Physics2D.OverlapCircle(transform.position, radius, enemyFilter, contacts);
            for (int i = 0; i < count; i++)
            {
                // Sin daño (un jefe que huye) no cuenta como golpe.
                if (contacts[i].TryGetComponent(out IContactDamageSource source) && source.ContactDamage > 0f)
                {
                    TakeDamage(source.ContactDamage, source.SourceId, HitKind.Contact);
                    break;  // Un solo golpe por contacto; después, invulnerabilidad.
                }
            }
        }

        void Update()
        {
            if (RegenPerSecond > 0f) Heal(RegenPerSecond * Time.deltaTime);
            shield.Tick(Time.deltaTime);

            float interval = blinkInterval * GameSettings.Current.BlinkIntervalScale;
            bool visible = !IsInvulnerable || Mathf.FloorToInt((invulnerableUntil - Time.time) / interval) % 2 == 0;
            for (int i = 0; i < blinkRenderers.Length; i++)
                blinkRenderers[i].enabled = visible;
        }

        public void TakeDamage(float amount, string sourceId = null, HitKind kind = HitKind.Contact)
        {
            if (IsDead || IsInvulnerable || IsShieldGuarded || GodMode || amount <= 0f) return;

            if (shield.Active)
            {
                amount = shield.Absorb(amount);
                if (shield.Active) ShieldHit?.Invoke();
                else ShieldBroken?.Invoke();

                // Absorbido entero: protección sin parpadeo para que el contacto no vacíe el escudo de golpe.
                if (amount <= 0f)
                {
                    shieldGuardUntil = Time.time + invulnerabilityTime;
                    return;
                }
            }

            Current = Mathf.Max(0f, Current - amount);
            if (sourceId != null)
            {
                LastHitSourceId = sourceId;
                LastHitKind = kind;
            }
            invulnerableUntil = Time.time + invulnerabilityTime;
            Damaged?.Invoke(amount);

            if (Current <= 0f && Revives > 0)
            {
                Revive();
                return;
            }

            if (Current <= 0f)
            {
                IsDead = true;
                Died?.Invoke();
            }
        }

        void Revive()
        {
            Revives--;
            Current = MaxHealth * reviveHealthFraction;
            invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + reviveInvulnerability);
            shield.Clear();
            Revived?.Invoke();
        }

        // Sin pasar de la vida máxima. No resucita.
        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f) return;
            Current = Mathf.Min(MaxHealth, Current + amount);
        }

        // Invulnerabilidad sin recibir daño (Esquivar). Si ya había una más larga, se conserva.
        public void GrantInvulnerability(float seconds)
        {
            if (seconds <= 0f) return;
            invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + seconds);
        }

        // Carta Escudo. Si ya hay uno, se queda el mayor y se renueva la duración.
        public void GrantShield(float amount, float duration)
        {
            if (IsDead) return;
            shield.Grant(amount, duration);
            if (shield.Active) ShieldGranted?.Invoke();
        }

        public void ResetHealth()
        {
            Current = MaxHealth;
            IsDead = false;
            LastHitSourceId = null;
            invulnerableUntil = 0f;
            shieldGuardUntil = 0f;
            shield.Clear();
        }
    }
}

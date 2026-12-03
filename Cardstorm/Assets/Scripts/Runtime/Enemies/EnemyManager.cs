using System;
using System.Collections.Generic;
using Cardstorm.CameraRig;
using Cardstorm.Combat;
using Cardstorm.Core;
using Cardstorm.Navigation;
using Cardstorm.Pooling;
using Cardstorm.Spawning;
using UnityEngine;

namespace Cardstorm.Enemies
{
    // Gestor central: mueve a todos los enemigos activos en un único FixedUpdate y lleva los recuentos.
    public class EnemyManager : MonoBehaviour
    {
        [SerializeField] Transform player;
        [SerializeField] EnemyPool pool;
        [SerializeField] FlowFieldProvider flowField;
        [Tooltip("Para los disparos de los tiradores. Si se deja vacío, se busca en la escena.")]
        [SerializeField] ProjectileManager projectiles;
        [Tooltip("Para que las invocaciones no caigan en obstáculos. Si se deja vacío, se busca en la escena.")]
        [SerializeField] MapBounds map;
        [Tooltip("Para los rayos del jefe. Si se deja vacío, se busca en la escena.")]
        [SerializeField] ZoneManager zones;

        [Header("Muerte")]
        [Tooltip("Nube al morir. Dibujada para un enemigo de 1 u: se escala con el diámetro.")]
        [SerializeField] ParticleSystem deathVfx;
        [Tooltip("Trozos al morir, teñidos con el deathColor del enemigo.")]
        [SerializeField] ParticleSystem deathChunksVfx;
        [Tooltip("Si se deja vacío, se busca en la escena.")]
        [SerializeField] VfxManager vfx;
        [Tooltip("Si se deja vacío, se busca en la escena.")]
        [SerializeField] CameraShake cameraShake;

        [Header("Cambio de fase del jefe")]
        [Tooltip("Sacudida de cámara al cambiar de fase. 0 = ninguna.")]
        [SerializeField, Min(0f)] float phaseShake = 0.5f;
        [SerializeField, Min(0f)] float phaseShakeDuration = 0.4f;

        [Header("Despawn de seguridad")]
        [Tooltip("Si un enemigo pasa más de despawnTime segundos a más de esta distancia del jugador, se recicla.")]
        [SerializeField, Min(1f)] float despawnDistance = 60f;
        [SerializeField, Min(0f)] float despawnTime = 5f;

        // Segundos entre parpadeos durante el aviso de la embestida.
        const float ChargeBlinkInterval = 0.1f;

        // El polvo de la embestida sale a esta fracción del radio por detrás del centro.
        const float ChargeTrailBack = 0.85f;

        // Hueco entre el borde de una zona de tormenta y el jugador al aparecer.
        const float StormClearance = 1f;

        readonly List<Enemy> active = new(600);
        readonly Dictionary<EnemyDefinition, int> aliveByType = new();
        SpawnPositionPicker picker;

        public event Action<Enemy> EnemySpawned;
        public event Action<Enemy, Vector2> EnemyKilled;
        public event Action<Enemy> EnemyDespawned;
        // Un jefe empieza el aviso de un ataque (invocar, anillo o embestida).
        public event Action<Enemy, BossPattern> BossWindupStarted;
        // Un jefe entra en una fase nueva (0 = la primera, que no avisa).
        public event Action<Enemy, int> BossPhaseChanged;

        public int AliveCount => active.Count;
        public int TotalSpawned { get; private set; }
        public int TotalKilled { get; private set; }
        public int TotalDespawned { get; private set; }
        public IReadOnlyDictionary<EnemyDefinition, int> AliveByType => aliveByType;
        public IReadOnlyList<Enemy> Active => active;
        public EnemyPool Pool => pool;
        public Transform Player => player;

        void Awake()
        {
            if (projectiles == null) projectiles = FindFirstObjectByType<ProjectileManager>();
            if (map == null) map = FindFirstObjectByType<MapBounds>();
            if (zones == null) zones = FindFirstObjectByType<ZoneManager>();
            if (vfx == null) vfx = FindFirstObjectByType<VfxManager>();
            if (cameraShake == null) cameraShake = FindFirstObjectByType<CameraShake>();
        }

        void Start()
        {
            if (map != null) picker = new SpawnPositionPicker(map.Rect, Layers.ObstacleMask);
        }

        public int AliveOf(EnemyDefinition definition) => aliveByType.TryGetValue(definition, out int n) ? n : 0;

        public Enemy Spawn(EnemyDefinition definition, Vector2 position, float reinforcement = 1f)
        {
            var enemy = pool.Get(definition);
            enemy.Activate(definition, position, reinforcement);
            enemy.Manager = this;
            enemy.ActiveIndex = active.Count;
            active.Add(enemy);
            aliveByType[definition] = AliveOf(definition) + 1;
            TotalSpawned++;
            EnemySpawned?.Invoke(enemy);
            return enemy;
        }

        // Lo llama Enemy al llegar a 0 de vida.
        internal void NotifyKilled(Enemy enemy)
        {
            Vector2 position = enemy.Body.position;
            TotalKilled++;
            // Sus rayos y zonas no siguen dañando durante la muerte.
            if (enemy.IsBoss && zones != null) zones.ClearHostile();
            EnemyKilled?.Invoke(enemy, position);
            PlayDeathVfx(enemy, position);
            Remove(enemy);
        }

        // Lo llama Enemy al cruzar un umbral de vida. Corta el patrón en curso y empieza la pausa del cambio.
        internal void NotifyPhaseChanged(Enemy enemy, int phase)
        {
            var p = enemy.Definition.PhaseAt(phase);
            enemy.Charge.Reset();
            enemy.HideChargeTelegraph();
            enemy.SetBlink(false);
            enemy.PhaseTransitionTimer = p != null ? p.transitionPause : 0f;
            if (!enemy.IsChangingPhase) EndPhaseChange(enemy);

            if (phaseShake > 0f && cameraShake != null) cameraShake.AddShake(phaseShake, phaseShakeDuration);
            BossPhaseChanged?.Invoke(enemy, phase);
        }

        void EndPhaseChange(Enemy enemy)
        {
            enemy.PhaseTransitionTimer = 0f;
            enemy.SetBlink(false);
            enemy.Patterns.Reset(enemy.Definition.PatternSettingsFor(enemy.Phase));
        }

        // Los jefes llevan su propia muerte: escalada a su tamaño, la común queda demasiado gruesa.
        void PlayDeathVfx(Enemy enemy, Vector2 position)
        {
            var definition = enemy.Definition;
            if (definition.deathShake > 0f && cameraShake != null)
                cameraShake.AddShake(definition.deathShake, definition.deathShakeDuration);
            if (vfx == null) return;
            if (definition.deathVfx != null)
            {
                vfx.Burst(definition.deathVfx, position);
                return;
            }
            if (enemy.IsBoss) return;
            float scale = enemy.Radius * 2f;
            vfx.Burst(deathChunksVfx, position, scale: scale, tint: enemy.Definition.deathColor);
            vfx.Burst(deathVfx, position, scale: scale);
        }

        // Recicla sin contar como muerte.
        public void Despawn(Enemy enemy)
        {
            TotalDespawned++;
            EnemyDespawned?.Invoke(enemy);
            Remove(enemy);
        }

        public void DespawnAll()
        {
            for (int i = active.Count - 1; i >= 0; i--)
                Despawn(active[i]);
        }

        void FixedUpdate()
        {
            if (player == null) return;

            Vector2 playerPos = player.position;
            float dt = Time.fixedDeltaTime;
            float despawnDistanceSqr = despawnDistance * despawnDistance;

            // Hacia atrás: Despawn intercambia con el último y no se salta ninguno.
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var enemy = active[i];
                var body = enemy.Body;
                Vector2 pos = body.position;

                bool boss = enemy.IsBoss;
                if (!boss && (playerPos - pos).sqrMagnitude > despawnDistanceSqr)
                {
                    enemy.FarTimer += dt;
                    if (enemy.FarTimer > despawnTime)
                    {
                        Despawn(enemy);
                        continue;
                    }
                }
                else
                {
                    enemy.FarTimer = 0f;
                }

                if (enemy.FlashTimer > 0f)
                {
                    enemy.FlashTimer -= dt;
                    if (enemy.FlashTimer <= 0f) enemy.RestoreColor();
                }

                enemy.TickSlow(dt);

                if (enemy.IsRetreating)
                {
                    if (Retreat(enemy, pos, playerPos, dt)) Despawn(enemy);
                    continue;
                }

                // Cambio de fase: quieto, parpadeando y sin recibir daño.
                if (enemy.IsChangingPhase)
                {
                    enemy.PhaseTransitionTimer -= dt;
                    body.linearVelocity = Vector2.zero;
                    if (enemy.IsChangingPhase) enemy.SetBlink((int)(enemy.PhaseTransitionTimer / ChargeBlinkInterval) % 2 == 0);
                    else EndPhaseChange(enemy);
                    continue;
                }

                Vector2 chaseDir = flowField != null && !boss ? flowField.GetDirection(pos) : (playerPos - pos).normalized;

                var behaviour = enemy.Definition.behaviour;
                if (behaviour == EnemyBehaviour.KeepDistance)
                    body.linearVelocity = KeepDistance(enemy, pos, playerPos, chaseDir, dt);
                else if (behaviour == EnemyBehaviour.Charge)
                    body.linearVelocity = Charge(enemy, pos, playerPos, chaseDir, dt);
                else if (behaviour == EnemyBehaviour.Patterns)
                    body.linearVelocity = Patterns(enemy, pos, playerPos, chaseDir, dt);
                else
                    body.linearVelocity = chaseDir * enemy.CurrentSpeed;
            }
        }

        // Se aleja del jugador y se desvanece. Devuelve true al terminar.
        bool Retreat(Enemy enemy, Vector2 pos, Vector2 playerPos, float dt)
        {
            enemy.RetreatTimer += dt;
            enemy.SetFade(1f - enemy.RetreatTimer / enemy.RetreatDuration);

            Vector2 away = pos - playerPos;
            float distance = away.magnitude;
            enemy.Body.linearVelocity = distance > 1e-4f ? away / distance * enemy.RetreatSpeed : Vector2.zero;
            return enemy.RetreatFinished;
        }

        // Persigue y alterna los patrones de su fase. Quieto y parpadeando durante cada aviso.
        Vector2 Patterns(Enemy enemy, Vector2 pos, Vector2 playerPos, Vector2 chaseDir, float dt)
        {
            var def = enemy.Definition;
            var patterns = enemy.Patterns;
            var settings = def.PatternSettingsFor(enemy.Phase);

            // La embestida del patrón solo avanza mientras dura: en Approach empezaría sola.
            bool chargeFinished = enemy.Charge.State == ChargeState.Approach;
            if (patterns.State == PatternState.Busy && !chargeFinished)
                return Charge(enemy, pos, playerPos, chaseDir, dt);

            switch (patterns.Step(dt, chargeFinished, settings))
            {
                case PatternAction.StartWindup:
                    BossWindupStarted?.Invoke(enemy, patterns.Current);
                    if (patterns.Current == BossPattern.Ring && vfx != null) vfx.Burst(def.ringWindupVfx, pos);
                    break;

                case PatternAction.StartCharge:
                    BossWindupStarted?.Invoke(enemy, BossPattern.Charge);
                    Vector2 toPlayer = playerPos - pos;
                    float distance = toPlayer.magnitude;
                    enemy.ChargeDirection = distance > 1e-4f ? toPlayer / distance : Vector2.right;
                    enemy.Charge.Begin();
                    enemy.ShowChargeTelegraph(enemy.ChargeDirection, def.chargeDistance + def.radius, 0f);
                    enemy.SetBlink(true);
                    return Vector2.zero;

                case PatternAction.Fire:
                    enemy.SetBlink(false);
                    if (patterns.Current == BossPattern.Summon) Summon(enemy, pos, playerPos);
                    else if (patterns.Current == BossPattern.Ring) Ring(enemy, pos);
                    else if (patterns.Current == BossPattern.Strike) Strike(enemy, playerPos);
                    else if (patterns.Current == BossPattern.Storm) Storm(enemy, playerPos);
                    return Vector2.zero;
            }

            if (patterns.State == PatternState.Windup)
            {
                float elapsed = patterns.WindupProgress * settings.WindupOf(patterns.Current);
                enemy.SetBlink((int)(elapsed / ChargeBlinkInterval) % 2 == 0);
                return Vector2.zero;
            }
            return chaseDir * enemy.CurrentSpeed;
        }

        // Enemigos en círculo alrededor del jefe, con un desfase al azar y fuera de los obstáculos.
        // Se añaden al final de active: el bucle hacia atrás no los mueve en este paso.
        void Summon(Enemy boss, Vector2 pos, Vector2 playerPos)
        {
            var def = boss.Definition;
            var summon = def.summonDefinition;
            int count = def.SummonCountFor(boss.Phase);
            if (summon == null || count <= 0) return;

            float distance = def.radius + def.summonRadius;
            float step = 2f * Mathf.PI / count;
            float phase = UnityEngine.Random.value * step;
            for (int i = 0; i < count; i++)
            {
                float angle = phase + i * step;
                Vector2 point = pos + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
                if (picker != null) point = picker.Resolve(point, summon.radius, playerPos);
                Spawn(summon, point);
            }
        }

        // Proyectiles repartidos en 360° desde el borde. Cada anillo gira medio hueco respecto al anterior.
        void Ring(Enemy boss, Vector2 pos)
        {
            var def = boss.Definition;
            int count = def.RingCountFor(boss.Phase);
            if (projectiles == null || count <= 0) return;
            if (vfx != null) vfx.Burst(def.ringFireVfx, pos);

            float step = 2f * Mathf.PI / count;
            float start = boss.RingTurn;
            boss.RingTurn = (start + step * 0.5f) % step;
            for (int i = 0; i < count; i++)
            {
                float angle = start + i * step;
                Vector2 dir = new(Mathf.Cos(angle), Mathf.Sin(angle));
                projectiles.LaunchHostile(pos + dir * (def.radius + def.ringRadius), dir, def.ringSpeed,
                    def.ringRange, def.ringRadius, def.ringDamage, def.ringColor, def.id, def.ringLook);
            }
        }

        // Rayos con aviso en el suelo: uno donde está el jugador y el resto a su alrededor.
        // Son zonas hostiles de un solo tic: el escudo y la invulnerabilidad los paran como cualquier golpe.
        void Strike(Enemy boss, Vector2 playerPos)
        {
            var def = boss.Definition;
            if (zones == null || def.strikeCount <= 0) return;

            float phase = UnityEngine.Random.value * 2f * Mathf.PI;
            float scale = def.strikeRadius / def.strikeVfxRadius;
            for (int i = 0; i < def.strikeCount; i++)
            {
                StrikeLayout.Offset(i, def.strikeCount, def.strikeSpread, phase, out float x, out float y);
                zones.PlaceHostile(playerPos + new Vector2(x, y), def.strikeRadius, 0f, 1f, def.strikeDamage,
                    def.strikeColor, def.id, def.strikeWarning, def.strikeVfx, scale);
            }
        }

        // Zonas que dañan un rato alrededor del jugador: le quitan espacio sin cerrarlo.
        // Nunca aparecen encima de él ni fuera del mapa; una zona sin sitio no sale.
        void Storm(Enemy boss, Vector2 playerPos)
        {
            var def = boss.Definition;
            if (zones == null || def.stormCount <= 0) return;

            var rect = map != null ? map.Rect : new Rect(-1e5f, -1e5f, 2e5f, 2e5f);
            float phase = UnityEngine.Random.value * 2f * Mathf.PI;
            float scale = def.stormRadius / def.stormVfxRadius;
            for (int i = 0; i < def.stormCount; i++)
            {
                if (!StormLayout.Center(i, def.stormCount, playerPos.x, playerPos.y, def.stormDistance, def.stormRadius,
                        StormClearance, rect.xMin, rect.yMin, rect.xMax, rect.yMax, phase, out float x, out float y))
                    continue;
                zones.PlaceHostile(new Vector2(x, y), def.stormRadius, def.stormDuration, def.stormTickInterval,
                    def.stormTickDamage, def.stormColor, def.id, def.stormWarning, def.stormVfx, scale);
            }
        }

        // Persigue; cerca del jugador y con línea de visión se para, avisa y embiste en línea recta.
        Vector2 Charge(Enemy enemy, Vector2 pos, Vector2 playerPos, Vector2 chaseDir, float dt)
        {
            var def = enemy.Definition;
            var charge = enemy.Charge;
            var settings = def.ChargeSettings;
            Vector2 toPlayer = playerPos - pos;
            float distance = toPlayer.magnitude;
            var before = charge.State;
            float chargeSpeed = settings.Speed * enemy.SlowFactor;

            // La línea de visión solo se comprueba cuando puede empezar el aviso.
            bool clearPath = before == ChargeState.Approach && charge.Cooldown <= 0f
                && distance <= settings.TriggerRange
                && !Physics2D.Linecast(pos, playerPos, Layers.ObstacleMask);

            // Mira el tramo de este paso: si hay un obstáculo delante, se para contra él.
            bool blocked = before == ChargeState.Charging && !enemy.IsBoss
                && Physics2D.CircleCast(pos, def.radius, enemy.ChargeDirection, chargeSpeed * dt, Layers.ObstacleMask);

            var state = charge.Step(dt, distance, clearPath, blocked, settings, enemy.SlowFactor);

            if (state == ChargeState.Windup && before != ChargeState.Windup)
                enemy.ChargeDirection = distance > 1e-4f ? toPlayer / distance : Vector2.right;

            switch (state)
            {
                case ChargeState.Windup:
                    enemy.ShowChargeTelegraph(enemy.ChargeDirection, def.chargeDistance + def.radius,
                        charge.WindupProgress(settings));
                    enemy.SetBlink((int)(charge.Timer / ChargeBlinkInterval) % 2 == 0);
                    return Vector2.zero;

                case ChargeState.Charging:
                    if (before == ChargeState.Windup)
                    {
                        enemy.HideChargeTelegraph();
                        enemy.SetBlink(false);
                        enemy.ChargeTrailCarry = 0f;
                    }
                    ChargeTrail(enemy, pos, chargeSpeed * dt);
                    return enemy.ChargeDirection * chargeSpeed;

                case ChargeState.Recover:
                    if (before == ChargeState.Charging && vfx != null) vfx.Burst(def.chargeStopVfx, pos);
                    return Vector2.zero;

                default:
                    return chaseDir * enemy.CurrentSpeed;
            }
        }

        // Polvo del tramo que va a recorrer, detrás del cuerpo para que salga por su espalda.
        void ChargeTrail(Enemy enemy, Vector2 pos, float step)
        {
            var prefab = enemy.Definition.chargeTrailVfx;
            if (prefab == null || vfx == null || step <= 0f) return;

            Vector2 back = pos - enemy.ChargeDirection * (enemy.Definition.radius * ChargeTrailBack);
            float carry = enemy.ChargeTrailCarry;
            vfx.Trail(prefab, back, back + enemy.ChargeDirection * step, ref carry);
            enemy.ChargeTrailCarry = carry;
        }

        // Se acerca hasta la distancia preferida, retrocede si el jugador se acerca demasiado y dispara con línea de visión.
        Vector2 KeepDistance(Enemy enemy, Vector2 pos, Vector2 playerPos, Vector2 chaseDir, float dt)
        {
            var def = enemy.Definition;
            Vector2 toPlayer = playerPos - pos;
            float distance = toPlayer.magnitude;
            Vector2 aim = distance > 1e-4f ? toPlayer / distance : Vector2.zero;

            // La línea de visión solo se comprueba cuando importa: dentro del alcance o de la zona de espera.
            bool inRange = distance <= Mathf.Max(def.fireRange, def.preferredDistance + def.distanceTolerance);
            bool clearShot = inRange && !Physics2D.Linecast(pos, playerPos, Layers.ObstacleMask);

            enemy.FireTimer -= dt;
            if (enemy.FireTimer <= 0f)
            {
                if (clearShot && distance <= def.fireRange && projectiles != null)
                {
                    Vector2 origin = pos + aim * (def.radius + def.projectileRadius);
                    projectiles.LaunchHostile(origin, aim, def.projectileSpeed, def.projectileRange,
                        def.projectileRadius, def.projectileDamage, def.projectileColor, def.id);
                    enemy.FireTimer = def.fireInterval;
                }
                else
                {
                    // Sin tiro: lo reintenta enseguida en lugar de esperar un intervalo completo.
                    enemy.FireTimer = 0.2f;
                }
            }

            // Sin línea de visión se acerca rodeando obstáculos con el flow field.
            if (!clearShot || distance > def.preferredDistance + def.distanceTolerance)
                return chaseDir * enemy.CurrentSpeed;
            if (distance < def.preferredDistance - def.distanceTolerance)
                return -aim * enemy.CurrentSpeed;
            return Vector2.zero;
        }

        // Quita en O(1) intercambiando con el último y devuelve la instancia al pool.
        void Remove(Enemy enemy)
        {
            int index = enemy.ActiveIndex;
            if (index < 0 || index >= active.Count || active[index] != enemy) return;

            int last = active.Count - 1;
            if (index != last)
            {
                active[index] = active[last];
                active[index].ActiveIndex = index;
            }
            active.RemoveAt(last);
            aliveByType[enemy.Definition] = AliveOf(enemy.Definition) - 1;
            pool.Release(enemy);
        }
    }
}

using Cardstorm.Combat;
using Cardstorm.Spawning;
using UnityEngine;
using UnityEngine.Serialization;

namespace Cardstorm.Enemies
{
    public enum EnemyShape { Circle, Square, Triangle, Diamond, Ring }

    // Chase: persigue. KeepDistance: se mantiene a distancia y dispara (Tirador).
    // Charge: embiste tras un aviso cuando el jugador está cerca (Coloso).
    // Patterns: persigue y alterna invocar, embestir y disparar un anillo (jefes).
    public enum EnemyBehaviour { Chase, KeepDistance, Charge, Patterns }

    // Enemigos que aparecen cuando el jefe entra en una fase.
    [System.Serializable]
    public class BossSupport
    {
        public EnemyDefinition definition;
        [Min(0)] public int count;
        public WaveFormation formation;
    }

    // Fase de un jefe: empieza cuando su vida baja de healthFraction.
    [System.Serializable]
    public class BossPhase
    {
        public string name;
        [Tooltip("Empieza cuando la vida baja de esta fracción. En la primera fase se ignora.")]
        [Range(0f, 1f)] public float healthFraction = 1f;
        [Tooltip("Segundos entre el inicio de un patrón y el del siguiente.")]
        [Min(0.5f)] public float patternInterval = 8f;
        [Tooltip("Patrones en orden. Vacío: invocar, embestir y anillo.")]
        public BossPattern[] order;
        [Tooltip("Proyectiles del anillo. 0: los de la definición.")]
        [Min(0)] public int ringCount;
        [Tooltip("Enemigos por invocación. 0: los de la definición.")]
        [Min(0)] public int summonCount;
        [Tooltip("Enemigos que aparecen al entrar en la fase.")]
        public BossSupport[] support;
        [Tooltip("Segundos quieto e invulnerable al entrar. En la primera fase se ignora.")]
        [Min(0f)] public float transitionPause = 1.5f;
    }

    // Datos de un tipo de enemigo. Se editan en el inspector.
    [CreateAssetMenu(fileName = "EnemyDefinition_", menuName = "Cardstorm/Enemy Definition")]
    public class EnemyDefinition : ScriptableObject
    {
        [Header("Identidad")]
        public string id;
        public string displayName;

        [Header("Combate")]
        [Min(1f)] public float maxHealth = 10f;
        [Min(0f)] public float contactDamage = 10f;

        [Header("Recompensas")]
        [Tooltip("Experiencia al morir. Se multiplica por el refuerzo del tramo.")]
        [Min(0)] public int xp = 1;
        [Tooltip("Oro de la moneda que suelta siempre. No se multiplica por el refuerzo.")]
        [Min(0)] public int coinValue = 1;
        [Tooltip("Probabilidad (0-1) de que la moneda sea un dime, que vale el doble.")]
        [FormerlySerializedAs("goldChance")]
        [Range(0f, 1f)] public float doubleCoinChance = 0.3f;
        [Tooltip("Probabilidad (0-1) de soltar un orbe de energía.")]
        [Range(0f, 1f)] public float energyChance = 0.1f;

        [Header("Movimiento y físicas")]
        [Tooltip("Unidades/s. El jugador va a 5.")]
        [Min(0f)] public float moveSpeed = 3f;
        [Min(0.05f)] public float radius = 0.4f;
        [Min(0.01f)] public float mass = 1f;
        public EnemyBehaviour behaviour = EnemyBehaviour.Chase;

        [Header("Distancia (solo KeepDistance)")]
        [Tooltip("Distancia al jugador a la que intenta quedarse.")]
        [Min(0f)] public float preferredDistance = 6f;
        [Tooltip("Margen alrededor de la distancia preferida en el que se queda quieto.")]
        [Min(0f)] public float distanceTolerance = 1f;

        [Header("Disparo (solo KeepDistance)")]
        [Tooltip("Segundos entre disparos.")]
        [Min(0.1f)] public float fireInterval = 2f;
        [Tooltip("Solo dispara si el jugador está a esta distancia o menos y sin obstáculos en medio.")]
        [Min(0f)] public float fireRange = 9f;
        [Min(0f)] public float projectileDamage = 8f;
        [Tooltip("Unidades/s.")]
        [Min(0.1f)] public float projectileSpeed = 7f;
        [Tooltip("Distancia máxima que recorre el proyectil.")]
        [Min(0.1f)] public float projectileRange = 12f;
        [Min(0.02f)] public float projectileRadius = 0.15f;
        public Color projectileColor = new(1f, 0.55f, 0.9f, 1f);

        [Header("Embestida (solo Charge)")]
        [Tooltip("Empieza el aviso si el jugador está a esta distancia o menos y sin obstáculos en medio.")]
        [Min(0f)] public float chargeTriggerRange = 6f;
        [Tooltip("Segundos de aviso: se queda quieto y muestra la trayectoria.")]
        [Min(0f)] public float chargeWindup = 0.9f;
        [Tooltip("Unidades/s durante la embestida.")]
        [Min(0.1f)] public float chargeSpeed = 12f;
        [Tooltip("Recorrido máximo de la embestida.")]
        [Min(0.1f)] public float chargeDistance = 9f;
        [Tooltip("Segundos quieto después de embestir.")]
        [Min(0f)] public float chargeRecover = 0.6f;
        [Tooltip("Segundos desde el final de la recuperación hasta que puede volver a avisar.")]
        [Min(0f)] public float chargeCooldown = 3f;
        [Tooltip("Polvo que deja mientras embiste. Su Rate over Distance marca cada cuánto.")]
        public ParticleSystem chargeTrailVfx;
        [Tooltip("Al frenar la embestida.")]
        public ParticleSystem chargeStopVfx;

        public ChargeSettings ChargeSettings =>
            new(chargeTriggerRange, chargeWindup, chargeSpeed, chargeDistance, chargeRecover, chargeCooldown);

        [Header("Patrones (solo Patterns)")]
        [Tooltip("Segundos entre el inicio de un patrón y el del siguiente.")]
        [Min(0.5f)] public float patternInterval = 8f;
        [Tooltip("Segundos desde que aparece hasta el primer patrón.")]
        [Min(0f)] public float patternFirstDelay = 3f;
        [Tooltip("Enemigo que invoca. Vacío o summonCount 0: no invoca.")]
        public EnemyDefinition summonDefinition;
        [Tooltip("Enemigos por invocación.")]
        [Min(0)] public int summonCount = 8;
        [Tooltip("Distancia a su borde a la que aparecen.")]
        [Min(0f)] public float summonRadius = 1.5f;
        [Tooltip("Segundos de aviso antes de invocar.")]
        [Min(0f)] public float summonWindup = 0.6f;
        [Tooltip("Proyectiles del anillo. 0: no dispara anillos.")]
        [Min(0)] public int ringCount = 16;
        [Tooltip("Segundos de aviso antes del anillo.")]
        [Min(0f)] public float ringWindup = 0.8f;
        [Min(0f)] public float ringDamage = 10f;
        [Tooltip("Unidades/s.")]
        [Min(0.1f)] public float ringSpeed = 5f;
        [Tooltip("Distancia máxima que recorre cada proyectil.")]
        [Min(0.1f)] public float ringRange = 14f;
        [Min(0.02f)] public float ringRadius = 0.2f;
        public Color ringColor = new(0.2f, 0.75f, 0.647f, 1f);
        [Tooltip("Aspecto de los proyectiles del anillo. Vacío: el círculo de ringColor.")]
        public ProjectileVfx ringLook;
        [Tooltip("Durante el aviso del anillo. Dura ringWindup.")]
        public ParticleSystem ringWindupVfx;
        [Tooltip("Al soltar el anillo.")]
        public ParticleSystem ringFireVfx;

        [Tooltip("Rayos por patrón: uno sobre el jugador y el resto en un anillo. Solo salen si Strike está en el orden de la fase.")]
        [Min(1)] public int strikeCount = 5;
        [Tooltip("Distancia al jugador del anillo de rayos.")]
        [Min(0f)] public float strikeSpread = 3f;
        [Min(0.1f)] public float strikeRadius = 1.5f;
        [Min(0f)] public float strikeDamage = 15f;
        [Tooltip("Segundos de aviso en el suelo antes de cada rayo.")]
        [Min(0f)] public float strikeWarning = 1f;
        [Tooltip("Impacto del rayo. Vacío: el círculo del color.")]
        public ParticleSystem strikeVfx;
        [Tooltip("Radio para el que está dibujado el VFX: se escala con strikeRadius.")]
        [Min(0.1f)] public float strikeVfxRadius = 1.5f;
        public Color strikeColor = new(0.2f, 0.75f, 0.647f, 1f);

        [Tooltip("Zonas por patrón, repartidas alrededor del jugador. Solo salen si Storm está en el orden de la fase.")]
        [Min(1)] public int stormCount = 3;
        [Tooltip("Distancia del jugador al centro de cada zona. Nunca aparecen encima de él.")]
        [Min(0f)] public float stormDistance = 5f;
        [Min(0.1f)] public float stormRadius = 3f;
        [Tooltip("Segundos de aviso en el suelo antes del primer tic.")]
        [Min(0f)] public float stormWarning = 1f;
        [Tooltip("Segundos que daña cada zona tras el aviso.")]
        [Min(0.1f)] public float stormDuration = 8f;
        [Min(0.05f)] public float stormTickInterval = 0.5f;
        [Tooltip("Daño por tic al jugador si está dentro.")]
        [Min(0f)] public float stormTickDamage = 8f;
        [Tooltip("Bucle de la zona. Vacío: el círculo del color late en cada tic.")]
        public ParticleSystem stormVfx;
        [Tooltip("Radio para el que está dibujado el VFX: se escala con stormRadius.")]
        [Min(0.1f)] public float stormVfxRadius = 3f;
        public Color stormColor = new(0.2f, 0.75f, 0.647f, 1f);

        public PatternSettings PatternSettings =>
            new(patternInterval, patternFirstDelay, summonWindup, ringWindup,
                summonEnabled: summonDefinition != null && summonCount > 0, ringEnabled: ringCount > 0);

        [Header("Fases (solo Patterns)")]
        [Tooltip("Vacío: una sola fase con los valores de Patrones.")]
        public BossPhase[] phases;
        [Tooltip("Segundos desde el cambio de fase hasta su primer patrón.")]
        [Min(0f)] public float phaseFirstDelay = 1f;

        public bool HasPhases => phases != null && phases.Length > 0;

        // Sin fases, null.
        public BossPhase PhaseAt(int phase) => HasPhases ? phases[Mathf.Clamp(phase, 0, phases.Length - 1)] : null;

        // Para BossPhaseLogic. Sin fases, null.
        public float[] PhaseThresholds()
        {
            if (!HasPhases) return null;
            var thresholds = new float[phases.Length];
            for (int i = 0; i < phases.Length; i++) thresholds[i] = phases[i].healthFraction;
            return thresholds;
        }

        public int RingCountFor(int phase)
        {
            var p = PhaseAt(phase);
            return p != null && p.ringCount > 0 ? p.ringCount : ringCount;
        }

        public int SummonCountFor(int phase)
        {
            var p = PhaseAt(phase);
            return p != null && p.summonCount > 0 ? p.summonCount : summonCount;
        }

        // Sin fases, los mismos que PatternSettings.
        public PatternSettings PatternSettingsFor(int phase)
        {
            var p = PhaseAt(phase);
            if (p == null) return PatternSettings;
            return new(p.patternInterval, phase == 0 ? patternFirstDelay : phaseFirstDelay, summonWindup, ringWindup,
                summonEnabled: summonDefinition != null && SummonCountFor(phase) > 0,
                ringEnabled: RingCountFor(phase) > 0, order: p.order);
        }

        [Header("Jefe")]
        [Tooltip("Un jefe no se recicla por distancia, atraviesa los obstáculos y persigue en línea recta.")]
        public bool isBoss;

        [Header("Aspecto")]
        [Tooltip("Se distinguen por forma además de por color.")]
        public EnemyShape shape = EnemyShape.Circle;
        public Color color = Color.red;
        [Tooltip("Opcional. Sin sprite se usa la forma. Se ajusta al diámetro y no se tiñe con el color.")]
        public Sprite sprite;
        [Tooltip("Con sprite: flota en vez de andar (murciélago, fantasma).")]
        public bool floats;
        [Tooltip("Tinte de los trozos al morir. Mejor el color principal del sprite que el de la forma.")]
        public Color deathColor = Color.white;
        [Tooltip("Opcional: muerte propia (jefes). Se emite sin escalar en lugar de la nube y los trozos.")]
        public ParticleSystem deathVfx;
        [Tooltip("Sacudida de cámara al morir. 0 = ninguna.")]
        [Min(0f)] public float deathShake;
        [Min(0f)] public float deathShakeDuration = 0.3f;

        // Lo que dura la muerte propia: la recompensa del jefe y la victoria esperan a que acabe.
        public float DeathDuration => deathVfx != null ? deathVfx.main.startLifetime.constantMax : 0f;

        [Header("Pool")]
        [Tooltip("Instancias creadas al empezar la partida.")]
        [Min(0)] public int poolPrewarm = 50;
    }
}

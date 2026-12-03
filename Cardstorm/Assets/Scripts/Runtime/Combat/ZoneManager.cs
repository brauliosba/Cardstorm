using System.Collections.Generic;
using Cardstorm.Core;
using Cardstorm.Player;
using UnityEngine;

namespace Cardstorm.Combat
{
    // Zonas que dañan cada cierto tiempo en un punto fijo: a los enemigos o, si son hostiles, al jugador.
    public class ZoneManager : MonoBehaviour
    {
        [SerializeField] GameClock clock;
        [Tooltip("Para los avisos y los pulsos sin VFX. Si se deja vacío, se busca en la escena.")]
        [SerializeField] FlashManager flashes;
        [Tooltip("Partículas de las zonas. Si se deja vacío, se busca en la escena.")]
        [SerializeField] VfxManager vfx;
        [Tooltip("Lo dañan las zonas hostiles. Si se deja vacío, se busca en la escena.")]
        [SerializeField] PlayerHealth player;

        struct Zone
        {
            public Vector2 Center;
            public float Radius;
            public float Damage;
            public ZoneTicks Ticks;
            public Color Color;
            public DamageSource Source;
            public string HostileSourceId;
            public bool Hostile;
            public bool Pulse;
            public int TelegraphId;
            public ParticleSystem Vfx;
            public float VfxScale;
            public bool Started;
        }

        readonly List<Zone> zones = new(16);

        public int ActiveCount => zones.Count;

        void Awake()
        {
            if (clock == null) clock = FindFirstObjectByType<GameClock>();
            if (flashes == null) flashes = FindFirstObjectByType<FlashManager>();
            if (vfx == null) vfx = FindFirstObjectByType<VfxManager>();
            if (player == null) player = FindFirstObjectByType<PlayerHealth>();
        }

        // Daña a los enemigos. Sin VFX, el círculo del color late en cada tic.
        public void Place(Vector2 center, float radius, float duration, float tickInterval, float damagePerTick, Color color,
            in DamageSource source, ParticleSystem loopVfx = null, float vfxScale = 1f)
        {
            Add(new Zone
            {
                Center = center, Radius = radius, Damage = damagePerTick, Color = color, Source = source,
                Ticks = new ZoneTicks(duration, tickInterval), Vfx = loopVfx, VfxScale = vfxScale,
            });
        }

        // Daña al jugador. Con aviso, el primer tic llega al acabar.
        public void PlaceHostile(Vector2 center, float radius, float duration, float tickInterval, float damagePerTick, Color color,
            string sourceId, float warning = 0f, ParticleSystem loopVfx = null, float vfxScale = 1f)
        {
            int telegraph = warning > 0f && flashes != null ? flashes.Telegraph(center, radius, warning, color) : 0;
            Add(new Zone
            {
                Center = center, Radius = radius, Damage = damagePerTick, Color = color, HostileSourceId = sourceId, Hostile = true,
                Ticks = new ZoneTicks(duration, tickInterval, warning), TelegraphId = telegraph, Vfx = loopVfx, VfxScale = vfxScale,
            });
        }

        void Add(Zone zone)
        {
            zone.Pulse = zone.Vfx == null || vfx == null;
            zones.Add(zone);
        }

        public void ReleaseAll()
        {
            if (flashes != null)
                for (int i = 0; i < zones.Count; i++) flashes.Cancel(zones[i].TelegraphId);
            zones.Clear();
        }

        // Quita las zonas que dañan al jugador; las de las cartas siguen.
        public void ClearHostile()
        {
            for (int i = zones.Count - 1; i >= 0; i--)
            {
                if (!zones[i].Hostile) continue;
                if (flashes != null) flashes.Cancel(zones[i].TelegraphId);
                zones.RemoveAt(i);
            }
        }

        void Update()
        {
            float dt = clock != null && clock.Paused ? 0f : Time.deltaTime;
            if (dt <= 0f) return;

            // Hacia atrás: se quita intercambiando con el último y no se salta ninguna.
            for (int i = zones.Count - 1; i >= 0; i--)
            {
                var z = zones[i];
                int ticks = z.Ticks.Advance(dt);
                for (int t = 0; t < ticks; t++) Tick(ref z);

                if (!z.Ticks.Done)
                {
                    zones[i] = z;
                    continue;
                }

                int last = zones.Count - 1;
                if (i != last) zones[i] = zones[last];
                zones.RemoveAt(last);
            }
        }

        void Tick(ref Zone z)
        {
            if (!z.Started)
            {
                z.Started = true;
                if (flashes != null) flashes.Cancel(z.TelegraphId);
                if (!z.Pulse) vfx.Burst(z.Vfx, z.Center, scale: z.VfxScale);
            }
            if (z.Pulse && flashes != null) flashes.Area(z.Center, z.Radius, z.Color);

            if (!z.Hostile)
            {
                AreaDamage.Apply(z.Center, z.Radius, z.Damage, in z.Source);
                return;
            }

            if (player != null && !player.IsDead && ((Vector2)player.transform.position - z.Center).sqrMagnitude <= z.Radius * z.Radius)
                player.TakeDamage(z.Damage, z.HostileSourceId);
        }
    }
}

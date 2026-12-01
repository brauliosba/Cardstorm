using System;
using Cardstorm.Combat;
using UnityEngine;

namespace Cardstorm.Cards.Effects
{
    // Zona que se queda en el suelo y daña a los enemigos de dentro cada cierto tiempo.
    [Serializable]
    public class ZoneEffect : CardEffect
    {
        [Tooltip("Target: el punto del objetivo (o delante del jugador si no hay). Self: el jugador.")]
        public AreaCenter center = AreaCenter.Target;

        [Min(0f)] public float damagePerSecond = 4f;
        [Min(0.1f)] public float radius = 2f;
        [Min(0.1f)] public float duration = 5f;

        [Tooltip("Segundos entre daños. El primero es al caer.")]
        [Min(0.05f)] public float tickInterval = 0.5f;

        [Tooltip("Partículas de la zona; su vida debe ser la duración. Si se deja vacío, el círculo del color late en cada daño.")]
        public ParticleSystem vfx;

        [Tooltip("Radio al que está dibujado el VFX. Se escala con el radio final.")]
        [Min(0.1f)] public float vfxRadius = 2f;

        public override CardTraits Traits =>
            CardTraits.Damage | CardTraits.Area | (center == AreaCenter.Target ? CardTraits.Targeted : CardTraits.None);

        public override void Apply(in CardContext context)
        {
            var zones = context.Caster.Zones;
            if (zones == null)
            {
                Debug.LogWarning($"{context.Card.name}: no hay ZoneManager en la escena.", context.Caster);
                return;
            }

            Vector2 point = center == AreaCenter.Self ? context.Origin : context.TargetPoint;
            float finalRadius = radius * context.AreaMultiplier;
            float damagePerTick = damagePerSecond * tickInterval * context.DamageMultiplier;
            // La curación de la gema se reparte entre los tics: la zona entera cura lo que un golpe.
            var source = context.Source.WithHeal(context.Source.HealPerHit / ZoneTicks.Count(duration, tickInterval));
            zones.Place(point, finalRadius, duration, tickInterval, damagePerTick, CardPalette.For(context.Card.type),
                source, vfx, finalRadius / vfxRadius);
        }
    }
}

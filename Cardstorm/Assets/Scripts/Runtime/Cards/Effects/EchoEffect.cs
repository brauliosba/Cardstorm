using System;
using UnityEngine;

namespace Cardstorm.Cards.Effects
{
    // Eco: cada cierto número de cartas jugadas, la siguiente se lanza dos veces.
    [Serializable]
    public class EchoEffect : CardEffect
    {
        [Tooltip("Cartas que hay que jugar antes de la que se repite.")]
        [Min(1)] public int every = 5;

        public override void Apply(in CardContext context) => context.Caster.Echo.Enable(every);
    }
}

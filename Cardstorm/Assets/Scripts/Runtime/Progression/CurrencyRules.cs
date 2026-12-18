using System;
using UnityEngine;

namespace Cardstorm.Progression
{
    // Piedras rúnicas que da una partida al ganar o al morir.
    [Serializable]
    public class CurrencyRules
    {
        [Tooltip("Piedras por cada jefe derrotado.")]
        [Min(0)] public int bossBonus = 50;

        [Tooltip("Segundos de partida por cada piedra.")]
        [Min(1)] public int secondsPerCoin = 10;

        [Tooltip("A partir de aquí el tiempo deja de sumar.")]
        [Min(0)] public int maxSeconds = 1200;

        public int ForRun(double seconds, int bosses)
        {
            double counted = Math.Clamp(seconds, 0d, maxSeconds);
            int fromTime = (int)Math.Floor(counted / Math.Max(1, secondsPerCoin));
            return bossBonus * Math.Max(0, bosses) + fromTime;
        }
    }
}

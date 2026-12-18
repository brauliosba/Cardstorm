using System.Collections.Generic;
using Cardstorm.Cards;
using Cardstorm.Player;

namespace Cardstorm.Progression
{
    // Lo que muestran las pantallas de fin de partida.
    public class RunSummary
    {
        public bool Won;
        public double Time;
        public int Level;
        public int Kills;
        public int Bosses;
        public int CurrencyEarned;
        public int CurrencyTotal;
        public List<CardInstance> Deck = new();

        // Último golpe que quitó vida. KillerId es null al ganar o si nadie le dio.
        public string KillerId;
        public HitKind KillerKind;
    }
}

using System.Collections.Generic;

namespace Cardstorm.Cards
{
    // Dos ciclos: el principal llena las ranuras 0-2 y el de utilidad, la K.
    // Cada carta va al ciclo que le toca por su tipo.
    public class SplitDeck<TCard> where TCard : class, ICard
    {
        readonly List<TCard> buffer = new();

        public SplitDeck(IEnumerable<TCard> deck, float drawTime, float reshuffleTime, int seed)
        {
            var main = new List<TCard>();
            var utility = new List<TCard>();
            foreach (var card in deck)
                if (card != null) (card.IsUtility ? utility : main).Add(card);

            Main = new CardCycle<TCard>(main, HandSlots.MainCount, drawTime, reshuffleTime, seed);
            Utility = new CardCycle<TCard>(utility, 1, drawTime, reshuffleTime, seed + 1);
        }

        public CardCycle<TCard> Main { get; }
        public CardCycle<TCard> Utility { get; }

        public CardCycle<TCard> CycleFor(int slot) => HandSlots.IsUtility(slot) ? Utility : Main;

        public void Tick(float dt)
        {
            Main.Tick(dt);
            Utility.Tick(dt);
        }

        public PlayResult TryPlay(int slot, Energy energy, out TCard card) =>
            CycleFor(slot).TryPlay(HandSlots.Local(slot), energy, out card);

        public void Add(TCard card)
        {
            if (card == null) return;
            (card.IsUtility ? Utility : Main).Add(card);
        }

        public bool Remove(TCard card) => Main.Remove(card) || Utility.Remove(card);

        // Primero las del ciclo principal y luego las de utilidad.
        public void CopyCards(List<TCard> into)
        {
            Main.CopyCards(into);
            Utility.CopyCards(buffer);
            into.AddRange(buffer);
        }

        // Cartas de utilidad que siguen en el ciclo, sin contar las agotadas.
        public int CountUtility()
        {
            Utility.CopyCards(buffer);
            return buffer.Count;
        }
    }
}

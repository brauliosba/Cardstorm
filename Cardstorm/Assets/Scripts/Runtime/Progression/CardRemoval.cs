namespace Cardstorm.Progression
{
    public enum RemovalResult
    {
        Removed,
        NotOffered,          // La tienda de este nivel no ofrece eliminar.
        TooFewActionCards,   // Quedarían menos cartas de acción que el mínimo.
        LastUtilityCard,     // La ranura K se quedaría sin cartas.
        NotEnoughGold,
    }

    // Eliminar carta dentro de una tienda, en los niveles que lo ofrecen. Se pueden quitar varias en la
    // misma tienda; el precio sube con cada eliminación de la partida y no depende del nivel. No toca el mazo: eso lo hace quien la llama.
    public class CardRemoval
    {
        readonly RunState state;

        public CardRemoval(RunState state) => this.state = state;

        public RunState State => state;
        public int Level { get; private set; }
        public bool Offered { get; private set; }

        // Cartas eliminadas en la tienda actual.
        public int RemovedHere { get; private set; }

        // Las gratis del árbol van primero en cada tienda, pero cuentan para el precio de las siguientes.
        public int Price => RemovedHere < state.Perks.FreeRemovals ? 0 : Pricing.RemovalPrice(state.Rules, state.Removals);

        public void Open(int level, bool offered)
        {
            Level = level;
            Offered = offered;
            RemovedHere = 0;
        }

        // Siempre debe quedar al menos una carta de utilidad para la ranura K.
        public const int MinUtilityCards = 1;

        // Una carta de acción solo se puede quitar si después quedan al menos minActionCards.
        // Las de poder no cuentan para el mínimo. La última de utilidad no se puede quitar.
        public bool Allows(bool isAction, int actionCardsInDeck, bool isUtility, int utilityCardsInDeck) =>
            AllowsAction(isAction, actionCardsInDeck) && AllowsUtility(isUtility, utilityCardsInDeck);

        // Comprueba todo menos el oro: sirve para atenuar las cartas de la lista.
        public RemovalResult Check(bool isAction, int actionCardsInDeck, bool isUtility, int utilityCardsInDeck)
        {
            if (!Offered) return RemovalResult.NotOffered;
            if (!AllowsAction(isAction, actionCardsInDeck)) return RemovalResult.TooFewActionCards;
            if (!AllowsUtility(isUtility, utilityCardsInDeck)) return RemovalResult.LastUtilityCard;
            return RemovalResult.Removed;
        }

        public RemovalResult TryRemove(string cardId, bool isAction, int actionCardsInDeck,
            bool isUtility, int utilityCardsInDeck, double time)
        {
            var result = Check(isAction, actionCardsInDeck, isUtility, utilityCardsInDeck);
            if (result != RemovalResult.Removed) return result;

            int price = Price;
            if (!state.TrySpendGold(price)) return RemovalResult.NotEnoughGold;

            RemovedHere++;
            state.RegisterRemoval();
            RunEvents.RaiseCardRemoved(time, cardId, price);
            if (price > 0) RunEvents.RaiseGoldSpent(time, price, SpendReason.Remove);
            return RemovalResult.Removed;
        }

        bool AllowsAction(bool isAction, int actionCardsInDeck) =>
            !isAction || actionCardsInDeck > state.Rules.minActionCards;

        static bool AllowsUtility(bool isUtility, int utilityCardsInDeck) =>
            !isUtility || utilityCardsInDeck > MinUtilityCards;
    }
}

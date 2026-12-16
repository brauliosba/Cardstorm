namespace Cardstorm.Cards
{
    // La mano tiene 3 ranuras principales y la K, que solo recibe cartas de utilidad.
    public static class HandSlots
    {
        public const int Count = 4;
        public const int Utility = 3;
        public const int MainCount = 3;

        public static bool IsUtility(int slot) => slot == Utility;

        // Ranura dentro de su ciclo: 0-2 en el principal, 0 en el de utilidad.
        public static int Local(int slot) => IsUtility(slot) ? 0 : slot;

        public static bool IsUtilityType(CardType type) =>
            type == CardType.Defense || type == CardType.Mobility;
    }
}

namespace Cardstorm.Progression
{
    // Piedras rúnicas acumuladas entre partidas, en save.json.
    public static class CurrencyStore
    {
        public static int Total => SaveStore.Data.currency;

        public static void Add(int amount)
        {
            if (amount <= 0) return;
            Set(Total + amount);
        }

        // Falso si no llega: no se gasta nada.
        public static bool Spend(int amount)
        {
            if (amount < 0 || amount > Total) return false;
            Set(Total - amount);
            return true;
        }

        static void Set(int value)
        {
            SaveStore.Data.currency = value;
            SaveStore.Save();
        }
    }
}

namespace Cardstorm.Cards
{
    // Cuenta las cartas jugadas para Eco: tras Every cartas, la siguiente se repite.
    public sealed class EchoCounter
    {
        // 0 = sin Eco.
        public int Every { get; private set; }

        // Cartas jugadas desde la última repetición.
        public int Count { get; private set; }

        public bool Active => Every > 0;

        // Otra copia no acumula: se queda la más frecuente.
        public void Enable(int every)
        {
            if (every <= 0) return;
            Every = Active ? System.Math.Min(Every, every) : every;
        }

        // Se llama con cada carta jugada que cuenta. true si esta se repite.
        public bool Register()
        {
            if (!Active) return false;
            if (Count >= Every)
            {
                Count = 0;
                return true;
            }
            Count++;
            return false;
        }
    }
}

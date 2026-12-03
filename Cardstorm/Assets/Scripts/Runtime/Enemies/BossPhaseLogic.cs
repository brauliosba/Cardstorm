namespace Cardstorm.Enemies
{
    // Fase del jefe según su vida. Solo avanza: curarse no devuelve a una fase anterior.
    public sealed class BossPhaseLogic
    {
        // Fracción de vida por debajo de la que empieza cada fase. La primera se ignora.
        float[] thresholds;

        public int Current { get; private set; }

        public int Count => thresholds != null && thresholds.Length > 0 ? thresholds.Length : 1;

        public void Reset(float[] phaseThresholds)
        {
            thresholds = phaseThresholds;
            Current = 0;
        }

        // La fase más avanzada cuyo umbral queda por encima de la vida. Sin fases, siempre 0.
        public int PhaseFor(float healthFraction)
        {
            int phase = 0;
            if (thresholds == null) return phase;
            for (int i = 1; i < thresholds.Length; i++)
                if (healthFraction < thresholds[i]) phase = i;
            return phase;
        }

        // true una sola vez al entrar en una fase nueva. Si un golpe salta varias, avisa solo de la última.
        public bool Update(float healthFraction, out int newPhase)
        {
            newPhase = Current;
            int phase = PhaseFor(healthFraction);
            if (phase <= Current) return false;
            Current = newPhase = phase;
            return true;
        }
    }
}

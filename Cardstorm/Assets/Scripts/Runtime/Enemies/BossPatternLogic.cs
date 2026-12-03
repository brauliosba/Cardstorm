namespace Cardstorm.Enemies
{
    public enum BossPattern { Summon, Charge, Ring, Strike, Storm }
    public enum PatternState { Chase, Windup, Busy, Retreat }
    public enum PatternAction { None, StartWindup, Fire, StartCharge }

    // Valores del ciclo de patrones. Se crean desde EnemyDefinition.
    public readonly struct PatternSettings
    {
        public readonly float Interval;
        public readonly float FirstDelay;
        public readonly float SummonWindup;
        public readonly float RingWindup;
        public readonly bool SummonEnabled;
        public readonly bool ChargeEnabled;
        public readonly bool RingEnabled;

        // Orden propio de la fase. Vacío: invocar, embestir y anillo.
        readonly BossPattern[] order;
        public BossPattern[] Order => order ?? DefaultOrder;

        public PatternSettings(float interval, float firstDelay, float summonWindup, float ringWindup,
            bool summonEnabled = true, bool chargeEnabled = true, bool ringEnabled = true, BossPattern[] order = null)
        {
            Interval = interval;
            FirstDelay = firstDelay;
            SummonWindup = summonWindup;
            RingWindup = ringWindup;
            SummonEnabled = summonEnabled;
            ChargeEnabled = chargeEnabled;
            RingEnabled = ringEnabled;
            this.order = order != null && order.Length > 0 ? order : null;
        }

        static readonly BossPattern[] DefaultOrder = { BossPattern.Summon, BossPattern.Charge, BossPattern.Ring };

        // Rayos y zonas no tienen interruptor: solo salen si están en el orden.
        public bool IsEnabled(BossPattern pattern) => pattern switch
        {
            BossPattern.Summon => SummonEnabled,
            BossPattern.Charge => ChargeEnabled,
            BossPattern.Ring => RingEnabled,
            _ => true,
        };

        public float WindupOf(BossPattern pattern) =>
            pattern == BossPattern.Summon ? SummonWindup : pattern == BossPattern.Ring ? RingWindup : 0f;
    }

    // Ciclo de patrones del jefe en el orden de los ajustes (por defecto invoca, embiste y dispara un anillo).
    // Los patrones desactivados se saltan.
    // Dice qué hacer en cada paso; EnemyManager lo ejecuta.
    public sealed class BossPatternLogic
    {
        int next;
        float windupTimer;

        public PatternState State { get; private set; }

        // Patrón en curso o el último que hizo.
        public BossPattern Current { get; private set; }

        // Segundos hasta el siguiente patrón. Cuenta desde el inicio del anterior.
        public float Timer { get; private set; }

        public float WindupProgress { get; private set; }

        public void Reset(in PatternSettings s)
        {
            State = PatternState.Chase;
            Current = s.Order[0];
            next = 0;
            windupTimer = 0f;
            WindupProgress = 0f;
            Timer = s.FirstDelay;
        }

        // Pasa al siguiente patrón activo. Sin ninguno, false.
        bool TakeNext(in PatternSettings s)
        {
            var order = s.Order;
            for (int i = 0; i < order.Length; i++)
            {
                var pattern = order[next % order.Length];
                next = (next + 1) % order.Length;
                if (!s.IsEnabled(pattern)) continue;
                Current = pattern;
                return true;
            }
            return false;
        }

        public void BeginRetreat()
        {
            State = PatternState.Retreat;
            WindupProgress = 0f;
        }

        // chargeFinished solo importa en Busy. Como mucho una acción por paso.
        public PatternAction Step(float dt, bool chargeFinished, in PatternSettings s)
        {
            if (State == PatternState.Retreat || dt <= 0f) return PatternAction.None;

            Timer -= dt;
            switch (State)
            {
                case PatternState.Chase:
                    if (Timer > 0f || !TakeNext(s)) return PatternAction.None;
                    Timer = s.Interval;
                    if (Current == BossPattern.Charge)
                    {
                        State = PatternState.Busy;
                        return PatternAction.StartCharge;
                    }
                    State = PatternState.Windup;
                    windupTimer = 0f;
                    WindupProgress = 0f;
                    return PatternAction.StartWindup;

                case PatternState.Windup:
                    windupTimer += dt;
                    float windup = s.WindupOf(Current);
                    WindupProgress = windup > 0f ? System.Math.Min(windupTimer / windup, 1f) : 1f;
                    if (windupTimer < windup) return PatternAction.None;
                    State = PatternState.Chase;
                    WindupProgress = 0f;
                    return PatternAction.Fire;

                case PatternState.Busy:
                    if (chargeFinished) State = PatternState.Chase;
                    return PatternAction.None;
            }
            return PatternAction.None;
        }
    }
}

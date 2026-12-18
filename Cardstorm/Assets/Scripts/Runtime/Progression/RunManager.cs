using System.Collections.Generic;
using Cardstorm.Cards;
using Cardstorm.Core;
using Cardstorm.Enemies;
using Cardstorm.Player;
using UnityEngine;

namespace Cardstorm.Progression
{
    // Dueño del estado de la partida. Suma la experiencia y el oro recogidos y emite los eventos de RunEvents.
    public class RunManager : MonoBehaviour
    {
        [SerializeField] ProgressionConfig config;
        [SerializeField] PlayerStatsBinder player;
        [SerializeField] GameClock clock;
        [SerializeField] PlayerHealth health;
        [SerializeField] PlayerCards cards;
        [SerializeField] EnemyManager enemies;

        [Tooltip("Semilla del azar de la partida (drops y tienda). 0 = una distinta cada vez.")]
        [SerializeField] int seed;

        // Cartas de poder ya jugadas: salen del ciclo pero siguen siendo del mazo.
        readonly List<CardInstance> exhausted = new();

        public RunState State { get; private set; }
        public int Seed { get; private set; }

        // La partida ha terminado con victoria: no se abren más tiendas.
        public bool Won { get; private set; }

        // null hasta que la partida termina.
        public RunSummary Summary { get; private set; }

        public double Now => clock != null ? clock.Elapsed : Time.timeSinceLevelLoad;

        // Piedras que daría la partida si acabase ahora.
        public int CurrencyIfFinishedNow => State != null ? State.Rules.currency.ForRun(Now, State.BossesKilled) : 0;

        void Awake()
        {
            if (clock == null) clock = FindFirstObjectByType<GameClock>();
            if (player == null) player = FindFirstObjectByType<PlayerStatsBinder>();
            if (health == null) health = FindFirstObjectByType<PlayerHealth>();
            if (cards == null) cards = FindFirstObjectByType<PlayerCards>();
            if (enemies == null) enemies = FindFirstObjectByType<EnemyManager>();
            if (config == null) Debug.LogError("RunManager no tiene ProgressionConfig.", this);
        }

        void OnEnable()
        {
            RunEvents.BossKilled += OnBossKilled;
            if (health != null) health.Died += OnDied;
            if (cards != null) cards.CardPlayed += OnCardPlayed;
        }

        void OnDisable()
        {
            RunEvents.BossKilled -= OnBossKilled;
            if (health != null) health.Died -= OnDied;
            if (cards != null) cards.CardPlayed -= OnCardPlayed;
        }

        // En Start porque PlayerStatsBinder crea las estadísticas en su Awake.
        void Start()
        {
            var rules = config != null ? config.rules : new ProgressionRules();
            var stats = player != null ? player.Stats : new PlayerStats(rules);
            Seed = seed != 0 ? seed : System.Environment.TickCount;
            State = new RunState(rules, stats, Seed);
            if (player != null) State.Perks = player.Perks;
        }

        public void AddXp(float xp)
        {
            if (State == null || xp <= 0f) return;

            float before = State.Levels.TotalXp;
            int startLevel = State.Level;
            int levelUps = State.AddXp(xp);

            double now = Now;
            RunEvents.RaiseXpGained(now, State.Levels.TotalXp - before);
            for (int i = 1; i <= levelUps; i++)
                RunEvents.RaiseLevelUp(now, startLevel + i);
        }

        public void Win()
        {
            if (Won) return;
            Won = true;
            Finish(true);
            RunEvents.RaiseRunWon(Now, State != null ? State.Level : 1);
        }

        public void AddGold(int amount, GoldSource source)
        {
            if (State == null) return;

            // El oro de depuración no pasa por Codicia: se suma lo que se pide.
            int gained = State.AddGold(amount, source != GoldSource.Debug);
            if (gained > 0) RunEvents.RaiseGoldGained(Now, gained, source);
        }

        // Arma el resumen y cobra las piedras. Solo la primera llamada cuenta: las siguientes devuelven el mismo.
        public RunSummary Finish(bool won)
        {
            if (Summary != null) return Summary;

            var summary = new RunSummary
            {
                Won = won,
                Time = Now,
                Level = State != null ? State.Level : 1,
                Kills = enemies != null ? enemies.TotalKilled : 0,
                Bosses = State != null ? State.BossesKilled : 0,
                CurrencyEarned = CurrencyIfFinishedNow,
            };

            if (cards != null && cards.Deck != null) cards.Deck.CopyCards(summary.Deck);
            summary.Deck.AddRange(exhausted);

            if (!won && health != null)
            {
                summary.KillerId = health.LastHitSourceId;
                summary.KillerKind = health.LastHitKind;
            }

            CurrencyStore.Add(summary.CurrencyEarned);
            summary.CurrencyTotal = CurrencyStore.Total;
            Summary = summary;

            if (Debug.isDebugBuild)
                Debug.Log($"Fin de partida ({(won ? "victoria" : "derrota")}): {GameClock.Format(summary.Time)}, nivel {summary.Level}, " +
                          $"{summary.Kills} enemigos, {summary.Bosses} jefes, +{summary.CurrencyEarned} piedras (total {summary.CurrencyTotal}), " +
                          $"{summary.Deck.Count} cartas, causa {summary.KillerId ?? "—"} ({summary.KillerKind}).", this);
            return summary;
        }

        void OnBossKilled(double time, string bossId) => State?.RegisterBossKill();

        void OnDied() => Finish(false);

        void OnCardPlayed(int slot, CardInstance card)
        {
            if (card != null && card.ExhaustOnPlay) exhausted.Add(card);
        }
    }
}

using System.Collections.Generic;
using Cardstorm.CameraRig;
using Cardstorm.Cards;
using Cardstorm.Core;
using Cardstorm.Enemies;
using Cardstorm.Player;
using Cardstorm.Progression;
using Cardstorm.Spawning;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Cardstorm.DebugTools
{
    // Teclas de depuración. Solo en el editor y en development build.
    // Leen el teclado directamente: no forman parte de los controles del juego ni de su reasignación.
    public class DebugCheats : MonoBehaviour
    {
        [SerializeField] GameClock clock;
        [SerializeField] WaveSpawner spawner;
        [SerializeField] EnemyManager enemies;
        [SerializeField] PlayerHealth player;
        [SerializeField] PlayerCards cards;
        [SerializeField] MapBounds map;
        [SerializeField] DebugOverlay overlay;
        [SerializeField] FrameTimeRecorder recorder;
        [SerializeField] RunManager run;
        [SerializeField] LevelUpController levelUp;
        [SerializeField] BossSpawner bosses;

        [Header("Mayús+F4 · Coloso")]
        [Tooltip("Por defecto, el primer tipo de la curva que embiste.")]
        [SerializeField] EnemyDefinition chargeEnemy;
        [SerializeField, Min(1f)] float chargeSpawnDistance = 8f;

        [Header("Mayús+F7 · Cartas de prueba")]
        [Tooltip("Se añade una copia de cada una al mazo de robo.")]
        [SerializeField] CardDefinition[] debugCards;
        [Tooltip("Opcional. Se engarza en las cartas que la admitan.")]
        [SerializeField] GemDefinition debugGem;

        [Header("Mayús+F8 · Oro")]
        [SerializeField, Min(1)] int debugGold = 50;

        [Header("F5 · Matar enemigos cercanos")]
        [SerializeField, Min(0.5f)] float killRadius = 6f;

        [Header("F9 · Prueba de carga")]
        [Tooltip("Por defecto, el primer tipo de la curva (rondador).")]
        [SerializeField] EnemyDefinition loadTestEnemy;
        [SerializeField, Min(1)] int loadTestCount = 300;
        [SerializeField, Min(1)] int loadTestPerRing = 50;
        [SerializeField, Min(0.5f)] float loadTestRingSpacing = 1.2f;

        readonly List<Vector2> points = new(64);
        readonly List<float> jumpTargets = new();
        SpawnPositionPicker picker;
        Camera cam;

        public bool Defeated { get; private set; }

        void Awake()
        {
            if (!Debug.isDebugBuild)
            {
                enabled = false;
                return;
            }

            if (clock == null) clock = FindFirstObjectByType<GameClock>();
            if (spawner == null) spawner = FindFirstObjectByType<WaveSpawner>();
            if (enemies == null) enemies = FindFirstObjectByType<EnemyManager>();
            if (player == null) player = FindFirstObjectByType<PlayerHealth>();
            if (cards == null) cards = FindFirstObjectByType<PlayerCards>();
            if (map == null) map = FindFirstObjectByType<MapBounds>();
            if (overlay == null) overlay = FindFirstObjectByType<DebugOverlay>();
            if (recorder == null) recorder = FindFirstObjectByType<FrameTimeRecorder>();
            if (run == null) run = FindFirstObjectByType<RunManager>();
            if (levelUp == null) levelUp = FindFirstObjectByType<LevelUpController>();
            if (bosses == null) bosses = FindFirstObjectByType<BossSpawner>();
        }

        void Start()
        {
            cam = Camera.main;
            if (map != null) picker = new SpawnPositionPicker(map.Rect, Layers.ObstacleMask);
            if (loadTestEnemy == null && spawner != null && spawner.Curve.enemyTypes.Length > 0)
                loadTestEnemy = spawner.Curve.enemyTypes[0];
            if (chargeEnemy == null && spawner != null)
            {
                foreach (var type in spawner.Curve.enemyTypes)
                {
                    if (type == null || type.behaviour != EnemyBehaviour.Charge) continue;
                    chargeEnemy = type;
                    break;
                }
            }

            // Momentos a los que salta F3: inicio de cada oleada y hora de cada jefe.
            if (spawner != null)
            {
                foreach (var wave in spawner.Curve.waves) jumpTargets.Add(wave.startTime);
                foreach (var boss in spawner.Curve.bosses) jumpTargets.Add(boss.time);
                jumpTargets.Sort();
            }
        }

        void OnEnable()
        {
            if (player != null) player.Died += OnPlayerDied;
        }

        void OnDisable()
        {
            if (player != null) player.Died -= OnPlayerDied;
        }

        void Update()
        {
            var k = Keyboard.current;
            if (k == null) return;

            if (k.f1Key.wasPressedThisFrame && overlay != null) overlay.Visible = !overlay.Visible;
            if (k.f2Key.wasPressedThisFrame && clock != null)
            {
                clock.CycleTimeScale();
                Used("F2");
            }
            if (k.f3Key.wasPressedThisFrame)
            {
                JumpToNextEvent();
                Used("F3");
            }
            if (k.f4Key.wasPressedThisFrame)
            {
                Used(k.shiftKey.isPressed ? "Mayús+F4" : "F4");
                if (k.shiftKey.isPressed) SpawnChargeEnemy();
                else if (spawner != null) TogglePauseSpawning();
            }
            if (k.f5Key.wasPressedThisFrame)
            {
                Used(k.shiftKey.isPressed ? "Mayús+F5" : "F5");
                if (k.shiftKey.isPressed) DamageBoss();
                else KillNearby();
            }
            if (k.f6Key.wasPressedThisFrame && player != null)
            {
                ToggleGodMode();
                Used("F6");
            }
            if (k.f7Key.wasPressedThisFrame)
            {
                Used(k.shiftKey.isPressed ? "Mayús+F7" : "F7");
                if (k.shiftKey.isPressed) AddDebugCards();
                else ToggleInfiniteEnergy();
            }
            if (k.f8Key.wasPressedThisFrame)
            {
                Used(k.shiftKey.isPressed ? "Mayús+F8" : "F8");
                if (k.shiftKey.isPressed) AddGold();
                else LevelUp();
            }
            if (k.f9Key.wasPressedThisFrame)
            {
                LoadTest();
                Used("F9");
            }
            if (k.f10Key.wasPressedThisFrame)
            {
                Used(k.shiftKey.isPressed ? "Mayús+F10" : "F10");
                if (k.shiftKey.isPressed) ShortenBossTime();
                else if (enemies != null) DespawnAll();
            }
            if (k.f11Key.wasPressedThisFrame && recorder != null) recorder.StartRecording();
            if (k.f12Key.wasPressedThisFrame)
            {
                Used(k.shiftKey.isPressed ? "Mayús+F12" : "F12");
                if (k.shiftKey.isPressed) OpenGems();
                else ForceRemoval();
            }
            if (k.rKey.wasPressedThisFrame) Restart();
        }

        // F1 (panel), F11 (rendimiento) y R no cambian la partida y no cuentan.
        void Used(string key) => RunEvents.RaiseCheatUsed(clock != null ? clock.Elapsed : Time.timeSinceLevelLoad, key);

        // F3
        void JumpToNextEvent()
        {
            if (clock == null) return;
            foreach (float t in jumpTargets)
            {
                if (t > clock.Elapsed + 0.01)
                {
                    clock.JumpTo(t);
                    Debug.Log($"[DebugCheats] Salto a {GameClock.Format(t)}");
                    return;
                }
            }
        }

        // F4
        void TogglePauseSpawning()
        {
            spawner.SpawningPaused = !spawner.SpawningPaused;
            Debug.Log($"[DebugCheats] Apariciones {(spawner.SpawningPaused ? "en pausa" : "reanudadas")}");
        }

        // Mayús+F4: un coloso a chargeSpawnDistance del jugador, en una dirección al azar.
        void SpawnChargeEnemy()
        {
            if (enemies == null || enemies.Player == null || chargeEnemy == null) return;
            Vector2 center = enemies.Player.position;
            Vector2 desired = center + Random.insideUnitCircle.normalized * chargeSpawnDistance;
            Vector2 position = picker != null ? picker.Resolve(desired, chargeEnemy.radius, center) : desired;
            enemies.Spawn(chargeEnemy, position);
            Debug.Log($"[DebugCheats] {chargeEnemy.displayName} a {Vector2.Distance(center, position):0.#} u");
        }

        // Mayús+F5: quita el 25 % de la vida máxima al jefe actual.
        void DamageBoss()
        {
            var boss = bosses != null ? bosses.Current : null;
            if (boss == null) return;
            boss.TakeDamage(boss.MaxHealth * 0.25f, DamageSource.Debug);
            Debug.Log($"[DebugCheats] {bosses.CurrentName}: {Mathf.Max(0f, boss.Health):0} de vida");
        }

        // F5: mata a los enemigos a menos de killRadius del jugador (cuenta como muerte, no como reciclado).
        void KillNearby()
        {
            if (enemies == null || enemies.Player == null) return;
            Vector2 center = enemies.Player.position;
            float radiusSqr = killRadius * killRadius;
            int killed = 0;

            // Hacia atrás: cada muerte intercambia con el último, que ya se ha revisado.
            var active = enemies.Active;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                if (i >= active.Count) continue;
                var enemy = active[i];
                if (((Vector2)enemy.transform.position - center).sqrMagnitude > radiusSqr) continue;
                enemy.TakeDamage(enemy.Health, DamageSource.Debug);
                killed++;
            }
            Debug.Log($"[DebugCheats] {killed} enemigos eliminados · instancias del pool: {(enemies.Pool != null ? enemies.Pool.InstanceCount : -1)}");
        }

        // F6
        void ToggleGodMode()
        {
            player.GodMode = !player.GodMode;
            Debug.Log($"[DebugCheats] Invulnerable: {(player.GodMode ? "sí" : "no")}");
        }

        // F7
        void ToggleInfiniteEnergy()
        {
            if (cards == null || cards.Energy == null) return;
            cards.Energy.Infinite = !cards.Energy.Infinite;
            Debug.Log($"[DebugCheats] Energía infinita: {(cards.Energy.Infinite ? "sí" : "no")}");
        }

        // Mayús+F7: una copia de cada carta de prueba al mazo de robo.
        void AddDebugCards()
        {
            if (cards == null || cards.Deck == null || debugCards == null) return;
            int added = 0;
            foreach (var card in debugCards)
            {
                if (card == null) continue;
                var instance = new CardInstance(card);
                if (instance.Accepts(debugGem)) instance.SetGem(debugGem);
                cards.Deck.Add(instance);
                added++;
            }
            Debug.Log($"[DebugCheats] {added} cartas añadidas al mazo · mazo {cards.Deck.Main.DrawCount}");
        }

        // F8: la experiencia justa para subir un nivel, pasando por la recogida normal (abre la tienda).
        void LevelUp()
        {
            var state = run != null ? run.State : null;
            if (state == null) return;
            float multiplier = Mathf.Max(0.01f, state.Stats.Value(StatType.XpGain));
            float missing = state.Levels.XpNeeded - state.Levels.Xp;
            run.AddXp(missing / multiplier + 0.001f);
            Debug.Log($"[DebugCheats] Subida al nivel {state.Level}");
        }

        // Mayús+F8
        void AddGold()
        {
            if (run == null || run.State == null) return;
            run.AddGold(debugGold, GoldSource.Debug);
            Debug.Log($"[DebugCheats] +{debugGold} de oro · {run.State.Gold}");
        }

        // F12: elección del nivel actual con Eliminar carta al final.
        void ForceRemoval()
        {
            if (levelUp == null) return;
            levelUp.OpenWithRemoval();
            Debug.Log("[DebugCheats] Subida con Eliminar carta");
        }

        // Mayús+F12: Mejorar carta del nivel actual.
        void OpenGems()
        {
            if (levelUp == null) return;
            levelUp.OpenGems();
            Debug.Log("[DebugCheats] Mejorar carta");
        }

        // F9: loadTestCount enemigos en anillos alrededor del jugador, fuera de la vista; pausa las apariciones normales.
        void LoadTest()
        {
            if (enemies == null || loadTestEnemy == null || cam == null) return;
            if (spawner != null) spawner.SpawningPaused = true;

            Vector2 center = enemies.Player.position;
            Rect view = CameraMath.ViewRect(cam.transform.position, cam.orthographicSize, cam.aspect);
            float baseRadius = FormationMath.RingRadius(view);

            int remaining = loadTestCount;
            for (int ring = 0; remaining > 0; ring++)
            {
                int count = Mathf.Min(loadTestPerRing, remaining);
                float startAngle = ring * 0.37f;  // Desfase para que los anillos no queden alineados
                FormationMath.Ring(center, count, baseRadius + ring * loadTestRingSpacing, startAngle, points);
                picker?.ResolveAll(points, loadTestEnemy.radius, center);
                foreach (var p in points)
                    enemies.Spawn(loadTestEnemy, p);
                remaining -= count;
            }
            Debug.Log($"[DebugCheats] Prueba de carga: {loadTestCount} × {loadTestEnemy.displayName}. Apariciones en pausa (F4 para reanudar).");
        }

        // Mayús+F10: deja 5 s al límite del jefe actual.
        void ShortenBossTime()
        {
            if (bosses == null || !bosses.SetCurrentTimeLeft(5f)) return;
            Debug.Log($"[DebugCheats] {bosses.CurrentName}: 5 s para huir");
        }

        // F10
        void DespawnAll()
        {
            int count = enemies.AliveCount;
            enemies.DespawnAll();
            Debug.Log($"[DebugCheats] {count} enemigos reciclados");
        }

        // R
        static void Restart() => SceneReload.ReloadActive();

        // Derrota en la greybox: se congela el reloj y el overlay muestra el aviso.
        void OnPlayerDied()
        {
            Defeated = true;
            if (clock != null) clock.Paused = true;
            Debug.Log("[DebugCheats] Derrota · R para reiniciar");
        }
    }
}

using System.Collections.Generic;
using Cardstorm.Cards;
using Cardstorm.Core;
using Cardstorm.Localization;
using Cardstorm.Player;
using Cardstorm.Progression;
using Cardstorm.Telemetry;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Cardstorm.UI
{
    // Pantalla de fin de partida.
    public abstract class RunEndScreen : MonoBehaviour
    {
        [SerializeField] protected GameClock clock;
        [SerializeField] protected PlayerInputReader input;
        [SerializeField] protected PlayerHealth health;
        [SerializeField] protected RunManager run;

        [Tooltip("Panel hijo con CanvasGroup. Si no lo tiene, se añade al empezar.")]
        [SerializeField] GameObject root;
        [SerializeField] TMP_Text timeText;
        [SerializeField] TMP_Text levelText;
        [SerializeField] Button restartButton;

        [Tooltip("Opcional. Vuelve al menú principal.")]
        [SerializeField] Button menuButton;

        [Tooltip("Opcional. Texto con la indicación para reiniciar.")]
        [SerializeField] TMP_Text hintText;

        [Tooltip("Opcional. Código de jugador para el cuestionario.")]
        [SerializeField] TMP_Text codeText;
        [Tooltip("Opcional. Abre la carpeta de telemetría.")]
        [SerializeField] Button openFolderButton;
        [SerializeField] TelemetryRecorder telemetry;

        [Header("Resumen (opcional)")]
        [SerializeField] TMP_Text killsText;
        [Tooltip("Piedras ganadas en la partida.")]
        [SerializeField] TMP_Text currencyText;
        [Tooltip("Piedras acumuladas.")]
        [SerializeField] TMP_Text currencyTotalText;
        [SerializeField] TMP_Text deckTitle;
        [Tooltip("Primera línea de la lista del mazo; se copia para las demás.")]
        [SerializeField] RemovalEntryView deckEntryTemplate;
        [SerializeField] Transform deckParent;
        [Tooltip("Opcional. Desplaza el mazo con la rueda, arrastrando o con el stick derecho.")]
        [SerializeField] ScrollRect deckScroll;

        [Tooltip("Segundos del fundido al abrir, en tiempo real.")]
        [SerializeField, Min(0f)] float fadeTime = 0.3f;

        // Píxeles por segundo con el stick derecho a fondo.
        const float StickScrollSpeed = 600f;
        const float StickDeadZone = 0.2f;

        readonly List<RemovalEntry> deckEntries = new();
        CanvasGroup group;
        Tween fade;
        DeckList deckList;

        public bool IsVisible { get; private set; }

        protected virtual void Awake()
        {
            if (clock == null) clock = FindFirstObjectByType<GameClock>();
            if (input == null) input = FindFirstObjectByType<PlayerInputReader>();
            if (health == null) health = FindFirstObjectByType<PlayerHealth>();
            if (run == null) run = FindFirstObjectByType<RunManager>();
            if (deckEntryTemplate != null) deckList = new DeckList(deckEntryTemplate, deckParent, null);
            if (!root.TryGetComponent(out group)) group = root.AddComponent<CanvasGroup>();
            root.SetActive(true);
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
            if (restartButton != null) restartButton.onClick.AddListener(SceneFlow.Restart);
            if (menuButton != null) menuButton.onClick.AddListener(SceneFlow.LoadMenu);
            if (telemetry == null) telemetry = FindFirstObjectByType<TelemetryRecorder>();
            if (openFolderButton != null) openFolderButton.onClick.AddListener(OpenFolder);
        }

        protected virtual void OnDestroy()
        {
            fade?.Kill();
            deckList?.Dispose();
            if (restartButton != null) restartButton.onClick.RemoveListener(SceneFlow.Restart);
            if (menuButton != null) menuButton.onClick.RemoveListener(SceneFlow.LoadMenu);
            if (openFolderButton != null) openFolderButton.onClick.RemoveListener(OpenFolder);
        }

        void OpenFolder()
        {
            if (telemetry != null) TelemetryUi.OpenFolder(telemetry);
        }

        // El resumen que arma RunManager. Sin RunManager, solo el tiempo.
        protected RunSummary SummaryFor(bool won)
        {
            if (run != null) return run.Finish(won);
            return new RunSummary { Won = won, Time = clock != null ? clock.Elapsed : Time.timeSinceLevelLoad, Level = 1 };
        }

        protected void Show(RunSummary summary)
        {
            if (IsVisible) return;
            IsVisible = true;
            if (clock != null) clock.Paused = true;
            Time.timeScale = 0f;
            if (input != null) input.SetGameplayEnabled(false);
            if (health != null) health.GodMode = true;

            if (timeText != null) timeText.text = L10n.Format(L10nKeys.EndTime, GameClock.Format(summary.Time));
            if (levelText != null) levelText.SetText(L10n.Get(L10nKeys.Level), summary.Level);
            if (killsText != null) killsText.text = L10n.Format(L10nKeys.EndKills, summary.Kills);
            if (currencyText != null)
                currencyText.text = L10n.Format(L10nKeys.EndCurrency, L10n.Get(L10nKeys.CurrencyName), summary.CurrencyEarned);
            if (currencyTotalText != null) currencyTotalText.text = L10n.Format(L10nKeys.EndCurrencyTotal, summary.CurrencyTotal);
            ShowDeck(summary.Deck);
            if (hintText != null) hintText.text = L10n.Get(L10nKeys.EndHint);
            TelemetryUi.ShowCode(codeText, telemetry);
            if (openFolderButton != null) openFolderButton.gameObject.SetActive(TelemetryUi.IsOn(telemetry));

            group.interactable = true;
            group.blocksRaycasts = true;
            UiTweens.Fade(group, true, fadeTime, ref fade);
            Select();
        }

        // Agrupado por carta y gema, como en la pantalla de eliminar cartas.
        void ShowDeck(List<CardInstance> deck)
        {
            if (deckTitle != null)
            {
                deckTitle.gameObject.SetActive(deckList != null);
                deckTitle.text = L10n.Get(L10nKeys.EndDeck);
            }
            if (deckList == null) return;

            deckEntries.Clear();
            foreach (var instance in deck)
            {
                if (instance?.Definition == null) continue;
                var entry = deckEntries.Find(e => e.Card == instance.Definition && e.Gem == instance.Gem);
                if (entry != null)
                {
                    entry.Count++;
                    continue;
                }
                deckEntries.Add(new RemovalEntry
                {
                    Card = instance.Definition,
                    Gem = instance.Gem,
                    Instance = instance,
                    Count = 1,
                    Allowed = true,
                });
            }
            deckList.Show(deckEntries, deckEntries.Count);

            if (deckScroll != null && deckScroll.content != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(deckScroll.content);
                deckScroll.verticalNormalizedPosition = 1f;
            }
        }

        void ScrollDeckWithStick()
        {
            var pad = Gamepad.current;
            if (deckScroll == null || deckScroll.content == null || pad == null) return;
            float y = pad.rightStick.ReadValue().y;
            if (Mathf.Abs(y) < StickDeadZone) return;

            var content = deckScroll.content;
            var view = deckScroll.viewport != null ? deckScroll.viewport : (RectTransform)deckScroll.transform;
            float overflow = content.rect.height * content.localScale.y - view.rect.height;
            if (overflow <= 0f) return;
            deckScroll.verticalNormalizedPosition = Mathf.Clamp01(
                deckScroll.verticalNormalizedPosition + y * StickScrollSpeed * Time.unscaledDeltaTime / overflow);
        }

        void Update()
        {
            // Si la selección se pierde (clic fuera), vuelve a Reiniciar para que el mando siga funcionando.
            if (!IsVisible) return;
            ScrollDeckWithStick();
            var es = EventSystem.current;
            if (es != null && es.currentSelectedGameObject == null) Select();
        }

        void Select()
        {
            if (restartButton != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(restartButton.gameObject);
        }
    }
}

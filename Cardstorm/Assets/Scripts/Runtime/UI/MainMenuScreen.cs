using Cardstorm.Core;
using Cardstorm.Localization;
using Cardstorm.Telemetry;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Cardstorm.UI
{
    // Menú principal.
    public class MainMenuScreen : ModalScreen
    {
        [SerializeField] Button playButton;
        [SerializeField] Button quitButton;

        [Header("Opcionales")]
        [Tooltip("Solo se puede pulsar si hay pantalla de desbloqueos.")]
        [SerializeField] Button unlocksButton;
        [Tooltip("Aviso antiguo bajo Desbloqueos: se oculta.")]
        [SerializeField] TMP_Text comingSoonText;
        [SerializeField] UnlocksScreen unlocks;
        [SerializeField] Button optionsButton;
        [SerializeField] OptionsScreen options;
        [Tooltip("Código de jugador, solo para leerlo.")]
        [SerializeField] TMP_Text codeText;
        [SerializeField] TMP_Text versionText;

        protected override void Awake()
        {
            base.Awake();
            if (options == null) options = FindFirstObjectByType<OptionsScreen>(FindObjectsInactive.Include);
            if (unlocks == null) unlocks = FindFirstObjectByType<UnlocksScreen>(FindObjectsInactive.Include);
            if (playButton != null) playButton.onClick.AddListener(Play);
            if (quitButton != null) quitButton.onClick.AddListener(Quit);
            if (optionsButton != null) optionsButton.onClick.AddListener(OpenOptions);
            if (unlocksButton != null)
            {
                unlocksButton.interactable = unlocks != null;
                unlocksButton.onClick.AddListener(OpenUnlocks);
            }
            if (comingSoonText != null) comingSoonText.gameObject.SetActive(false);
            L10n.Changed += ShowTexts;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            L10n.Changed -= ShowTexts;
            if (playButton != null) playButton.onClick.RemoveListener(Play);
            if (quitButton != null) quitButton.onClick.RemoveListener(Quit);
            if (optionsButton != null) optionsButton.onClick.RemoveListener(OpenOptions);
            if (unlocksButton != null) unlocksButton.onClick.RemoveListener(OpenUnlocks);
        }

        void Start()
        {
            ShowTexts();
            Open(lockInput: false);
        }

        protected override Selectable DefaultSelection() => playButton;

        void ShowTexts()
        {
            if (versionText != null) versionText.text = L10n.Format(L10nKeys.MenuVersion, Application.version);
            TelemetryUi.ShowCode(codeText, PlayerCodeStore.GetOrCreate());
        }

        void Play()
        {
            if (AcceptsInput) SceneFlow.LoadGameplay();
        }

        // Al volver, el foco regresa a Opciones (el último botón usado).
        void OpenOptions()
        {
            if (!AcceptsInput || options == null) return;
            SetSuspended(true);
            options.Show(() => SetSuspended(false));
        }

        void OpenUnlocks()
        {
            if (!AcceptsInput || unlocks == null) return;
            SetSuspended(true);
            unlocks.Show(() => SetSuspended(false));
        }

        void Quit()
        {
            if (AcceptsInput) SceneFlow.Quit();
        }
    }
}

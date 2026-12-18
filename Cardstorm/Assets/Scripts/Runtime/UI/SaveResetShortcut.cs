using Cardstorm.Localization;
using Cardstorm.Progression;
using Cardstorm.Telemetry;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Cardstorm.UI
{
    // Ctrl+Mayús+Supr en el menú principal borra la moneda y el árbol, para empezar de cero entre participantes.
    // Funciona en todas las builds. No toca el código de jugador ni los ajustes.
    public class SaveResetShortcut : MonoBehaviour
    {
        [Header("Opcionales")]
        [Tooltip("Aviso «Progreso borrado». Se oculta al empezar.")]
        [SerializeField] TMP_Text notice;
        [SerializeField, Min(0f)] float noticeTime = 2f;

        float hideAt = -1f;

        void Start()
        {
            if (notice != null) notice.gameObject.SetActive(false);
        }

        void Update()
        {
            if (hideAt >= 0f && Time.unscaledTime >= hideAt)
            {
                hideAt = -1f;
                if (notice != null) notice.gameObject.SetActive(false);
            }

            var k = Keyboard.current;
            if (k == null || !k.deleteKey.wasPressedThisFrame) return;
            if (!k.ctrlKey.isPressed || !k.shiftKey.isPressed) return;

            SaveStore.Reset();
            MetaLogWriter.Append(MetaLog.Reset);
            Debug.Log("Guardado borrado.");
            if (notice == null) return;
            notice.text = L10n.Get(L10nKeys.UnlocksResetDone);
            notice.gameObject.SetActive(true);
            hideAt = Time.unscaledTime + noticeTime;
        }
    }
}

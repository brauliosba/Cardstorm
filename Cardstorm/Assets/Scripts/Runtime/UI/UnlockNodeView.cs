using Cardstorm.Localization;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Cardstorm.UI
{
    public enum UnlockNodeState { Locked, Available, TooExpensive, Owned, Maxed }

    // Un nodo del árbol de desbloqueos: nombre arriba y, abajo, el coste o el nivel.
    [RequireComponent(typeof(Button))]
    public class UnlockNodeView : MonoBehaviour
    {
        [Tooltip("Id del nodo en el asset del árbol.")]
        [SerializeField] string nodeId;
        [SerializeField] Image frame;
        [SerializeField] TMP_Text nameText;
        [SerializeField] TMP_Text infoText;

        [Header("Opcionales")]
        [Tooltip("Icono de la piedra junto al coste. Se oculta cuando se muestra el nivel.")]
        [SerializeField] GameObject costIcon;
        [Tooltip("Línea hacia el padre. Toma el color del estado de este nodo.")]
        [SerializeField] Image line;

        Button button;
        CanvasGroup group;
        Tween wobble;
        Tween pop;

        public Button Button => button != null ? button : button = GetComponent<Button>();
        public string NodeId => nodeId;

        void OnDestroy()
        {
            wobble?.Kill();
            pop?.Kill();
        }

        public void Show(UnlockNodeState state, int level, int maxLevel, int nextCost)
        {
            if (group == null && !TryGetComponent(out group)) group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = state == UnlockNodeState.Locked ? HudColors.Locked.a : 1f;

            Color color = state switch
            {
                UnlockNodeState.Locked => Opaque(HudColors.Locked),
                UnlockNodeState.Owned or UnlockNodeState.Maxed => HudColors.Gold,
                _ => HudColors.Text,
            };
            if (frame != null) frame.color = color;
            if (line != null) line.color = state == UnlockNodeState.Locked ? HudColors.Locked : color;

            if (nameText != null) nameText.text = L10n.Get(L10nKeys.MetaName(nodeId), nodeId);

            bool showCost = state is UnlockNodeState.Available or UnlockNodeState.TooExpensive or UnlockNodeState.Locked;
            if (costIcon != null) costIcon.SetActive(showCost);
            if (infoText == null) return;
            infoText.text = state switch
            {
                UnlockNodeState.Maxed => L10n.Get(L10nKeys.UnlocksMaxed),
                UnlockNodeState.Owned => $"{level}/{maxLevel}",
                _ => nextCost.ToString(),
            };
            infoText.color = state switch
            {
                UnlockNodeState.TooExpensive => HudColors.NotEnough,
                UnlockNodeState.Owned or UnlockNodeState.Maxed => HudColors.Gold,
                _ => HudColors.Text,
            };
        }

        // Compra fallida.
        public void Wobble() => UiTweens.Wobble(transform, ref wobble);

        public void Bought()
        {
            if (infoText != null) UiTweens.Pop(infoText.transform, ref pop, 0.3f, 0.3f);
        }

        // El nodo se atenúa con el CanvasGroup; el marco va sin alfa para no sumarla dos veces.
        static Color Opaque(Color c) => new Color(c.r, c.g, c.b, 1f);
    }
}

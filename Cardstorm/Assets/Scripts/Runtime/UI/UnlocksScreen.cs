using System;
using System.Collections.Generic;
using Cardstorm.Audio;
using Cardstorm.Localization;
using Cardstorm.Progression;
using Cardstorm.Telemetry;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Cardstorm.UI
{
    // Árbol de desbloqueos del menú principal. Al seleccionar un nodo se ve su detalle; Enviar o clic lo compra.
    public class UnlocksScreen : ModalScreen
    {
        [SerializeField] MetaTreeDefinition tree;
        [SerializeField] UnlockNodeView[] nodes;
        [Tooltip("Total de piedras.")]
        [SerializeField] TMP_Text currencyText;
        [SerializeField] TMP_Text nameText;
        [SerializeField] TMP_Text effectText;
        [Tooltip("Coste del siguiente nivel, «Completo» o el nodo que falta.")]
        [SerializeField] TMP_Text costText;
        [SerializeField] Button backButton;

        [Header("Opcionales")]
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text levelText;
        [SerializeField] SfxCue buyCue;
        [SerializeField] SfxCue errorCue;

        readonly List<(Button button, UnityAction action)> listeners = new();
        MetaTree meta;
        Action closed;
        UnlockNodeView shown;

        protected override void Awake()
        {
            base.Awake();
            meta = tree != null ? tree.Build() : null;
            if (meta == null) Debug.LogWarning("UnlocksScreen no tiene árbol asignado.", this);
            foreach (var node in nodes)
            {
                if (node == null) continue;
                var view = node;
                UnityAction action = () => Buy(view);
                view.Button.onClick.AddListener(action);
                listeners.Add((view.Button, action));
            }
            if (backButton != null) backButton.onClick.AddListener(Back);
            L10n.Changed += Refresh;
            SaveStore.Changed += Refresh;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            L10n.Changed -= Refresh;
            SaveStore.Changed -= Refresh;
            foreach (var (button, action) in listeners)
                if (button != null) button.onClick.RemoveListener(action);
            if (backButton != null) backButton.onClick.RemoveListener(Back);
        }

        // onClose se llama al volver.
        public void Show(Action onClose)
        {
            closed = onClose;
            shown = null;
            Open(lockInput: false);
            Refresh();
        }

        protected override void Update()
        {
            base.Update();
            if (!IsVisible) return;
            var es = EventSystem.current;
            var selected = es != null ? es.currentSelectedGameObject : null;
            if (selected != null && selected.TryGetComponent(out UnlockNodeView view) && view != shown)
                ShowDetail(view);
            if (CancelPressed()) Back();
        }

        protected override Selectable DefaultSelection()
        {
            foreach (var node in nodes)
                if (node != null && IsSelectable(node.Button)) return node.Button;
            return backButton;
        }

        void Refresh()
        {
            if (titleText != null) titleText.text = L10n.Get(L10nKeys.UnlocksTitle);
            if (currencyText != null) currencyText.text = L10n.Format(L10nKeys.EndCurrencyTotal, CurrencyStore.Total);
            if (meta == null) return;
            var save = SaveStore.Data;
            foreach (var node in nodes)
            {
                if (node == null) continue;
                var def = meta.Find(node.NodeId);
                if (def == null) continue;
                int level = meta.Level(save, def.id);
                node.Show(State(save, def.id, level), level, Math.Max(1, def.maxLevel), meta.NextCost(def, level));
            }
            if (shown != null) ShowDetail(shown);
            else if (nodes.Length > 0) ShowDetail(nodes[0]);
        }

        UnlockNodeState State(SaveData save, string id, int level) => meta.Check(save, id) switch
        {
            MetaBuyCheck.Maxed => UnlockNodeState.Maxed,
            MetaBuyCheck.ParentLocked => UnlockNodeState.Locked,
            MetaBuyCheck.NotEnough => UnlockNodeState.TooExpensive,
            _ => level >= 1 ? UnlockNodeState.Owned : UnlockNodeState.Available,
        };

        void ShowDetail(UnlockNodeView view)
        {
            shown = view;
            var def = meta != null && view != null ? meta.Find(view.NodeId) : null;
            if (def == null) return;
            var save = SaveStore.Data;
            int level = meta.Level(save, def.id);
            int max = Math.Max(1, def.maxLevel);

            if (nameText != null) nameText.text = L10n.Get(L10nKeys.MetaName(def.id), def.id);
            if (effectText != null) effectText.text = L10n.Get(L10nKeys.MetaDescription(def.id), string.Empty);
            if (levelText != null) levelText.text = L10n.Format(L10nKeys.UnlocksLevel, level, max);
            if (costText == null) return;

            switch (State(save, def.id, level))
            {
                case UnlockNodeState.Maxed:
                    costText.text = L10n.Get(L10nKeys.UnlocksMaxed);
                    costText.color = HudColors.Gold;
                    break;
                case UnlockNodeState.Locked:
                    costText.text = L10n.Format(L10nKeys.UnlocksLocked, L10n.Get(L10nKeys.MetaName(def.parentId), def.parentId));
                    costText.color = HudColors.TextDim;
                    break;
                case UnlockNodeState.TooExpensive:
                    costText.text = L10n.Format(L10nKeys.UnlocksCost, meta.NextCost(def, level));
                    costText.color = HudColors.NotEnough;
                    break;
                default:
                    costText.text = L10n.Format(L10nKeys.UnlocksCost, meta.NextCost(def, level));
                    costText.color = HudColors.Text;
                    break;
            }
        }

        void Buy(UnlockNodeView view)
        {
            if (!AcceptsInput || meta == null || view == null) return;
            shown = view;
            if (meta.TryBuy(SaveStore.Data, view.NodeId, out int price))
            {
                // Save lanza SaveStore.Changed, que refresca la pantalla.
                SaveStore.Save();
                MetaLogWriter.Append(MetaLog.Purchase, view.NodeId, meta.Level(SaveStore.Data, view.NodeId), price);
                PlayUi(buyCue);
                view.Bought();
            }
            else
            {
                PlayUi(errorCue);
                view.Wobble();
            }
        }

        static void PlayUi(SfxCue cue)
        {
            var player = SfxPlayer.Instance;
            if (player != null && cue != null) player.PlayUi(cue);
        }

        void Back()
        {
            if (!AcceptsInput) return;
            Hide();
            var callback = closed;
            closed = null;
            callback?.Invoke();
        }
    }
}

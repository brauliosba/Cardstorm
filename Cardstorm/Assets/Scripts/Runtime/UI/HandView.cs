using Cardstorm.Cards;
using Cardstorm.Core;
using Cardstorm.Player;
using UnityEngine;

namespace Cardstorm.UI
{
    // La mano en cruz, como los botones: arriba, izquierda, derecha y abajo (la K, de utilidad).
    public class HandView : MonoBehaviour
    {
        [SerializeField] PlayerCards cards;
        [SerializeField] PlayerInputReader input;
        [SerializeField] CardSlotView[] slots;

        void Awake()
        {
            if (cards == null) cards = FindFirstObjectByType<PlayerCards>();
            if (input == null) input = FindFirstObjectByType<PlayerInputReader>();
        }

        void OnEnable()
        {
            if (input != null) input.DeviceChanged += RefreshKeyLabels;
            SettingsStore.BindingsChanged += RefreshKeyLabels;
            if (cards != null)
            {
                cards.CardPlayed += OnCardPlayed;
                cards.PlayFailed += OnPlayFailed;
            }
        }

        void OnDisable()
        {
            if (input != null) input.DeviceChanged -= RefreshKeyLabels;
            SettingsStore.BindingsChanged -= RefreshKeyLabels;
            if (cards != null)
            {
                cards.CardPlayed -= OnCardPlayed;
                cards.PlayFailed -= OnPlayFailed;
            }
        }

        void Start() => RefreshKeyLabels();

        void LateUpdate()
        {
            if (cards == null || cards.Deck == null) return;

            var deck = cards.Deck;
            bool info = input != null && input.CardInfoHeld;
            int count = Mathf.Min(slots.Length, HandSlots.Count);
            for (int i = 0; i < count; i++)
                slots[i].Refresh(deck.CycleFor(i), cards.Energy, HandSlots.Local(i), info);
        }

        void OnCardPlayed(int slot, CardInstance _)
        {
            if (slot < slots.Length) slots[slot].Played();
        }

        void OnPlayFailed(int slot, PlayResult result)
        {
            if (slot < slots.Length) slots[slot].Failed(result);
        }

        void RefreshKeyLabels()
        {
            if (input == null) return;
            int count = Mathf.Min(slots.Length, input.CardSlotCount);
            for (int i = 0; i < count; i++)
                slots[i].SetKeyLabel(input.CardBindingLabel(i));
        }
    }
}

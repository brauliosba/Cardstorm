using System.Collections.Generic;
using Cardstorm.Cards;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Cardstorm.UI
{
    // Energía en un anillo radial con el valor en el centro. Si no hay anillo, en segmentos,
    // uno por unidad, con el valor «N / Max» debajo.
    public class EnergyView : MonoBehaviour
    {
        // Sacudida al pulsar sin energía, como la de las cartas.
        const float ShakeTime = 0.15f;
        const float ShakeAmplitude = 8f;
        const float ShakeFrequency = 50f;

        [SerializeField] PlayerCards cards;

        [Header("Segmentos")]
        [Tooltip("Segmento de ejemplo (desactivado). Su primer hijo es el relleno.")]
        [SerializeField] RectTransform segmentTemplate;

        [SerializeField] RectTransform segmentContainer;
        [SerializeField] TMP_Text valueText;

        [Header("Anillo")]
        [Tooltip("Imagen con relleno radial.")]
        [SerializeField] Image ring;

        [SerializeField] TMP_Text ringValue;

        [Tooltip("Lo que se sacude al pulsar sin energía.")]
        [SerializeField] RectTransform shakeTarget;

        [SerializeField] Color fullColor = HudColors.Energy;
        [SerializeField] Color failColor = HudColors.NotEnough;
        [SerializeField, Min(0f)] float failFlashTime = 0.25f;

        readonly List<Image> fills = new();
        int shownValue = -1;
        int shownMax = -1;
        int shownRingValue = -1;

        Color ringBaseColor;
        Vector2 shakeBase;
        float shakeTimer;
        float failTimer;

        void Awake()
        {
            if (cards == null) cards = FindFirstObjectByType<PlayerCards>();
            if (segmentTemplate != null) segmentTemplate.gameObject.SetActive(false);
            if (ring != null) ringBaseColor = ring.color;
            if (shakeTarget != null) shakeBase = shakeTarget.anchoredPosition;
        }

        void OnEnable()
        {
            if (cards != null) cards.PlayFailed += OnPlayFailed;
        }

        void OnDisable()
        {
            if (cards != null) cards.PlayFailed -= OnPlayFailed;
        }

        void OnPlayFailed(int _, PlayResult result)
        {
            if (result != PlayResult.NotEnoughEnergy) return;
            shakeTimer = ShakeTime;
            failTimer = failFlashTime;
        }

        void LateUpdate()
        {
            if (cards == null || cards.Energy == null) return;

            var energy = cards.Energy;
            int max = Mathf.Max(1, Mathf.CeilToInt(energy.Max - 1e-4f));
            float current = energy.Current;
            int value = Mathf.FloorToInt(current + 1e-4f);

            if (segmentTemplate != null && segmentContainer != null)
            {
                if (max != fills.Count) BuildSegments(max);
                for (int i = 0; i < fills.Count; i++)
                    fills[i].fillAmount = Mathf.Clamp01(current - i);
            }

            if (valueText != null && (value != shownValue || max != shownMax))
            {
                shownValue = value;
                shownMax = max;
                valueText.SetText("{0} / {1}", value, max);
            }

            if (ringValue != null && value != shownRingValue)
            {
                shownRingValue = value;
                ringValue.SetText("{0}", value);
            }

            AnimateRing(current, energy.Max, Time.deltaTime);
        }

        void AnimateRing(float current, float max, float dt)
        {
            shakeTimer = Mathf.Max(0f, shakeTimer - dt);
            failTimer = Mathf.Max(0f, failTimer - dt);

            if (shakeTarget != null)
            {
                float shake = shakeTimer > 0f
                    ? Mathf.Sin(shakeTimer * ShakeFrequency) * ShakeAmplitude * (shakeTimer / ShakeTime)
                    : 0f;
                shakeTarget.anchoredPosition = shakeBase + new Vector2(shake, 0f);
            }

            if (ring == null) return;

            bool full = current >= max - 1e-4f;
            ring.fillAmount = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            ring.color = failTimer > 0f ? failColor : full ? fullColor : ringBaseColor;
        }

        // Solo cuando cambia la energía máxima.
        void BuildSegments(int count)
        {
            while (fills.Count < count)
            {
                var segment = Instantiate(segmentTemplate, segmentContainer);
                segment.name = $"Segment{fills.Count}";
                segment.gameObject.SetActive(true);
                fills.Add(segment.GetChild(0).GetComponent<Image>());
            }
            while (fills.Count > count)
            {
                var last = fills[fills.Count - 1];
                fills.RemoveAt(fills.Count - 1);
                Destroy(last.transform.parent.gameObject);
            }
        }
    }
}

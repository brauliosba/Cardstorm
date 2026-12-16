using UnityEngine;

namespace Cardstorm.Visuals
{
    // Pasa los sprites en bucle. Cada copia puede empezar en un fotograma distinto.
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteFlipbook : MonoBehaviour
    {
        [SerializeField] Sprite[] frames;
        [Tooltip("Fotogramas por segundo.")]
        [SerializeField] float fps = 12.5f;
        [SerializeField] bool randomStart = true;

        SpriteRenderer spriteRenderer;
        float time;

        void Awake() => spriteRenderer = GetComponent<SpriteRenderer>();

        void OnEnable()
        {
            time = randomStart && frames != null && fps > 0f ? Random.value * frames.Length / fps : 0f;
        }

        // Sin escala de tiempo: sigue animándose con el juego en pausa.
        void Update()
        {
            if (frames == null || frames.Length == 0 || fps <= 0f) return;
            time += Time.unscaledDeltaTime;
            spriteRenderer.sprite = frames[(int)(time * fps) % frames.Length];
        }
    }
}

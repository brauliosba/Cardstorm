using Cardstorm.Audio;
using Cardstorm.CameraRig;
using Cardstorm.Combat;
using Cardstorm.Telemetry;
using UnityEngine;

namespace Cardstorm.Player
{
    // Efecto, sonido y sacudida al revivir. Anota la reviviscencia en meta.csv con las que quedan como nivel.
    [RequireComponent(typeof(PlayerHealth))]
    public class ReviveFeedback : MonoBehaviour
    {
        [SerializeField] ParticleSystem vfx;
        [SerializeField] SfxCue sfx;
        [SerializeField] VfxManager vfxManager;
        [SerializeField] SfxPlayer sfxPlayer;
        [SerializeField] CameraShake cameraShake;
        [SerializeField] float shakeIntensity = 0.3f;
        [SerializeField] float shakeDuration = 0.3f;

        PlayerHealth health;

        void Awake() => health = GetComponent<PlayerHealth>();

        void Start()
        {
            if (vfxManager == null) vfxManager = FindFirstObjectByType<VfxManager>();
            if (sfxPlayer == null) sfxPlayer = FindFirstObjectByType<SfxPlayer>();
            if (cameraShake == null) cameraShake = FindFirstObjectByType<CameraShake>();
        }

        void OnEnable() => health.Revived += OnRevived;
        void OnDisable() => health.Revived -= OnRevived;

        void OnRevived()
        {
            if (vfxManager != null && vfx != null) vfxManager.Burst(vfx, transform.position);
            if (sfxPlayer != null && sfx != null) sfxPlayer.Play(sfx);
            if (cameraShake != null) cameraShake.AddShake(shakeIntensity, shakeDuration);
            MetaLogWriter.Append(MetaLog.Revive, level: health.Revives);
        }
    }
}

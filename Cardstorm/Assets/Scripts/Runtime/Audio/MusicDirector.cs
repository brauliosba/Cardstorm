using System.Collections.Generic;
using Cardstorm.Core;
using Cardstorm.Progression;
using Cardstorm.Spawning;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Serialization;

namespace Cardstorm.Audio
{
    // Elige la música: la de batalla, la de jefe mientras haya uno vivo y la del jefe final, que suma una capa
    // por fase. Cambia de pista con un fundido cruzado en tiempo real.
    public class MusicDirector : MonoBehaviour
    {
        [Tooltip("Vacío en el menú: entonces suena solo la pista del menú.")]
        [SerializeField] WaveSpawner spawner;

        [Header("Mixer (opcional)")]
        [SerializeField] AudioMixer mixer;
        [SerializeField] string volumeParameter = "MusicVolume";
        [SerializeField] AudioMixerGroup musicGroup;
        [Tooltip("Se activa mientras la partida está congelada (pausa, subida de nivel, fin).")]
        [SerializeField] AudioMixerSnapshot pausedSnapshot;
        [SerializeField] AudioMixerSnapshot normalSnapshot;
        [SerializeField, Min(0f)] float snapshotTime = 0.3f;

        [Header("Pistas")]
        [SerializeField] AudioClip menuTrack;
        [FormerlySerializedAs("midTrack")]
        [SerializeField] AudioClip battleTrack;
        [SerializeField] AudioClip bossTrack;
        [Tooltip("Opcional. Sin ella, el jefe final usa la pista de jefe.")]
        [SerializeField] AudioClip finalBossTrack;
        [SerializeField] string finalBossId = "ojo_tormenta";

        [Header("Capas del jefe final")]
        [Tooltip("Se suman a la pista del jefe final: la primera desde la fase 2, la segunda desde la 3... " +
                 "Deben durar lo mismo que ella.")]
        [SerializeField] AudioClip[] finalBossLayers = new AudioClip[0];
        [Tooltip("Segundos en que entra una capa, en tiempo real.")]
        [SerializeField, Min(0.01f)] float layerFade = 1f;

        [SerializeField, Range(0f, 1f)] float volume = 1f;
        [Tooltip("Segundos del fundido cruzado, en tiempo real.")]
        [SerializeField, Min(0.01f)] float crossfade = 2f;

        // Desfase máximo entre una capa y la pista del jefe final antes de recolocarla.
        const int MaxDriftSamples = 2048;

        readonly List<string> bosses = new List<string>();
        AudioSource[] sources;
        AudioSource[] layers;
        float[] layerLevels;
        int activeSource;
        int finalSource = -1;
        float fade = 1f;
        bool paused;
        int finalBossPhase;

        void Awake()
        {
            sources = new AudioSource[2];
            for (int i = 0; i < sources.Length; i++) sources[i] = CreateSource();

            layers = new AudioSource[finalBossTrack != null ? finalBossLayers.Length : 0];
            layerLevels = new float[layers.Length];
            for (int i = 0; i < layers.Length; i++) layers[i] = CreateSource();
        }

        AudioSource CreateSource()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.ignoreListenerPause = true;
            source.priority = 0;
            source.volume = 0f;
            source.outputAudioMixerGroup = musicGroup;
            return source;
        }

        void OnEnable()
        {
            GameSettings.Changed += ApplyVolume;
            RunEvents.BossSpawned += OnBossSpawned;
            RunEvents.BossKilled += OnBossGone;
            RunEvents.BossRetreated += OnBossGone;
            RunEvents.BossPhaseChanged += OnBossPhaseChanged;
        }

        void OnDisable()
        {
            GameSettings.Changed -= ApplyVolume;
            RunEvents.BossSpawned -= OnBossSpawned;
            RunEvents.BossKilled -= OnBossGone;
            RunEvents.BossRetreated -= OnBossGone;
            RunEvents.BossPhaseChanged -= OnBossPhaseChanged;
        }

        void Start()
        {
            ApplyVolume();
            if (normalSnapshot != null) normalSnapshot.TransitionTo(0f);
            SwitchTo(Desired());
        }

        void Update()
        {
            SwitchTo(Desired());
            UpdatePaused();

            if (fade < 1f)
            {
                fade = Mathf.Min(1f, fade + Time.unscaledDeltaTime / crossfade);
                if (fade >= 1f) StopSource(1 - activeSource);
            }

            UpdateLayers();
            ApplySourceVolumes();
        }

        AudioClip Desired()
        {
            if (spawner == null) return menuTrack;
            if (bosses.Count > 0)
            {
                if (finalBossTrack != null && bosses.Contains(finalBossId)) return finalBossTrack;
                if (bossTrack != null) return bossTrack;
            }
            return battleTrack;
        }

        void SwitchTo(AudioClip clip)
        {
            if (sources[activeSource].clip == clip) return;

            // Si se cambia en mitad de un fundido, la pista que se iba se corta y la que entraba pasa a irse.
            StopSource(1 - activeSource);
            activeSource = 1 - activeSource;

            var next = sources[activeSource];
            next.clip = clip;
            next.volume = 0f;
            fade = 0f;
            if (clip == null) return;

            if (clip == finalBossTrack && layers.Length > 0) StartFinalBoss(next);
            else next.Play();
        }

        // La pista del jefe final y sus capas arrancan en el mismo instante del reloj de audio para ir a la par.
        void StartFinalBoss(AudioSource main)
        {
            double start = AudioSettings.dspTime + 0.1;
            main.PlayScheduled(start);
            finalSource = activeSource;
            for (int i = 0; i < layers.Length; i++)
            {
                layerLevels[i] = 0f;
                layers[i].clip = finalBossLayers[i];
                layers[i].volume = 0f;
                if (layers[i].clip != null) layers[i].PlayScheduled(start);
            }
        }

        void StopSource(int index)
        {
            var source = sources[index];
            source.Stop();
            source.clip = null;
            if (index != finalSource) return;

            finalSource = -1;
            foreach (var layer in layers)
            {
                layer.Stop();
                layer.clip = null;
            }
        }

        // La capa i suena desde la fase i + 1 y se queda aunque el jefe vuelva a una fase anterior.
        void UpdateLayers()
        {
            if (finalSource < 0) return;
            var main = sources[finalSource];
            for (int i = 0; i < layers.Length; i++)
            {
                if (finalBossPhase >= i + 1)
                    layerLevels[i] = Mathf.Min(1f, layerLevels[i] + Time.unscaledDeltaTime / layerFade);

                var layer = layers[i];
                if (layer.isPlaying && main.isPlaying && Drift(layer, main) > MaxDriftSamples)
                    layer.timeSamples = main.timeSamples;
            }
        }

        // Distancia en muestras dentro del bucle: justo en el empalme una va al final y la otra al principio.
        static int Drift(AudioSource layer, AudioSource main)
        {
            int length = main.clip.samples;
            int d = Mathf.Abs(layer.timeSamples - main.timeSamples);
            return Mathf.Min(d, length - d);
        }

        void ApplySourceVolumes()
        {
            float scale = volume * (mixer != null ? 1f : GameSettings.Current.MusicVolume);
            sources[activeSource].volume = fade * scale;
            sources[1 - activeSource].volume = (1f - fade) * scale;

            if (finalSource < 0) return;
            float main = sources[finalSource].volume;
            for (int i = 0; i < layers.Length; i++) layers[i].volume = layerLevels[i] * main;
        }

        void ApplyVolume()
        {
            if (mixer != null) mixer.SetFloat(volumeParameter, AudioMath.LinearToDb(GameSettings.Current.MusicVolume));
            if (sources != null) ApplySourceVolumes();
        }

        // La partida está congelada cuando el tiempo está parado: pausa, subida de nivel, tienda y fin.
        void UpdatePaused()
        {
            if (pausedSnapshot == null || normalSnapshot == null || spawner == null) return;
            bool now = Time.timeScale == 0f;
            if (now == paused) return;
            paused = now;
            (paused ? pausedSnapshot : normalSnapshot).TransitionTo(snapshotTime);
        }

        void OnBossSpawned(double time, string bossId)
        {
            bosses.Add(bossId ?? string.Empty);
            if (bossId == finalBossId) finalBossPhase = 0;
        }

        void OnBossPhaseChanged(double time, string bossId, int phase)
        {
            if (bossId == finalBossId) finalBossPhase = Mathf.Max(finalBossPhase, phase);
        }

        void OnBossGone(double time, string bossId) => bosses.Remove(bossId ?? string.Empty);
    }
}

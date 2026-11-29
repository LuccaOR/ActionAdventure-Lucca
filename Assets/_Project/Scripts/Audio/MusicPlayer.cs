using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SlimeHunter.Audio
{
    /// <summary>
    /// Toca a música e o som de ambiente da área atual com crossfade (as AtmosphereZones pedem a faixa).
    /// O Rei e a cutscene final sobrepõem a música (SetOverride). As faixas são compostas em segundo plano
    /// na primeira vez que tocam.
    /// </summary>
    public class MusicPlayer : MonoBehaviour
    {
        public static float MusicVolume = 0.45f;
        public static float AmbienceVolume = 0.35f;
        const float Fade = 2.2f;

        static MusicPlayer instance;
        static readonly Dictionary<MusicTrack, AudioClip> musicClips = new Dictionary<MusicTrack, AudioClip>();
        static readonly Dictionary<Ambience, AudioClip> ambClips = new Dictionary<Ambience, AudioClip>();
        static readonly Dictionary<MusicTrack, Task<float[]>> musicJobs = new Dictionary<MusicTrack, Task<float[]>>();
        static readonly Dictionary<Ambience, Task<float[]>> ambJobs = new Dictionary<Ambience, Task<float[]>>();

        AudioSource[] music = new AudioSource[2];
        AudioSource[] amb = new AudioSource[2];
        int musicActive, ambActive;
        MusicTrack areaTrack = MusicTrack.None, overrideTrack = MusicTrack.None, playing = MusicTrack.None;
        Ambience areaAmb = Ambience.None, playingAmb = Ambience.None;

        /// <summary>Faixa tocando agora (testes).</summary>
        public static MusicTrack Playing => instance != null ? instance.playing : MusicTrack.None;
        public static Ambience PlayingAmbience => instance != null ? instance.playingAmb : Ambience.None;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { instance = null; }

        static MusicPlayer Get()
        {
            if (instance != null) return instance;
            var go = new GameObject("MusicPlayer (musica e ambiente)");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<MusicPlayer>();
            return instance;
        }

        void Awake()
        {
            for (int i = 0; i < 2; i++)
            {
                music[i] = NewSource("Musica " + i);
                amb[i] = NewSource("Ambiente " + i);
            }
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void OnDestroy() => SceneManager.sceneLoaded -= OnSceneLoaded;

        void OnSceneLoaded(Scene s, LoadSceneMode m) => overrideTrack = MusicTrack.None;

        AudioSource NewSource(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var a = go.AddComponent<AudioSource>();
            a.loop = true; a.playOnAwake = false; a.spatialBlend = 0f; a.volume = 0f;
            return a;
        }

        /// <summary>Faixa e ambiente da área em que o jogador está.</summary>
        public static void Request(MusicTrack track, Ambience ambience)
        {
            if (!Application.isPlaying) return;
            var p = Get();
            p.areaTrack = track;
            p.areaAmb = ambience;
        }

        /// <summary>Música por cima da área (chefe, final). None devolve a da área.</summary>
        public static void SetOverride(MusicTrack track)
        {
            if (!Application.isPlaying) return;
            // Ao fechar a cena o Rei se desliga e pede "None": não recriar o player só para isso.
            if (instance == null && track == MusicTrack.None) return;
            Get().overrideTrack = track;
        }

        void Update()
        {
            var want = overrideTrack != MusicTrack.None ? overrideTrack : areaTrack;
            if (want != playing && Ready(want, musicClips, musicJobs, Composer.Music))
            {
                playing = want;
                musicActive = 1 - musicActive;
                var src = music[musicActive];
                src.clip = want == MusicTrack.None ? null : musicClips[want];
                if (src.clip != null) { src.time = 0f; src.Play(); }
            }
            if (areaAmb != playingAmb && Ready(areaAmb, ambClips, ambJobs, Composer.Ambient))
            {
                playingAmb = areaAmb;
                ambActive = 1 - ambActive;
                var src = amb[ambActive];
                src.clip = areaAmb == Ambience.None ? null : ambClips[areaAmb];
                if (src.clip != null) src.Play();
            }

            float k = Time.unscaledDeltaTime / Fade;
            for (int i = 0; i < 2; i++)
            {
                Toward(music[i], i == musicActive && music[i].clip != null ? MusicVolume : 0f, k);
                Toward(amb[i], i == ambActive && amb[i].clip != null ? AmbienceVolume : 0f, k);
            }
        }

        static void Toward(AudioSource s, float target, float k)
        {
            s.volume = Mathf.MoveTowards(s.volume, target, k);
            if (s.volume <= 0f && target <= 0f && s.isPlaying) s.Stop();
        }

        /// <summary>True quando o clipe já existe; senão dispara/acompanha a geração em segundo plano.</summary>
        static bool Ready<T>(T key, Dictionary<T, AudioClip> clips, Dictionary<T, Task<float[]>> jobs, System.Func<T, float[]> make)
        {
            if (System.Convert.ToInt32(key) == 0) return true; // None
            if (clips.ContainsKey(key) && clips[key] != null) return true;
            if (!jobs.TryGetValue(key, out var job)) { jobs[key] = Task.Run(() => make(key)); return false; }
            if (!job.IsCompleted) return false;
            jobs.Remove(key);
            if (job.IsFaulted) { Debug.LogWarning("[MusicPlayer] Falha ao compor " + key + ": " + job.Exception); clips[key] = null; return true; }
            var data = job.Result;
            var clip = AudioClip.Create(key.ToString(), data.Length, 1, Synth.Rate, false);
            clip.SetData(data, 0);
            clips[key] = clip;
            return true;
        }
    }
}

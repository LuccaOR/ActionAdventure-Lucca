using SlimeHunter.Core;
using SlimeHunter.Player;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.Playables;

namespace SlimeHunter.Story
{
    /// <summary>
    /// Toca uma cutscene feita no Timeline (PlayableDirector com câmeras Cinemachine, atores animados e falas).
    /// Durante a cutscene: controle do jogador desligado, interface escondida e os atores ligados.
    /// Enter pula. No fim: devolve o controle e chama onFinished.
    /// </summary>
    [RequireComponent(typeof(PlayableDirector))]
    public class Cutscene : MonoBehaviour
    {
        [Tooltip("Onde o jogador fica durante a cutscene (e continua depois). Vazio = não move.")]
        [SerializeField] Transform playerSpot;
        [Tooltip("Objetos ligados só durante a cutscene (atores, câmeras).")]
        [SerializeField] GameObject[] actors = new GameObject[0];
        [SerializeField] bool skippable = true;
        [Tooltip("Devolve o controle ao jogador no fim (false no final do jogo: a cena recarrega).")]
        [SerializeField] bool returnControl = true;
        [SerializeField] UnityEvent onFinished = new UnityEvent();
        [Tooltip("Música por cima da área durante a cutscene (None = a da área).")]
        [SerializeField] Audio.MusicTrack music = Audio.MusicTrack.None;

        PlayableDirector director;
        PlayerController player;
        bool playing;

        /// <summary>Cutscene tocando agora (para testes e para outros sistemas esperarem).</summary>
        public static Cutscene Current { get; private set; }
        public bool IsPlaying => playing;
        public UnityEvent OnFinished => onFinished;
        public double Duration => director != null ? director.duration : 0d;
        public int TimesPlayed { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        void Awake()
        {
            director = GetComponent<PlayableDirector>();
            director.playOnAwake = false;
            director.stopped += OnStopped;
            SetActors(false);
        }

        void OnDestroy()
        {
            if (director != null) director.stopped -= OnStopped;
            if (Current == this) Current = null;
        }

        public void Play()
        {
            if (playing) return;
            player = FindAnyObjectByType<PlayerController>();
            if (player != null)
            {
                if (playerSpot != null)
                {
                    player.SetCheckpoint(playerSpot.position, playerSpot.rotation);
                    player.GetComponent<PlayerMotor>().Teleport(playerSpot.position, playerSpot.rotation);
                }
                SetPlayerControl(false);
            }
            SetActors(true);
            if (music != Audio.MusicTrack.None) Audio.MusicPlayer.SetOverride(music);
            playing = true;
            Current = this;
            TimesPlayed++;
            director.time = 0d;
            director.Play();
        }

        void Update()
        {
            if (!playing || !skippable) return;
            var kb = Keyboard.current;
            if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)) Skip();
        }

        public void Skip()
        {
            if (!playing) return;
            director.time = director.duration;
            director.Evaluate();
            director.Stop(); // dispara OnStopped
        }

        void OnStopped(PlayableDirector d)
        {
            if (!playing) return;
            playing = false;
            if (Current == this) Current = null;
            SetActors(false);
            if (music != Audio.MusicTrack.None && returnControl) Audio.MusicPlayer.SetOverride(Audio.MusicTrack.None);
            if (player != null && returnControl) SetPlayerControl(true);
            onFinished.Invoke();
        }

        void SetActors(bool on)
        {
            foreach (var a in actors) if (a != null) a.SetActive(on);
        }

        void SetPlayerControl(bool on)
        {
            var input = player.GetComponent<PlayerInputReader>();
            if (input != null) input.SetGameplayEnabled(on);
            var look = player.GetComponent<PlayerLook>();
            if (look != null) look.enabled = on;
            var hud = player.GetComponent<PlayerHUD>();
            if (hud != null) hud.ShowHud = on;
            var size = player.GetComponent<PlayerSize>();
            if (size != null) size.IsInvulnerable = !on && !returnControl; // final: nada mais machuca
        }

        // ---------- Ações chamadas por sinais do Timeline (SignalReceiver) ----------

        public void ShakeBig() => CameraShake.Self(Vector3.down * 0.9f, CameraShake.Shape.Rumble);
        public void ShakeSmall() => CameraShake.Self(Vector3.down * 0.3f, CameraShake.Shape.Bump);
        public void HintAfter(string text) => PlayerHUD.ShowHint(text, 5f, 10);
    }
}

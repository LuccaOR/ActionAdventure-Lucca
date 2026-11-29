using SlimeHunter.Player;
using SlimeHunter.Puzzles;
using UnityEngine;
using UnityEngine.Events;

namespace SlimeHunter.Save
{
    /// <summary>
    /// Start diegético: na Clareira do Título o jogador escolhe pulando dentro de um ovo de gosma.
    ///   Novo Jogo  → apaga o save e leva ao início do tutorial (onChosen: gancho para a cutscene de abertura).
    ///   Continuar  → carrega o save (fica rachado/cinza se não houver save).
    ///   Sair       → fecha o jogo.
    /// Os ovos balançam, brilham e reagem ao toque; o rótulo é texto no mundo.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class TitleEgg : MonoBehaviour
    {
        public enum Choice { NewGame, Continue, Quit }

        [SerializeField] Choice choice = Choice.NewGame;
        [Tooltip("Novo Jogo: onde o jogador começa (SpawnDoTutorial).")]
        [SerializeField] Transform target;
        [SerializeField] Transform egg;
        [SerializeField] TextMesh label;
        [SerializeField] Light glow;
        [SerializeField] Color color = new Color(0.4f, 1f, 0.45f);
        [SerializeField] Color emptyColor = new Color(0.4f, 0.4f, 0.45f);
        [SerializeField] string text = "Novo Jogo";
        [SerializeField] UnityEvent onChosen = new UnityEvent();

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        Collider zone;
        Renderer eggRenderer;
        MaterialPropertyBlock mpb;
        Vector3 eggScale;
        bool playerInside;
        float touchedAt = float.NegativeInfinity;
        float phase;

        public Choice Kind => choice;
        public UnityEvent OnChosen => onChosen;
        /// <summary>Continuar sem save fica "vazio".</summary>
        public bool Available => choice != Choice.Continue || SaveGame.HasSave;

        void Reset() => GetComponent<Collider>().isTrigger = true;

        void Awake()
        {
            zone = GetComponent<Collider>();
            phase = Random.value * 10f;
            if (egg != null)
            {
                eggScale = egg.localScale;
                eggRenderer = egg.GetComponent<Renderer>();
            }
        }

        void Update()
        {
            PlayerSize p = PlayerZone.Find(zone);
            bool inside = p != null;
            if (inside && !playerInside) Choose(p.GetComponent<PlayerController>());
            playerInside = inside;
            Animate();
        }

        public void Choose(PlayerController player)
        {
            if (player == null) return;
            touchedAt = Time.time;
            if (Available) Audio.SlimeAudio.Play(Audio.SlimeAudio.Sfx.Confirm, null, 0.9f);
            switch (choice)
            {
                case Choice.NewGame:
                    SaveGame.Delete();
                    if (target != null)
                    {
                        player.SetCheckpoint(target.position, target.rotation);
                        player.GetComponent<PlayerMotor>().Teleport(target.position, target.rotation);
                    }
                    PlayerHUD.Fade(0.8f);
                    onChosen.Invoke();
                    break;

                case Choice.Continue:
                    if (!SaveGame.HasSave) return; // ovo rachado só balança
                    PlayerHUD.Fade(0.8f);
                    if (SaveGame.Load(player)) onChosen.Invoke();
                    break;

                case Choice.Quit:
                    onChosen.Invoke();
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
#else
                    Application.Quit();
#endif
                    break;
            }
        }

        void Animate()
        {
            bool ok = Available;
            float t = Time.time - touchedAt;
            if (egg != null)
            {
                // Balanço de gelatina; tocar dá um tremelique (mais forte se o ovo estiver vazio).
                float wob = Mathf.Sin(Time.time * 2.2f + phase) * 0.05f;
                float hit = t < 0.6f ? Mathf.Sin(t * 40f) * (1f - t / 0.6f) * (ok ? 0.12f : 0.2f) : 0f;
                egg.localScale = new Vector3(eggScale.x * (1f + wob + hit), eggScale.y * (1f - wob - hit), eggScale.z * (1f + wob + hit));
                egg.localRotation = Quaternion.Euler(0f, 0f, ok ? 0f : Mathf.Sin(Time.time * 1.3f + phase) * 6f);
            }

            Color c = ok ? color : emptyColor;
            if (eggRenderer != null)
            {
                if (mpb == null) mpb = new MaterialPropertyBlock();
                eggRenderer.GetPropertyBlock(mpb);
                mpb.SetColor(BaseColorId, c);
                mpb.SetColor(EmissionId, ok ? c * (0.45f + Mathf.Sin(Time.time * 2f + phase) * 0.15f) : Color.black);
                eggRenderer.SetPropertyBlock(mpb);
            }
            if (glow != null)
            {
                glow.enabled = ok;
                glow.color = c;
            }
            if (label != null)
            {
                label.text = ok ? text : text + "\n<size=46>(nenhum save... blorp?)</size>";
                label.color = ok ? Color.white : new Color(0.7f, 0.7f, 0.75f);
            }
        }
    }
}

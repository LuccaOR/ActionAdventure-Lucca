using System.Collections.Generic;
using UnityEngine;

namespace SlimeHunter.Story
{
    /// <summary>
    /// Balão de fala no mundo, em cima de quem fala (diálogos dos slimes: só onomatopeias — Glunb, Blorp...).
    /// O texto aparece letra a letra com um "glub" sintetizado (sem arquivo de áudio) e o balão some sozinho.
    /// Uso: SpeechBubble.Say(transformDoPersonagem, "Glunb?", 2f, tom).
    /// </summary>
    public class SpeechBubble : MonoBehaviour
    {
        const float CharsPerSecond = 22f;

        static readonly Dictionary<Transform, SpeechBubble> bubbles = new Dictionary<Transform, SpeechBubble>();
        static AudioClip blip;
        static Font font;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { bubbles.Clear(); LastText = null; }

        /// <summary>Última fala mostrada (para testes).</summary>
        public static string LastText { get; private set; }

        Transform speaker;
        TextMesh text;
        Transform plate;
        AudioSource audioSource;
        string full;
        float start, until, pitch, height;
        int shownChars;

        /// <param name="pitch">Tom da voz: 1 normal, &gt;1 slime pequeno, &lt;1 Rei.</param>
        /// <param name="height">Altura acima do topo do personagem (0 = automática).</param>
        public static void Say(Transform speaker, string line, float seconds, float pitch = 1f, float height = 0f)
        {
            if (speaker == null || string.IsNullOrEmpty(line)) return;
            if (!bubbles.TryGetValue(speaker, out var b) || b == null)
            {
                var go = new GameObject("Balao de Fala (" + speaker.name + ")");
                b = go.AddComponent<SpeechBubble>();
                b.Build(speaker);
                bubbles[speaker] = b;
            }
            b.Begin(line, seconds, pitch, height);
            LastText = line;
        }

        public static void Hide(Transform speaker)
        {
            if (speaker != null && bubbles.TryGetValue(speaker, out var b) && b != null) b.until = 0f;
        }

        void Build(Transform who)
        {
            speaker = who;
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var plateGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            plateGo.name = "Fundo";
            Destroy(plateGo.GetComponent<Collider>());
            plateGo.transform.SetParent(transform, false);
            plateGo.transform.localPosition = new Vector3(0f, 0f, 0.02f);
            var pr = plateGo.GetComponent<MeshRenderer>();
            // Material em Resources (garante o shader no build); Sprites/Default só como reserva no Editor.
            var mat = Resources.Load<Material>("M_Balao");
            pr.sharedMaterial = mat != null ? mat : new Material(Shader.Find("Sprites/Default")) { color = new Color(1f, 1f, 1f, 0.92f) };
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            plate = plateGo.transform;

            var textGo = new GameObject("Texto");
            textGo.transform.SetParent(transform, false);
            text = textGo.AddComponent<TextMesh>();
            text.font = font;
            text.fontSize = 64;
            text.characterSize = 0.022f;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = new Color(0.1f, 0.15f, 0.12f);
            textGo.GetComponent<MeshRenderer>().sharedMaterial = font.material;

            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0.6f;
            audioSource.volume = 0.5f;
            audioSource.clip = Blip();
        }

        void Begin(string line, float seconds, float voicePitch, float h)
        {
            full = line;
            start = Time.time;
            until = Time.time + Mathf.Max(0.6f, seconds);
            pitch = voicePitch;
            height = h;
            shownChars = 0;
            text.text = "";
            gameObject.SetActive(true);
        }

        void LateUpdate()
        {
            if (speaker == null || !speaker.gameObject.activeInHierarchy || Time.time > until)
            {
                gameObject.SetActive(false);
                return;
            }

            int n = Mathf.Min(full.Length, Mathf.FloorToInt((Time.time - start) * CharsPerSecond) + 1);
            if (n != shownChars)
            {
                // "Glub" a cada 2 letras (não em espaços), com tom levemente aleatório.
                for (int i = shownChars; i < n; i++)
                    if (i % 2 == 0 && full[i] != ' ' && audioSource.isActiveAndEnabled)
                    {
                        audioSource.pitch = pitch * Random.Range(0.85f, 1.2f);
                        audioSource.PlayOneShot(audioSource.clip);
                    }
                shownChars = n;
                text.text = full.Substring(0, n);
                float w = Mathf.Max(3, full.Length) * 0.1f + 0.35f;
                plate.localScale = new Vector3(w, 0.42f, 1f);
            }

            // Em cima da cabeça de quem fala, virado para a câmera; pulinho ao entrar.
            // Topo de tudo que o personagem tem (corpo + coroa...), sem contar o próprio balão.
            float top = speaker.position.y + 1f;
            bool any = false;
            foreach (var r in speaker.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || r is ParticleSystemRenderer) continue;
                top = any ? Mathf.Max(top, r.bounds.max.y) : r.bounds.max.y;
                any = true;
            }
            float pop = Mathf.Clamp01((Time.time - start) / 0.15f);
            transform.position = new Vector3(speaker.position.x, top + (height > 0f ? height : 0.55f) + (1f - pop) * -0.2f, speaker.position.z);
            var cam = Camera.main;
            if (cam != null)
            {
                Vector3 dir = transform.position - cam.transform.position;
                float dist = dir.magnitude;
                if (dist > 0.01f) transform.rotation = Quaternion.LookRotation(dir);
                // Legível de longe (o Rei fala do outro lado da arena).
                transform.localScale = Vector3.one * Mathf.Clamp(dist / 6f, 0.5f, 3f) * Mathf.Lerp(0.6f, 1f, pop);
            }
        }

        /// <summary>Som curto de gosma: seno caindo de tom com envelope, gerado uma vez.</summary>
        static AudioClip Blip()
        {
            if (blip != null) return blip;
            const int rate = 22050;
            int len = rate / 12;
            var data = new float[len];
            float phase = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float freq = Mathf.Lerp(520f, 260f, t) + Mathf.Sin(t * 60f) * 30f; // "bloop" com tremido
                phase += 2f * Mathf.PI * freq / rate;
                float env = Mathf.Sin(Mathf.PI * Mathf.Min(1f, t * 1.4f)) * (1f - t);
                data[i] = Mathf.Sin(phase) * env * 0.6f;
            }
            blip = AudioClip.Create("GlubBlip", len, 1, rate, false);
            blip.SetData(data, 0);
            return blip;
        }
    }
}

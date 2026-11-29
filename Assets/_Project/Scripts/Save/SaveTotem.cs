using SlimeHunter.Core;
using SlimeHunter.Player;
using SlimeHunter.Puzzles;
using UnityEngine;

namespace SlimeHunter.Save
{
    /// <summary>
    /// Totem de gosma (save diegético): encostar nele grava o jogo e vira o checkpoint.
    /// O cristal do totem acende e pulsa, a luz pisca e um "Glub! Salvo" sobe no ar (texto no mundo, sem UI na tela).
    /// O totem usado por último fica verde; os outros ficam azul-claro, apagados.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class SaveTotem : MonoBehaviour
    {
        [Tooltip("Onde o jogador renasce/continua (na frente do totem).")]
        [SerializeField] Transform spawnPoint;
        [SerializeField] Transform crystal;
        [SerializeField] Light glow;
        [SerializeField] TextMesh floatingText;
        [SerializeField] string savedMessage = "Glub! Progresso salvo";

        [Header("Cores")]
        [SerializeField] Color idleColor = new Color(0.35f, 0.75f, 1f);
        [SerializeField] Color activeColor = new Color(0.35f, 1f, 0.45f);
        [SerializeField] float idleLight = 1.2f;
        [SerializeField] float activeLight = 2.5f;
        [SerializeField] float flashLight = 9f;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        Collider zone;
        Renderer crystalRenderer;
        MaterialPropertyBlock mpb;
        Vector3 crystalBase;
        Vector3 textBase;
        bool playerInside;
        float savedAt = float.NegativeInfinity;

        public string Key => SaveGame.KeyOf(this);
        public bool IsActive => SaveGame.LastTotem == Key;
        public Transform SpawnPoint => spawnPoint != null ? spawnPoint : transform;
        public int SaveCount { get; private set; }

        void Reset() => GetComponent<Collider>().isTrigger = true;

        void Awake()
        {
            zone = GetComponent<Collider>();
            if (crystal != null)
            {
                crystalBase = crystal.localPosition;
                crystalRenderer = crystal.GetComponentInChildren<Renderer>();
            }
            if (floatingText != null)
            {
                textBase = floatingText.transform.localPosition;
                floatingText.gameObject.SetActive(false);
            }
        }

        void Update()
        {
            PlayerSize p = PlayerZone.Find(zone);
            bool inside = p != null;
            if (inside && !playerInside) Use(p.GetComponent<PlayerController>());
            playerInside = inside;
            Animate();
        }

        /// <summary>Grava o jogo neste totem (também usado pelos testes).</summary>
        public void Use(PlayerController player)
        {
            if (player == null || player.IsGameOver) return;
            var at = SpawnPoint;
            player.SetCheckpoint(at.position, at.rotation);
            SaveGame.Save(player, Key);
            Audio.SlimeAudio.Play(Audio.SlimeAudio.Sfx.Save, transform.position, 1f);
            SaveCount++;
            savedAt = Time.time;
            CameraShake.Self(Vector3.down * 0.15f, CameraShake.Shape.Bump);
            Fx.Play(Fx.Id.SaveSparkle, crystal != null ? crystal.position : transform.position + Vector3.up * 1.9f, Quaternion.identity, activeColor);
        }

        void Animate()
        {
            float t = Time.time - savedAt;
            bool active = IsActive;

            if (crystal != null)
            {
                float punch = t < 0.5f ? Mathf.Sin(t / 0.5f * Mathf.PI) * 0.35f : 0f;
                crystal.localPosition = crystalBase + Vector3.up * (Mathf.Sin(Time.time * 1.6f) * 0.12f);
                crystal.Rotate(0f, (active ? 70f : 35f) * Time.deltaTime, 0f, Space.World);
                crystal.localScale = Vector3.one * (1f + punch);
            }

            Color c = active ? activeColor : idleColor;
            if (crystalRenderer != null)
            {
                if (mpb == null) mpb = new MaterialPropertyBlock();
                crystalRenderer.GetPropertyBlock(mpb);
                float pulse = active ? 0.7f + Mathf.Sin(Time.time * 3f) * 0.25f : 0.3f;
                mpb.SetColor(BaseColorId, c);
                mpb.SetColor(EmissionId, c * (pulse + (t < 0.6f ? 1.5f * (1f - t / 0.6f) : 0f)));
                crystalRenderer.SetPropertyBlock(mpb);
            }

            if (glow != null)
            {
                glow.color = c;
                float baseI = active ? activeLight : idleLight;
                glow.intensity = t < 0.8f ? Mathf.Lerp(flashLight, baseI, t / 0.8f) : baseI;
            }

            if (floatingText != null)
            {
                bool show = t < 2.2f;
                if (floatingText.gameObject.activeSelf != show) floatingText.gameObject.SetActive(show);
                if (show)
                {
                    floatingText.text = savedMessage;
                    floatingText.transform.localPosition = textBase + Vector3.up * (t * 0.45f);
                    Color tc = activeColor; tc.a = Mathf.Clamp01(2.2f - t);
                    floatingText.color = tc;
                }
            }
        }
    }
}

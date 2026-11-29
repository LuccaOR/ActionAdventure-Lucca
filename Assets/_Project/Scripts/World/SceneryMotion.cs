using UnityEngine;

namespace SlimeHunter.World
{
    /// <summary>
    /// Animação leve do cenário (o cenário também tem que ser animado): flutuar, girar, pulsar (squash de cogumelo),
    /// balançar (raízes penduradas, vitórias-régias) e brilho pulsante (cristais, runas, seiva, frutos).
    /// Cada objeto começa numa fase diferente (pela posição) para nada se mexer em sincronia.
    /// </summary>
    public class SceneryMotion : MonoBehaviour
    {
        [Header("Flutuar")]
        [SerializeField] float bobHeight;
        [SerializeField] float bobSpeed = 1.2f;
        [Header("Girar (graus/s no eixo Y do mundo)")]
        [SerializeField] float spin;
        [Header("Pulsar (squash & stretch)")]
        [SerializeField] float pulse;
        [SerializeField] float pulseSpeed = 2f;
        [Header("Balançar (graus)")]
        [SerializeField] float sway;
        [SerializeField] float swaySpeed = 0.9f;
        [Header("Brilho pulsante")]
        [SerializeField] Color glowColor = Color.black;
        [SerializeField] float glowSpeed = 1.5f;

        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        Vector3 basePos, baseScale;
        Quaternion baseRot;
        float phase;
        Renderer rend;
        MaterialPropertyBlock mpb;

        public void Configure(float bobH, float spinDeg, float pulseAmt, float swayDeg, Color glow)
        {
            bobHeight = bobH; spin = spinDeg; pulse = pulseAmt; sway = swayDeg; glowColor = glow;
        }

        void Awake()
        {
            basePos = transform.localPosition;
            baseRot = transform.localRotation;
            baseScale = transform.localScale;
            Vector3 w = transform.position;
            phase = Mathf.Repeat(w.x * 0.37f + w.z * 0.71f + w.y * 0.13f, 6.2831853f);
            rend = GetComponent<Renderer>();
        }

        void Update()
        {
            float t = Time.time;
            if (bobHeight > 0f)
                transform.localPosition = basePos + Vector3.up * (Mathf.Sin(t * bobSpeed + phase) * bobHeight);
            if (spin != 0f)
                transform.Rotate(0f, spin * Time.deltaTime, 0f, Space.World);
            else if (sway > 0f)
                transform.localRotation = baseRot * Quaternion.Euler(Mathf.Sin(t * swaySpeed + phase) * sway, 0f, Mathf.Cos(t * swaySpeed * 0.8f + phase) * sway * 0.7f);
            if (pulse > 0f)
            {
                float p = Mathf.Sin(t * pulseSpeed + phase) * pulse;
                transform.localScale = new Vector3(baseScale.x * (1f + p * 0.6f), baseScale.y * (1f - p), baseScale.z * (1f + p * 0.6f));
            }
            if (rend != null && glowColor.maxColorComponent > 0f)
            {
                if (mpb == null) mpb = new MaterialPropertyBlock();
                rend.GetPropertyBlock(mpb);
                float g = 0.35f + 0.65f * (0.5f + 0.5f * Mathf.Sin(t * glowSpeed + phase));
                mpb.SetColor(EmissionId, glowColor * g);
                rend.SetPropertyBlock(mpb);
            }
        }
    }
}

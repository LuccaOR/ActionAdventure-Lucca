using System.Collections.Generic;
using SlimeHunter.Player;
using UnityEngine;

namespace SlimeHunter.Combat
{
    /// <summary>
    /// Gosma que os ataques do Rei Slime deixam no chão (Notion): deixa o protagonista lento e causa dano
    /// enquanto ele estiver em cima. Gruda no chão ao nascer, junta com poças vizinhas e some depois de um tempo.
    /// Funciona como impactEffectPrefab do projétil do Rei e também é criada direto pelo Rei (explosão, esmagar).
    /// </summary>
    public class KingGooPuddle : MonoBehaviour
    {
        [SerializeField] float radius = 1.3f;
        [Tooltip("Multiplicador de velocidade enquanto pisa na gosma.")]
        [SerializeField, Range(0.1f, 1f)] float slowFactor = 0.45f;
        [SerializeField] float damage = 4f;
        [SerializeField] float damageInterval = 1f;
        [SerializeField] float lifetime = 12f;
        [Tooltip("Chance de virar poça quando é o impacto de um projétil (evita cobrir a arena inteira).")]
        [SerializeField, Range(0f, 1f)] float spawnChance = 1f;
        [SerializeField] float shrinkTime = 1f;
        [SerializeField] int maxPuddles = 24;

        static readonly List<KingGooPuddle> Active = new List<KingGooPuddle>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Active.Clear(); // Play sem recarregar o domínio

        float born, nextDamage;
        Vector3 fullScale;
        PlayerSize playerSize;
        PlayerMotor playerMotor;

        public static int Count => Active.Count;

        /// <summary>Faz todas as poças sumirem (encolhendo em 'shrinkTime'). Chamado quando o Rei morre.</summary>
        public static void ClearAll()
        {
            foreach (var p in Active)
                if (p != null) p.born = Mathf.Min(p.born, Time.time - p.lifetime);
        }

        /// <summary>Cria uma poça no chão abaixo de 'point' (usado pelos ataques de área do Rei).</summary>
        public static KingGooPuddle SpawnAt(KingGooPuddle prefab, Vector3 point, float scale = 1f)
        {
            if (prefab == null) return null;
            var p = Instantiate(prefab, point, Quaternion.identity);
            p.spawnChance = 1f;
            p.transform.localScale = p.transform.localScale * scale;
            return p;
        }

        void Awake()
        {
            born = Time.time;
            fullScale = transform.localScale;
        }

        void Start()
        {
            fullScale = transform.localScale;
            if (Random.value > spawnChance || !SnapToGround()) { Destroy(gameObject); return; }

            // Junta com uma poça vizinha (renova a outra em vez de empilhar).
            float myR = radius * fullScale.x;
            foreach (var other in Active)
            {
                if (other == null) continue;
                Vector3 d = other.transform.position - transform.position; d.y = 0f;
                if (d.magnitude < Mathf.Max(myR, other.radius * other.fullScale.x) * 0.8f)
                {
                    other.born = Time.time;
                    Destroy(gameObject);
                    return;
                }
            }
            Active.Add(this);
            while (Active.Count > maxPuddles) { var old = Active[0]; Active.RemoveAt(0); if (old != null) Destroy(old.gameObject); }

            var pc = FindAnyObjectByType<PlayerController>();
            if (pc != null) { playerSize = pc.GetComponent<PlayerSize>(); playerMotor = pc.GetComponent<PlayerMotor>(); }
            nextDamage = Time.time + 0.35f; // um instante para reagir ao cair em cima
        }

        void OnDestroy() => Active.Remove(this);

        bool SnapToGround()
        {
            int mask = ~LayerMask.GetMask("Player", "Enemy");
            if (!Physics.Raycast(transform.position + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 8f, mask, QueryTriggerInteraction.Ignore))
                return false;
            // 10 cm acima do chão: fica por cima de decorações sem colisão (o círculo de pedra da arena tem 8 cm).
            transform.SetPositionAndRotation(hit.point + Vector3.up * 0.1f, Quaternion.FromToRotation(Vector3.up, hit.normal) * Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            return true;
        }

        void Update()
        {
            float age = Time.time - born;
            float k = age > lifetime ? 1f - (age - lifetime) / shrinkTime : 1f;
            if (k <= 0f) { Destroy(gameObject); return; }
            transform.localScale = new Vector3(fullScale.x * k, fullScale.y, fullScale.z * k);

            if (playerSize == null || playerMotor == null) return;
            Vector3 d = playerMotor.transform.position - transform.position;
            float h = d.y; d.y = 0f;
            float r = radius * fullScale.x * k;
            if (d.magnitude > r || h < -0.6f || h > 0.8f) return;

            // Em cima da gosma: lento sempre (até no dash não é preciso: ele já passa rápido) e dano em intervalos.
            playerMotor.ApplySlow(slowFactor, 0.25f);
            if (Time.time >= nextDamage)
            {
                nextDamage = Time.time + damageInterval;
                playerSize.TakeDamage(damage, playerMotor.transform.position, Vector3.up);
            }
        }
    }
}

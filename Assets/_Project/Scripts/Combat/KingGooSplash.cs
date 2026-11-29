using System.Collections.Generic;
using UnityEngine;

namespace SlimeHunter.Combat
{
    /// <summary>
    /// Efeito da explosão do Rei Slime: uma onda verde sai da base dele e se espalha pelo chão, e gotas grandes de
    /// gosma voam em arco para fora. Onde cada gota grande cai nasce uma poça (KingGooPuddle); as pequenas são só respingo.
    /// Criado em tempo de execução (sem prefab): usa o material da poça.
    /// </summary>
    public class KingGooSplash : MonoBehaviour
    {
        const float WaveOut = 0.3f, WaveBack = 0.55f, DropFlight = 0.55f;

        static readonly List<KingGooSplash> Active = new List<KingGooSplash>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Active.Clear(); // Play sem recarregar o domínio

        struct Drop
        {
            public Transform t;
            public Vector3 from, to;
            public float height, delay;
            public bool makesPuddle;
            public bool done;
        }

        Transform wave;
        float radius, start;
        readonly List<Drop> drops = new List<Drop>();
        KingGooPuddle puddlePrefab;

        /// <summary>
        /// Solta o efeito com centro no chão em 'groundCenter'. 'puddleSpots' são onde as poças vão nascer
        /// (uma gota grande para cada uma); 'splatter' é o número de respingos pequenos.
        /// </summary>
        public static KingGooSplash Burst(Vector3 groundCenter, float radius, Vector3[] puddleSpots, KingGooPuddle prefab, int splatter = 10)
        {
            var go = new GameObject("KingGooSplash");
            go.transform.position = groundCenter;
            var s = go.AddComponent<KingGooSplash>();
            s.radius = radius;
            s.start = Time.time;
            s.puddlePrefab = prefab;
            Material mat = MaterialOf(prefab);

            // Onda: disco achatado que cresce do centro até o raio da explosão.
            s.wave = MakeShape(PrimitiveType.Cylinder, go.transform, mat).transform;
            s.wave.position = groundCenter + Vector3.up * 0.12f;
            s.wave.localScale = new Vector3(0.1f, 0.04f, 0.1f);

            foreach (var spot in puddleSpots)
                s.AddDrop(groundCenter, spot, 0.55f, true, mat);
            for (int i = 0; i < splatter; i++)
            {
                float a = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                Vector3 spot = groundCenter + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Random.Range(radius * 0.3f, radius * 1.05f);
                s.AddDrop(groundCenter, spot, Random.Range(0.18f, 0.3f), false, mat);
            }
            Active.Add(s);
            return s;
        }

        /// <summary>Some com todos os efeitos em andamento (o Rei morreu): nenhuma gota vira poça depois.</summary>
        public static void ClearAll()
        {
            foreach (var s in Active) if (s != null) Destroy(s.gameObject);
            Active.Clear();
        }

        public static int Count => Active.Count;

        void AddDrop(Vector3 center, Vector3 spot, float size, bool makesPuddle, Material mat)
        {
            var d = MakeShape(PrimitiveType.Sphere, transform, mat).transform;
            Vector3 from = center + Vector3.up * 1.2f + (spot - center).normalized * 1.5f;
            d.position = from;
            d.localScale = Vector3.one * size;
            drops.Add(new Drop
            {
                t = d, from = from, to = spot, makesPuddle = makesPuddle,
                height = Random.Range(2f, 3.5f), delay = Random.Range(0f, 0.08f),
            });
        }

        void Update()
        {
            float age = Time.time - start;

            // Onda: abre rápido (ease-out) e depois afunda no chão.
            if (wave != null)
            {
                float d;
                if (age < WaveOut) { float t = age / WaveOut; d = radius * 2f * (1f - (1f - t) * (1f - t)); wave.localScale = new Vector3(d, 0.06f, d); }
                else if (age < WaveOut + WaveBack)
                {
                    float t = (age - WaveOut) / WaveBack;
                    d = radius * 2f * (1f + 0.08f * t);
                    wave.localScale = new Vector3(d, Mathf.Lerp(0.06f, 0.005f, t), d);
                    wave.position += Vector3.down * (0.12f * Time.deltaTime / WaveBack);
                }
                else { Destroy(wave.gameObject); wave = null; }
            }

            // Gotas em arco; no pouso, as grandes viram poça.
            bool pending = false;
            for (int i = 0; i < drops.Count; i++)
            {
                var dr = drops[i];
                if (dr.done) continue;
                float t = Mathf.Clamp01((age - dr.delay) / DropFlight);
                Vector3 p = Vector3.Lerp(dr.from, dr.to, t);
                p.y += dr.height * 4f * t * (1f - t);
                dr.t.position = p;
                // Estica na direção do voo (gota de gosma).
                float stretch = 1f + 0.6f * Mathf.Sin(t * Mathf.PI);
                float s0 = dr.makesPuddle ? 0.55f : dr.t.localScale.x;
                if (dr.makesPuddle) dr.t.localScale = new Vector3(s0, s0 * stretch, s0);
                if (t >= 1f)
                {
                    dr.done = true;
                    if (dr.makesPuddle) KingGooPuddle.SpawnAt(puddlePrefab, dr.to + Vector3.up);
                    Destroy(dr.t.gameObject);
                }
                else pending = true;
                drops[i] = dr;
            }

            if (!pending && wave == null) Destroy(gameObject);
        }

        void OnDestroy() => Active.Remove(this);

        static GameObject MakeShape(PrimitiveType type, Transform parent, Material mat)
        {
            var g = GameObject.CreatePrimitive(type);
            Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(parent, true);
            var r = g.GetComponent<MeshRenderer>();
            if (mat != null) r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g;
        }

        static Material MaterialOf(KingGooPuddle prefab)
        {
            if (prefab == null) return null;
            var r = prefab.GetComponentInChildren<MeshRenderer>();
            return r != null ? r.sharedMaterial : null;
        }
    }
}

using System.Collections.Generic;
using SlimeHunter.Puzzles;
using UnityEngine;

namespace SlimeHunter.World
{
    /// <summary>
    /// Clima de cada área (iluminação coerente com o cenário): cor/densidade da neblina, luz ambiente (céu/horizonte/chão)
    /// e cor/intensidade do sol. Quando o jogador entra numa zona, o mundo faz a transição suave para ela.
    /// Zonas menores ganham das maiores (ex.: a câmara dentro das Ruínas). A zona "padrão" vale fora de todas.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class AtmosphereZone : MonoBehaviour
    {
        [SerializeField] bool isDefault;
        [SerializeField] Color fogColor = new Color(0.7f, 0.85f, 0.85f);
        [SerializeField] float fogDensity = 0.01f;
        [SerializeField] Color skyAmbient = new Color(0.6f, 0.75f, 0.9f);
        [SerializeField] Color equatorAmbient = new Color(0.5f, 0.6f, 0.55f);
        [SerializeField] Color groundAmbient = new Color(0.3f, 0.3f, 0.25f);
        [SerializeField] Color sunColor = new Color(1f, 0.95f, 0.85f);
        [SerializeField] float sunIntensity = 1.2f;
        [Header("Som")]
        [SerializeField] Audio.MusicTrack music = Audio.MusicTrack.Hub;
        [SerializeField] Audio.Ambience ambience = Audio.Ambience.Wind;

        static readonly List<AtmosphereZone> zones = new List<AtmosphereZone>();
        static AtmosphereZone current;
        static Light sun;
        static float lastUpdateFrame = -1;

        Collider zone;
        float volume;

        public static AtmosphereZone Current => current;
        public float FogDensity => fogDensity;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { zones.Clear(); current = null; sun = null; lastUpdateFrame = -1; }

        void Reset() => GetComponent<Collider>().isTrigger = true;

        void Awake()
        {
            zone = GetComponent<Collider>();
            var b = zone.bounds;
            volume = b.size.x * b.size.y * b.size.z;
        }

        void OnEnable() => zones.Add(this);
        void OnDisable() => zones.Remove(this);

        void Start()
        {
            // Começa já no clima certo (sem transição no primeiro quadro).
            if (current == null) { Tick(true); }
        }

        void Update() => Tick(false);

        /// <summary>Um dos componentes atualiza tudo uma vez por quadro.</summary>
        static void Tick(bool snap)
        {
            if (!snap && lastUpdateFrame == Time.frameCount) return;
            lastUpdateFrame = Time.frameCount;

            AtmosphereZone best = null, fallback = null;
            foreach (var z in zones)
            {
                if (z.isDefault) fallback = z;
                if (z.zone == null || PlayerZone.Find(z.zone) == null) continue;
                if (best == null || z.volume < best.volume) best = z;
            }
            current = best != null ? best : fallback;
            if (current == null) return;
            Audio.MusicPlayer.Request(current.music, current.ambience);

            if (sun == null) sun = RenderSettings.sun != null ? RenderSettings.sun : FindMainLight();
            float k = snap ? 1f : 1f - Mathf.Exp(-1.6f * Time.deltaTime);
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, current.fogColor, k);
            RenderSettings.fogDensity = Mathf.Lerp(RenderSettings.fogDensity, current.fogDensity, k);
            RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, current.skyAmbient, k);
            RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor, current.equatorAmbient, k);
            RenderSettings.ambientGroundColor = Color.Lerp(RenderSettings.ambientGroundColor, current.groundAmbient, k);
            if (sun != null)
            {
                sun.color = Color.Lerp(sun.color, current.sunColor, k);
                sun.intensity = Mathf.Lerp(sun.intensity, current.sunIntensity, k);
            }
        }

        static Light FindMainLight()
        {
            foreach (var l in FindObjectsByType<Light>())
                if (l.type == LightType.Directional) return l;
            return null;
        }
    }
}

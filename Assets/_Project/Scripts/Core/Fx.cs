using System;
using UnityEngine;

namespace SlimeHunter.Core
{
    /// <summary>
    /// Efeitos de partícula do jogo. Os prefabs ficam na FxLibrary (Resources/FxLibrary, gerada pelo menu
    /// Slime Hunter > Efeitos > Gerar Particulas). Uso: Fx.Play(Fx.Id.GooSplash, ponto, rotação, cor).
    /// </summary>
    public static class Fx
    {
        public enum Id
        {
            GooSplash,      // tiro acertando algo
            SlamRing,       // impacto no chão (onda + poeira)
            DashPuff,       // rastro do dash
            LandPuff,       // pouso forte
            DeathSplash,    // slime virando poça
            AbsorbStream,   // gosma sendo puxada para o protagonista
            KingExplosion,  // explosão do Rei
            SaveSparkle,    // totem gravando
            Count
        }

        static FxLibrary library;
        static bool loaded;

        /// <summary>Quantos efeitos já tocaram (testes).</summary>
        public static int Played { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Played = 0; }

        static FxLibrary Library
        {
            get
            {
                if (!loaded) { library = Resources.Load<FxLibrary>("FxLibrary"); loaded = true; }
                return library;
            }
        }

        public static ParticleSystem Play(Id id, Vector3 position, Quaternion rotation, Color? color = null, float scale = 1f)
        {
            var lib = Library;
            if (lib == null) return null;
            var prefab = lib.Get(id);
            if (prefab == null) return null;
            var ps = UnityEngine.Object.Instantiate(prefab, position, rotation);
            if (!Mathf.Approximately(scale, 1f)) ps.transform.localScale = Vector3.one * scale;
            if (color.HasValue)
                foreach (var p in ps.GetComponentsInChildren<ParticleSystem>())
                {
                    var main = p.main;
                    Color c = color.Value;
                    c.a = main.startColor.color.a;
                    main.startColor = c;
                }
            ps.Play(true);
            Played++;
            return ps;
        }

        /// <summary>Cor "de gosma" de um renderer (o _BaseColor do material ou do MaterialPropertyBlock).</summary>
        public static Color ColorOf(Renderer r, Color fallback)
        {
            if (r == null) return fallback;
            var m = r.sharedMaterial;
            if (m != null && m.HasProperty("_BaseColor")) return m.GetColor("_BaseColor");
            return fallback;
        }
    }

}

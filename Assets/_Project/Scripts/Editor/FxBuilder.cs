using System;
using System.IO;
using SlimeHunter.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SlimeHunter.EditorTools
{
    /// <summary>
    /// Gera as partículas do jogo (prefabs em Prefabs/FX + Resources/FxLibrary) e as peças de partícula de ambiente
    /// usadas pela atmosfera (vagalumes, pólen, poeira, névoa, folhas, portais...).
    /// Menu: Slime Hunter > Efeitos > Gerar Particulas
    /// </summary>
    public static class FxBuilder
    {
        const string FxDir = "Assets/_Project/Prefabs/FX";
        const string TexPath = "Assets/_Project/Textures/T_FX_Gota.png";
        const string LibPath = "Assets/_Project/Resources/FxLibrary.asset";

        static Material alphaMat, addMat;

        [MenuItem("Slime Hunter/Efeitos/Gerar Particulas")]
        public static FxLibrary Build()
        {
            Ensure("Assets/_Project/Prefabs/FX");
            Ensure("Assets/_Project/Textures");
            Ensure("Assets/_Project/Resources");
            Materials();

            var lib = AssetDatabase.LoadAssetAtPath<FxLibrary>(LibPath);
            if (lib == null) { lib = ScriptableObject.CreateInstance<FxLibrary>(); AssetDatabase.CreateAsset(lib, LibPath); }
            lib.prefabs = new ParticleSystem[(int)Fx.Id.Count];

            lib.prefabs[(int)Fx.Id.GooSplash] = Save("FX_GooSplash", GooSplash);
            lib.prefabs[(int)Fx.Id.SlamRing] = Save("FX_SlamRing", SlamRing);
            lib.prefabs[(int)Fx.Id.DashPuff] = Save("FX_DashPuff", DashPuff);
            lib.prefabs[(int)Fx.Id.LandPuff] = Save("FX_LandPuff", LandPuff);
            lib.prefabs[(int)Fx.Id.DeathSplash] = Save("FX_DeathSplash", DeathSplash);
            lib.prefabs[(int)Fx.Id.AbsorbStream] = Save("FX_AbsorbStream", AbsorbStream);
            lib.prefabs[(int)Fx.Id.KingExplosion] = Save("FX_KingExplosion", KingExplosion);
            lib.prefabs[(int)Fx.Id.SaveSparkle] = Save("FX_SaveSparkle", SaveSparkle);
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            return lib;
        }

        // ---------- Efeitos de jogo (uma vez, se destroem sozinhos) ----------

        static void GooSplash(ParticleSystem ps)
        {
            OneShot(ps, 0.6f);
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4.5f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
            m.gravityModifier = 1.4f;
            Burst(ps, 14);
            var s = ps.shape; s.shapeType = ParticleSystemShapeType.Hemisphere; s.radius = 0.1f;
            Shrink(ps);
            Renderer(ps, alphaMat);
        }

        static void SlamRing(ParticleSystem ps)
        {
            OneShot(ps, 0.9f);
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(5f, 8f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
            m.startColor = new Color(0.85f, 0.8f, 0.7f, 0.8f);
            m.gravityModifier = -0.1f;
            Burst(ps, 40);
            var s = ps.shape; s.shapeType = ParticleSystemShapeType.Circle; s.radius = 0.4f; s.radiusThickness = 0f;
            s.rotation = new Vector3(-90f, 0f, 0f);
            var lim = ps.limitVelocityOverLifetime; lim.enabled = true; lim.limit = 1.5f; lim.dampen = 0.25f;
            Fade(ps);
            Renderer(ps, alphaMat);
            // Gotas que voam para cima junto com a onda.
            var drops = Child(ps, "Gotas");
            OneShot(drops, 0.8f);
            var dm = drops.main;
            dm.startLifetime = 0.6f; dm.startSpeed = new ParticleSystem.MinMaxCurve(3f, 6f);
            dm.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f); dm.gravityModifier = 1.5f;
            dm.startColor = new Color(0.5f, 1f, 0.55f, 1f);
            Burst(drops, 16);
            var ds = drops.shape; ds.shapeType = ParticleSystemShapeType.Cone; ds.angle = 35f; ds.radius = 0.3f; ds.rotation = new Vector3(-90f, 0, 0);
            Shrink(drops);
            Renderer(drops, alphaMat);
        }

        static void DashPuff(ParticleSystem ps)
        {
            OneShot(ps, 0.6f);
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 2f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
            m.startColor = new Color(0.8f, 0.65f, 1f, 0.7f);
            Burst(ps, 18);
            var s = ps.shape; s.shapeType = ParticleSystemShapeType.Cone; s.angle = 25f; s.radius = 0.2f; s.rotation = new Vector3(0f, 180f, 0f);
            Fade(ps);
            Renderer(ps, addMat);
        }

        static void LandPuff(ParticleSystem ps)
        {
            OneShot(ps, 0.6f);
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.5f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(1f, 2.5f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.3f);
            m.startColor = new Color(0.85f, 0.82f, 0.75f, 0.6f);
            Burst(ps, 12);
            var s = ps.shape; s.shapeType = ParticleSystemShapeType.Circle; s.radius = 0.3f; s.rotation = new Vector3(-90f, 0, 0);
            Fade(ps);
            Renderer(ps, alphaMat);
        }

        static void DeathSplash(ParticleSystem ps)
        {
            OneShot(ps, 1f);
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(2f, 5f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.25f);
            m.gravityModifier = 1.6f;
            Burst(ps, 30);
            var s = ps.shape; s.shapeType = ParticleSystemShapeType.Hemisphere; s.radius = 0.4f; s.rotation = new Vector3(-90f, 0, 0);
            Shrink(ps);
            Renderer(ps, alphaMat);
        }

        static void AbsorbStream(ParticleSystem ps)
        {
            var m = ps.main;
            m.duration = 1.5f; m.loop = true; m.playOnAwake = true;
            m.startLifetime = 0.45f;
            m.startSpeed = new ParticleSystem.MinMaxCurve(3f, 5f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.stopAction = ParticleSystemStopAction.Destroy;
            var e = ps.emission; e.rateOverTime = 45f;
            var s = ps.shape; s.shapeType = ParticleSystemShapeType.Cone; s.angle = 12f; s.radius = 0.5f;
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.6f; noise.frequency = 2f;
            Shrink(ps);
            Renderer(ps, addMat);
        }

        static void KingExplosion(ParticleSystem ps)
        {
            OneShot(ps, 1.4f);
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(6f, 12f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.6f);
            m.gravityModifier = 1.2f;
            Burst(ps, 70);
            var s = ps.shape; s.shapeType = ParticleSystemShapeType.Hemisphere; s.radius = 1f; s.rotation = new Vector3(-90f, 0, 0);
            Shrink(ps);
            Renderer(ps, alphaMat);
            var flash = Child(ps, "Clarao");
            OneShot(flash, 0.5f);
            var fm = flash.main;
            fm.startLifetime = 0.35f; fm.startSpeed = 0f; fm.startSize = 9f;
            fm.startColor = new Color(0.7f, 1f, 0.4f, 0.6f);
            Burst(flash, 1);
            var fs = flash.shape; fs.enabled = false;
            Fade(flash);
            var sz = flash.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, 0.3f, 1, 1.2f));
            Renderer(flash, addMat);
        }

        static void SaveSparkle(ParticleSystem ps)
        {
            OneShot(ps, 1.4f);
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.2f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.14f);
            m.gravityModifier = -0.3f;
            Burst(ps, 35);
            var s = ps.shape; s.shapeType = ParticleSystemShapeType.Sphere; s.radius = 0.4f;
            Fade(ps);
            Renderer(ps, addMat);
        }

        // ---------- Partículas de ambiente (ficam na cena, em loop) ----------

        public enum Ambient { Fireflies, Pollen, CaveDust, LakeMist, Leaves, Spores, PortalSwirl, TotemGlow }

        public static ParticleSystem MakeAmbient(Transform parent, string name, Ambient kind, Vector3 position, Vector3 boxSize, Color color)
        {
            Materials();
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main;
            m.loop = true; m.playOnAwake = true; m.duration = 5f; m.prewarm = true;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.startColor = color;
            var s = ps.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = boxSize;
            var e = ps.emission;
            float volume = Mathf.Max(1f, boxSize.x * boxSize.z);
            var noise = ps.noise;
            Material mat = addMat;

            switch (kind)
            {
                case Ambient.Fireflies:
                    m.startLifetime = new ParticleSystem.MinMaxCurve(4f, 7f); m.startSpeed = 0.15f;
                    m.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.12f); m.maxParticles = 300;
                    e.rateOverTime = volume * 0.025f;
                    noise.enabled = true; noise.strength = 0.6f; noise.frequency = 0.4f; noise.scrollSpeed = 0.3f;
                    Twinkle(ps);
                    break;
                case Ambient.Pollen:
                    m.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f); m.startSpeed = 0.1f;
                    m.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f); m.maxParticles = 400; m.gravityModifier = -0.005f;
                    e.rateOverTime = volume * 0.03f;
                    noise.enabled = true; noise.strength = 0.4f; noise.frequency = 0.25f;
                    Fade(ps); mat = alphaMat;
                    break;
                case Ambient.CaveDust:
                    m.startLifetime = new ParticleSystem.MinMaxCurve(6f, 9f); m.startSpeed = 0.05f;
                    m.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.05f); m.maxParticles = 300;
                    e.rateOverTime = volume * 0.02f;
                    noise.enabled = true; noise.strength = 0.15f; noise.frequency = 0.3f;
                    Fade(ps);
                    break;
                case Ambient.LakeMist:
                    m.startLifetime = new ParticleSystem.MinMaxCurve(8f, 12f); m.startSpeed = 0.2f;
                    m.startSize = new ParticleSystem.MinMaxCurve(4f, 8f); m.maxParticles = 120;
                    m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                    e.rateOverTime = volume * 0.004f;
                    var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
                    Fade(ps); mat = alphaMat;
                    break;
                case Ambient.Leaves:
                    m.startLifetime = new ParticleSystem.MinMaxCurve(6f, 9f); m.startSpeed = 0f;
                    m.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.22f); m.maxParticles = 150; m.gravityModifier = 0.03f;
                    m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                    e.rateOverTime = volume * 0.008f;
                    var lr = ps.rotationOverLifetime; lr.enabled = true; lr.z = new ParticleSystem.MinMaxCurve(-2f, 2f);
                    noise.enabled = true; noise.strength = 0.8f; noise.frequency = 0.3f;
                    Fade(ps); mat = alphaMat;
                    break;
                case Ambient.Spores:
                    m.startLifetime = new ParticleSystem.MinMaxCurve(5f, 9f); m.startSpeed = 0.1f;
                    m.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f); m.maxParticles = 300; m.gravityModifier = -0.01f;
                    e.rateOverTime = volume * 0.02f;
                    noise.enabled = true; noise.strength = 0.3f; noise.frequency = 0.3f;
                    Twinkle(ps);
                    break;
                case Ambient.PortalSwirl:
                    s.shapeType = ParticleSystemShapeType.Circle; s.radius = 1.3f; s.radiusThickness = 0.1f; s.scale = Vector3.one;
                    m.simulationSpace = ParticleSystemSimulationSpace.Local;
                    m.startLifetime = 1.2f; m.startSpeed = 0f; m.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f); m.maxParticles = 200;
                    e.rateOverTime = 50f;
                    var orb = ps.velocityOverLifetime; orb.enabled = true; orb.space = ParticleSystemSimulationSpace.Local;
                    orb.orbitalZ = 2.5f; orb.radial = -0.6f;
                    orb.x = 0f; orb.y = 0f; orb.z = 0f;
                    Fade(ps);
                    break;
                case Ambient.TotemGlow:
                    s.shapeType = ParticleSystemShapeType.Sphere; s.radius = 0.5f; s.scale = Vector3.one;
                    m.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 2.5f); m.startSpeed = 0.1f;
                    m.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f); m.gravityModifier = -0.05f; m.maxParticles = 60;
                    e.rateOverTime = 10f;
                    Fade(ps);
                    break;
            }
            Renderer(ps, mat);
            return ps;
        }

        // ---------- Utilidades ----------

        static ParticleSystem Save(string name, Action<ParticleSystem> config)
        {
            var go = new GameObject(name);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            config(ps);
            string path = $"{FxDir}/{name}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            return prefab.GetComponent<ParticleSystem>();
        }

        static ParticleSystem Child(ParticleSystem parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return ps;
        }

        static void OneShot(ParticleSystem ps, float duration)
        {
            var m = ps.main;
            m.duration = duration; m.loop = false; m.playOnAwake = true;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.scalingMode = ParticleSystemScalingMode.Hierarchy;
            m.stopAction = ParticleSystemStopAction.Destroy;
            var e = ps.emission; e.rateOverTime = 0f;
        }

        static void Burst(ParticleSystem ps, int count)
        {
            var e = ps.emission;
            e.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
        }

        static void Shrink(ParticleSystem ps)
        {
            var sz = ps.sizeOverLifetime; sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0));
        }

        static void Fade(ParticleSystem ps)
        {
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
        }

        static void Twinkle(ParticleSystem ps)
        {
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0.2f, 0.4f),
                              new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0.3f, 0.8f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
        }

        static void Renderer(ParticleSystem ps, Material m)
        {
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = m;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        static void Materials()
        {
            if (alphaMat != null && addMat != null) return;
            var tex = Texture();
            alphaMat = ParticleMat("M_FX_Gota", tex, false);
            addMat = ParticleMat("M_FX_Brilho", tex, true);
        }

        static Material ParticleMat(string name, Texture2D tex, bool additive)
        {
            string path = $"Assets/_Project/Materials/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", additive ? 2f : 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Gota macia 64x64 (branco com alfa caindo do centro), gerada uma vez.</summary>
        static Texture2D Texture()
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath);
            if (tex != null) return tex;
            const int n = 64;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                    float a = Mathf.Clamp01(1f - d);
                    a = Mathf.SmoothStep(0f, 1f, a);
                    float core = Mathf.Clamp01(1f - d * 1.6f);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Max(a * a, core)));
                }
            t.Apply();
            File.WriteAllBytes(TexPath, t.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(TexPath);
            var imp = (TextureImporter)AssetImporter.GetAtPath(TexPath);
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = true;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath);
        }

        static void Ensure(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            Ensure(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}

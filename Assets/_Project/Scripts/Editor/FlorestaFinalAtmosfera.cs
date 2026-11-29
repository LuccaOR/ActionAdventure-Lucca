using System.Linq;
using SlimeHunter.Save;
using SlimeHunter.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using static SlimeHunter.EditorTools.FxBuilder;

namespace SlimeHunter.EditorTools
{
    /// <summary>
    /// Fase 6 — visual: shaders próprios nos materiais (toon no cenário, gosma nos slimes, água, céu),
    /// sol, neblina e luz ambiente por área (AtmosphereZone), pós-processamento (global + por área),
    /// partículas de ambiente e dos portais/totens, e pós ligado na câmera do jogador. O SSAO já está no PC_Renderer.
    /// Menu: Slime Hunter > Floresta Final > Construir Atmosfera (último do "Construir Tudo").
    /// Occlusion Culling: Slime Hunter > Floresta Final > Bake Occlusion Culling.
    /// </summary>
    public static class FlorestaFinalAtmosfera
    {
        const string ScenePath = "Assets/_Project/Scenes/floresta final.unity";
        const string RootName = "Atmosfera e Efeitos";
        const string MatDir = "Assets/_Project/Materials";
        const string SettingsDir = "Assets/_Project/Settings";

        static readonly string[] SlimeMats =
        {
            "M_MeleeSlime", "M_RangedSlime", "M_ReiSlime", "M_PlayerSlime", "M_SlimeGoo", "M_EnemySlime", "M_EnemyGoo",
            "M_KingGoo", "M_KingGooProjetil", "M_Ator_Protagonista", "M_Ator_Blorp", "M_Ator_Slimezinho", "M_Ator_NovoRei", "M_FF_OvoDeGosma",
        };
        static readonly string[] FoliageMats = { "M_FF_Folhagem", "M_FF_FolhagemEscura", "M_Folhagem", "M_CopaGigante", "M_FF_Junco" };
        static readonly string[] WaterMats = { "M_FF_Agua" };

        [MenuItem("Slime Hunter/Floresta Final/Construir Atmosfera")]
        public static void Build()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) { Debug.LogError("[Slime Hunter] Abra a cena 'floresta final'."); return; }
            foreach (var go in scene.GetRootGameObjects().Where(g => g.name == RootName)) Object.DestroyImmediate(go);
            if (!AssetDatabase.IsValidFolder(SettingsDir)) AssetDatabase.CreateFolder("Assets/_Project", "Settings");

            FxBuilder.Build();
            ConvertMaterials();
            var root = new GameObject(RootName).transform;
            SunSkyFog();
            PostProcessing(root);
            Zones(root);
            AmbientParticles(root);
            PlayerCameraPost();
            Sound();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Slime Hunter] Atmosfera construída.");
        }

        // ---------- Materiais → shaders do jogo ----------

        public static string ConvertMaterials()
        {
            var toon = Shader.Find("SlimeHunter/Toon");
            var goo = Shader.Find("SlimeHunter/SlimeGoo");
            var water = Shader.Find("SlimeHunter/Water");
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            int nToon = 0, nGoo = 0, nWater = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { MatDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                string name = m.name;
                if (name.StartsWith("M_HUD_") || name.StartsWith("M_FX_") || name == "M_FF_Preto") continue;

                if (SlimeMats.Contains(name))
                {
                    Switch(m, goo);
                    m.SetFloat("_OutlineWidth", name.Contains("Goo") && !name.Contains("Slime") ? 0f : 0.004f); // poças/projéteis sem contorno
                    nGoo++;
                }
                else if (WaterMats.Contains(name))
                {
                    var c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : new Color(0.35f, 0.8f, 0.85f);
                    m.shader = water;
                    m.SetColor("_BaseColor", new Color(c.r, c.g, c.b, 0.55f));
                    m.renderQueue = -1;
                    nWater++;
                }
                else if (m.shader == lit && m.GetFloat("_Surface") < 0.5f)
                {
                    Switch(m, toon);
                    m.SetFloat("_WindStrength", FoliageMats.Contains(name) ? (name.Contains("Junco") ? 0.25f : 0.12f) : 0f);
                    nToon++;
                }
                else if (m.shader == toon && FoliageMats.Contains(name))
                {
                    m.SetFloat("_WindStrength", name.Contains("Junco") ? 0.25f : 0.12f); // os M_Deco_* têm vento próprio
                }
                EditorUtility.SetDirty(m);
            }
            AssetDatabase.SaveAssets();
            return $"toon={nToon} gosma={nGoo} agua={nWater}";
        }

        static void Switch(Material m, Shader s)
        {
            // Lit guarda _EmissionColor mesmo com a emissão desligada: só leva o brilho se ela estava ligada.
            bool emissive = m.IsKeywordEnabled("_EMISSION");
            Color baseColor = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white;
            Color emission = emissive && m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor") : Color.black;
            m.shader = s;
            m.SetColor("_BaseColor", baseColor);
            m.SetColor("_EmissionColor", emission);
            m.renderQueue = -1;
        }

        // ---------- Sol, céu e neblina ----------

        static void SunSkyFog()
        {
            var sky = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_FF_Ceu.mat");
            if (sky == null) { sky = new Material(Shader.Find("SlimeHunter/Sky")); AssetDatabase.CreateAsset(sky, MatDir + "/M_FF_Ceu.mat"); }
            RenderSettings.skybox = sky;

            Light sun = Object.FindObjectsByType<Light>(FindObjectsInactive.Include).FirstOrDefault(l => l.type == LightType.Directional);
            if (sun == null) sun = new GameObject("Directional Light").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.gameObject.SetActive(true);
            sun.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            sun.color = new Color(1f, 0.95f, 0.85f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            RenderSettings.sun = sun;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.72f, 0.85f, 0.88f);
            RenderSettings.fogDensity = 0.009f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.75f, 0.92f);
            RenderSettings.ambientEquatorColor = new Color(0.5f, 0.6f, 0.55f);
            RenderSettings.ambientGroundColor = new Color(0.28f, 0.3f, 0.24f);
        }

        // ---------- Pós-processamento ----------

        static void PostProcessing(Transform root)
        {
            var global = Profile("VP_SlimeHunter", p =>
            {
                var bloom = p.Add<Bloom>(true);
                bloom.threshold.Override(0.95f); bloom.intensity.Override(0.7f); bloom.scatter.Override(0.65f);
                bloom.tint.Override(new Color(1f, 0.97f, 0.9f));
                var tone = p.Add<Tonemapping>(true); tone.mode.Override(TonemappingMode.Neutral);
                var ca = p.Add<ColorAdjustments>(true);
                ca.postExposure.Override(0.1f); ca.contrast.Override(12f); ca.saturation.Override(18f);
                var vig = p.Add<Vignette>(true); vig.intensity.Override(0.22f); vig.smoothness.Override(0.45f);
                var lgg = p.Add<LiftGammaGain>(true); lgg.lift.Override(new Vector4(1f, 1f, 1.04f, 0f));
            });
            Volume(root, "Pos-Processamento (global)", global, true, Vector3.zero, Vector3.zero, 0f);

            Volume(root, "Pos - Sala do Rei", Profile("VP_SalaDoRei", p =>
            {
                var ca = p.Add<ColorAdjustments>(true); ca.colorFilter.Override(new Color(0.92f, 0.82f, 1.05f)); ca.saturation.Override(8f);
                var vig = p.Add<Vignette>(true); vig.intensity.Override(0.38f); vig.color.Override(new Color(0.15f, 0f, 0.2f));
                var bloom = p.Add<Bloom>(true); bloom.intensity.Override(1.1f);
            }), false, new Vector3(-34f, -33f, -5f), new Vector3(44f, 18f, 44f), 6f);

            Volume(root, "Pos - Lago", Profile("VP_Lago", p =>
            {
                var wb = p.Add<WhiteBalance>(true); wb.temperature.Override(-12f); wb.tint.Override(-4f);
            }), false, new Vector3(-10f, 0f, -81.5f), new Vector3(58f, 30f, 58f), 8f);

            Volume(root, "Pos - Caverna do Tutorial", Profile("VP_Caverna", p =>
            {
                var wb = p.Add<WhiteBalance>(true); wb.temperature.Override(12f);
                var vig = p.Add<Vignette>(true); vig.intensity.Override(0.32f);
            }), false, new Vector3(200f, 5f, 200f), new Vector3(40f, 16f, 110f), 4f);

            Volume(root, "Pos - Bosque", Profile("VP_Bosque", p =>
            {
                var ca = p.Add<ColorAdjustments>(true); ca.colorFilter.Override(new Color(0.92f, 1.03f, 0.92f));
                var vig = p.Add<Vignette>(true); vig.intensity.Override(0.3f); vig.color.Override(new Color(0f, 0.08f, 0.02f));
            }), false, new Vector3(-20f, 8f, 62f), new Vector3(40f, 24f, 40f), 6f);
        }

        static VolumeProfile Profile(string name, System.Action<VolumeProfile> fill)
        {
            string path = $"{SettingsDir}/{name}.asset";
            AssetDatabase.DeleteAsset(path);
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(p, path);
            fill(p);
            foreach (var c in p.components) { c.name = c.GetType().Name; AssetDatabase.AddObjectToAsset(c, p); }
            EditorUtility.SetDirty(p);
            AssetDatabase.SaveAssets();
            return p;
        }

        static void Volume(Transform root, string name, VolumeProfile profile, bool global, Vector3 center, Vector3 size, float blend)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.position = center;
            var v = go.AddComponent<Volume>();
            v.isGlobal = global;
            v.sharedProfile = profile;
            v.priority = global ? 0 : 1;
            v.blendDistance = blend;
            if (!global)
            {
                var box = go.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = size;
                go.layer = LayerMask.NameToLayer("Ignore Raycast");
            }
        }

        // ---------- Clima por área ----------

        static void Zones(Transform root)
        {
            var g = new GameObject("Clima por Area").transform;
            g.SetParent(root, false);
            Zone(g, "Clima - Hub (padrao)", true, new Vector3(5f, 0f, -5f), new Vector3(40f, 20f, 40f),
                new Color(0.72f, 0.85f, 0.88f), 0.009f, new Color(0.62f, 0.75f, 0.92f), new Color(0.5f, 0.6f, 0.55f), new Color(0.28f, 0.3f, 0.24f), new Color(1f, 0.95f, 0.85f), 1.25f);
            Zone(g, "Clima - Titulo", false, FlorestaFinalTitulo.T + Vector3.up * 5f, new Vector3(34f, 20f, 34f),
                new Color(0.95f, 0.82f, 0.8f), 0.006f, new Color(0.85f, 0.75f, 0.85f), new Color(0.75f, 0.62f, 0.6f), new Color(0.35f, 0.3f, 0.3f), new Color(1f, 0.85f, 0.7f), 1.15f);
            Zone(g, "Clima - Caverna do Tutorial", false, new Vector3(200f, 5f, 200f), new Vector3(40f, 16f, 110f),
                new Color(0.3f, 0.26f, 0.22f), 0.018f, new Color(1.05f, 0.92f, 0.78f), new Color(0.8f, 0.7f, 0.58f), new Color(0.45f, 0.4f, 0.33f), new Color(1f, 0.9f, 0.75f), 0.7f);
            Zone(g, "Clima - Bosque", false, new Vector3(-20f, 8f, 62f), new Vector3(40f, 24f, 40f),
                new Color(0.36f, 0.55f, 0.4f), 0.028f, new Color(0.45f, 0.62f, 0.45f), new Color(0.32f, 0.45f, 0.3f), new Color(0.15f, 0.2f, 0.12f), new Color(0.9f, 1f, 0.8f), 0.95f);
            Zone(g, "Clima - Ruinas", false, new Vector3(17f, 4f, 51f), new Vector3(22f, 16f, 22f),
                new Color(0.85f, 0.76f, 0.58f), 0.016f, new Color(0.82f, 0.72f, 0.58f), new Color(0.6f, 0.5f, 0.4f), new Color(0.3f, 0.25f, 0.2f), new Color(1f, 0.88f, 0.7f), 1.3f);
            Zone(g, "Clima - Camara Subterranea", false, new Vector3(36.5f, -3f, 51f), new Vector3(18f, 8f, 18f),
                new Color(0.2f, 0.16f, 0.12f), 0.035f, new Color(0.45f, 0.38f, 0.3f), new Color(0.3f, 0.25f, 0.2f), new Color(0.12f, 0.1f, 0.08f), new Color(1f, 0.85f, 0.65f), 0.5f);
            Zone(g, "Clima - Lago", false, new Vector3(-10f, 0f, -81.5f), new Vector3(58f, 30f, 58f),
                new Color(0.62f, 0.78f, 0.9f), 0.018f, new Color(0.6f, 0.78f, 0.95f), new Color(0.45f, 0.6f, 0.7f), new Color(0.2f, 0.3f, 0.35f), new Color(0.92f, 0.96f, 1f), 1.15f);
            Zone(g, "Clima - Sala do Rei", false, new Vector3(-34f, -33f, -5f), new Vector3(44f, 18f, 44f),
                new Color(0.18f, 0.08f, 0.22f), 0.028f, new Color(0.45f, 0.3f, 0.55f), new Color(0.32f, 0.2f, 0.38f), new Color(0.1f, 0.05f, 0.12f), new Color(0.8f, 0.6f, 1f), 0.35f);
        }

        /// <summary>Música e som de ambiente de cada zona (pelo nome) + música do final + som do jogador.</summary>
        public static void Sound()
        {
            var map = new System.Collections.Generic.Dictionary<string, (Audio.MusicTrack, Audio.Ambience)>
            {
                { "Clima - Hub (padrao)", (Audio.MusicTrack.Hub, Audio.Ambience.Wind) },
                { "Clima - Titulo", (Audio.MusicTrack.Title, Audio.Ambience.Wind) },
                { "Clima - Caverna do Tutorial", (Audio.MusicTrack.Cave, Audio.Ambience.Cave) },
                { "Clima - Bosque", (Audio.MusicTrack.Forest, Audio.Ambience.Forest) },
                { "Clima - Ruinas", (Audio.MusicTrack.Ruins, Audio.Ambience.Wind) },
                { "Clima - Camara Subterranea", (Audio.MusicTrack.Cave, Audio.Ambience.Cave) },
                { "Clima - Lago", (Audio.MusicTrack.Lake, Audio.Ambience.Water) },
                { "Clima - Sala do Rei", (Audio.MusicTrack.Cave, Audio.Ambience.Cave) },
            };
            foreach (var z in Object.FindObjectsByType<AtmosphereZone>(FindObjectsInactive.Include))
            {
                if (!map.TryGetValue(z.name, out var s)) continue;
                var so = new SerializedObject(z);
                so.FindProperty("music").intValue = (int)s.Item1;
                so.FindProperty("ambience").intValue = (int)s.Item2;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            foreach (var c in Object.FindObjectsByType<Story.Cutscene>(FindObjectsInactive.Include))
            {
                if (!c.name.StartsWith("Final")) continue;
                var so = new SerializedObject(c);
                so.FindProperty("music").intValue = (int)Audio.MusicTrack.Ending;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            string path = PlayerSetup.PrefabDir + "/Player.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (root.GetComponent<Player.PlayerAudio>() == null) root.AddComponent<Player.PlayerAudio>();
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static void Zone(Transform p, string name, bool isDefault, Vector3 center, Vector3 size, Color fog, float density,
                         Color sky, Color equator, Color ground, Color sun, float sunIntensity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(p, false);
            go.transform.position = center;
            go.layer = LayerMask.NameToLayer("Ignore Raycast");
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;
            var z = go.AddComponent<AtmosphereZone>();
            var so = new SerializedObject(z);
            so.FindProperty("isDefault").boolValue = isDefault;
            so.FindProperty("fogColor").colorValue = fog;
            so.FindProperty("fogDensity").floatValue = density;
            so.FindProperty("skyAmbient").colorValue = sky;
            so.FindProperty("equatorAmbient").colorValue = equator;
            so.FindProperty("groundAmbient").colorValue = ground;
            so.FindProperty("sunColor").colorValue = sun;
            so.FindProperty("sunIntensity").floatValue = sunIntensity;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------- Partículas de ambiente ----------

        static void AmbientParticles(Transform root)
        {
            var g = new GameObject("Particulas de Ambiente").transform;
            g.SetParent(root, false);
            MakeAmbient(g, "Polen - Hub", Ambient.Pollen, new Vector3(5f, 3f, -5f), new Vector3(40f, 6f, 40f), new Color(1f, 1f, 0.85f, 0.7f));
            MakeAmbient(g, "Vagalumes - Bosque", Ambient.Fireflies, new Vector3(-20f, 6.5f, 62f), new Vector3(34f, 5f, 34f), new Color(0.8f, 1f, 0.4f));
            MakeAmbient(g, "Folhas - Bosque", Ambient.Leaves, new Vector3(-20f, 15f, 62f), new Vector3(34f, 3f, 34f), new Color(0.5f, 0.72f, 0.3f, 0.9f));
            MakeAmbient(g, "Poeira - Ruinas", Ambient.CaveDust, new Vector3(17f, 4f, 51f), new Vector3(20f, 8f, 20f), new Color(1f, 0.9f, 0.7f, 0.6f));
            MakeAmbient(g, "Poeira - Camara", Ambient.CaveDust, new Vector3(36.5f, -2.5f, 51f), new Vector3(14f, 4f, 14f), new Color(1f, 0.85f, 0.6f, 0.7f));
            MakeAmbient(g, "Nevoa - Lago", Ambient.LakeMist, new Vector3(-10f, -3.8f, -81.5f), new Vector3(50f, 1f, 50f), new Color(0.9f, 0.95f, 1f, 0.22f));
            MakeAmbient(g, "Vagalumes - Lago", Ambient.Fireflies, new Vector3(-10f, -1f, -81.5f), new Vector3(46f, 4f, 46f), new Color(0.5f, 0.9f, 1f));
            MakeAmbient(g, "Poeira - Caverna", Ambient.CaveDust, new Vector3(200f, 4f, 200f), new Vector3(32f, 8f, 100f), new Color(1f, 0.9f, 0.75f, 0.6f));
            MakeAmbient(g, "Vagalumes - Despertar", Ambient.Fireflies, new Vector3(200f, 2f, 244f), new Vector3(12f, 3f, 8f), new Color(1f, 0.95f, 0.6f));
            MakeAmbient(g, "Esporos - Sala do Rei", Ambient.Spores, new Vector3(-34f, -34f, -5f), new Vector3(38f, 12f, 38f), new Color(0.75f, 0.45f, 1f));
            MakeAmbient(g, "Polen - Titulo", Ambient.Pollen, FlorestaFinalTitulo.T + Vector3.up * 3f, new Vector3(26f, 6f, 26f), new Color(1f, 0.9f, 0.95f, 0.7f));
            MakeAmbient(g, "Vagalumes - Titulo", Ambient.Fireflies, FlorestaFinalTitulo.T + Vector3.up * 2f, new Vector3(24f, 4f, 24f), new Color(0.7f, 1f, 0.6f));

            // Portais giram partículas na cor do portal; totens soltam faíscas.
            foreach (var portal in Object.FindObjectsByType<Portal>(FindObjectsInactive.Include))
            {
                var col = new SerializedObject(portal).FindProperty("activeColor").colorValue;
                var ps = MakeAmbient(g, "Redemoinho - " + portal.name, Ambient.PortalSwirl, portal.transform.position + Vector3.up * 1.6f, Vector3.one, col);
                ps.transform.SetParent(portal.transform, true);
                ps.transform.localRotation = Quaternion.identity;
            }
            foreach (var totem in Object.FindObjectsByType<SaveTotem>(FindObjectsInactive.Include))
            {
                var ps = MakeAmbient(g, "Faiscas - " + totem.name, Ambient.TotemGlow, totem.transform.position + Vector3.up * 1.9f, Vector3.one, new Color(0.5f, 0.9f, 1f));
                ps.transform.SetParent(totem.transform, true);
            }
        }

        // ---------- Câmera do jogador ----------

        static void PlayerCameraPost()
        {
            string path = PlayerSetup.PrefabDir + "/Player.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var cam = root.GetComponentInChildren<Camera>(true);
                var data = cam.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = true;
                data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                data.antialiasingQuality = AntialiasingQuality.Medium;
                cam.farClipPlane = 600f;
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        // ---------- Occlusion Culling ----------

        [MenuItem("Slime Hunter/Floresta Final/Bake Occlusion Culling")]
        public static string BakeOcclusion()
        {
            // Paredes/pisos do ProBuilder já são estáticos; garante os flags de oclusão e calcula.
            int marked = 0;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
            {
                var go = r.gameObject;
                if (!go.isStatic) continue;
                var flags = GameObjectUtility.GetStaticEditorFlags(go);
                var want = flags | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic;
                if (want != flags) { GameObjectUtility.SetStaticEditorFlags(go, want); marked++; }
            }
            StaticOcclusionCulling.smallestOccluder = 3f;
            StaticOcclusionCulling.smallestHole = 0.3f;
            StaticOcclusionCulling.backfaceThreshold = 100f;
            bool ok = StaticOcclusionCulling.Compute();
            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return $"occlusion ok={ok} marcados={marked} dados={StaticOcclusionCulling.umbraDataSize}B";
        }
    }
}

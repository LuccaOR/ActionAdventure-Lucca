using SlimeHunter.Player;
using UnityEditor;
using UnityEngine;

namespace SlimeHunter.EditorTools
{
    /// <summary>
    /// Materiais da interface diegética/espacial (PlayerHUD) e ligação no Player.prefab.
    /// Menu: Slime Hunter > HUD > Aplicar HUD no Player
    /// </summary>
    public static class HudSetup
    {
        const string MatDir = "Assets/_Project/Materials";

        [MenuItem("Slime Hunter/HUD/Aplicar HUD no Player")]
        public static void ApplyToPlayerPrefab()
        {
            string path = PlayerSetup.PrefabDir + "/Player.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Setup(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            Debug.Log("[HudSetup] PlayerHUD do Player.prefab com materiais diegéticos.");
        }

        public static void Setup(GameObject root)
        {
            var hud = root.GetComponent<PlayerHUD>();
            if (hud == null) hud = root.AddComponent<PlayerHUD>();
            PlayerSetup.SetRef(hud, "gooMaterial", Goo());
            PlayerSetup.SetRef(hud, "glowMaterial", Glow());
            PlayerSetup.SetRef(hud, "shadeMaterial", Shade());
            Balloon();
            // Layout do corpo (canto inferior da visão, FOV 80): grava no prefab os valores atuais.
            var so = new SerializedObject(hud);
            so.FindProperty("bodyAnchor").vector3Value = new Vector3(-0.6f, -0.39f, 0.62f);
            so.FindProperty("keysAnchor").vector3Value = new Vector3(0.56f, -0.39f, 0.62f);
            so.FindProperty("coreSpacing").floatValue = 0.075f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static Material Goo()
        {
            var m = Load("M_HUD_Gosma", "Universal Render Pipeline/Lit");
            Transparent(m);
            m.SetColor("_BaseColor", new Color(0.4f, 0.95f, 0.55f, 0.35f));
            m.SetFloat("_Smoothness", 0.9f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", new Color(0.05f, 0.18f, 0.08f));
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material Glow()
        {
            var m = Load("M_HUD_Brilho", "Universal Render Pipeline/Lit");
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", 0.8f);
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            m.SetColor("_EmissionColor", Color.white * 0.5f);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material Shade()
        {
            var m = Load("M_HUD_Sombra", "Universal Render Pipeline/Unlit");
            Transparent(m);
            m.SetColor("_BaseColor", new Color(0f, 0f, 0f, 0.6f));
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Fundo branco dos balões de fala (Resources/M_Balao, carregado em runtime pelo SpeechBubble).</summary>
        public static Material Balloon()
        {
            const string path = "Assets/_Project/Resources/M_Balao.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                if (!AssetDatabase.IsValidFolder("Assets/_Project/Resources")) AssetDatabase.CreateFolder("Assets/_Project", "Resources");
                m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(m, path);
            }
            Transparent(m);
            m.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.92f));
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material Load(string name, string shader)
        {
            string path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find(shader));
                AssetDatabase.CreateAsset(m, path);
            }
            return m;
        }

        /// <summary>URP: superfície transparente com alpha blend.</summary>
        static void Transparent(Material m)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }
    }
}

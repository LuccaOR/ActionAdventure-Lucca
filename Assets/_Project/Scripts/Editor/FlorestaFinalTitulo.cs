using System.Linq;
using SlimeHunter.Save;
using SlimeHunter.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.SceneManagement;
using static SlimeHunter.EditorTools.FlorestaFinalHub;
using static SlimeHunter.EditorTools.PlayerSetup;
using static SlimeHunter.EditorTools.TutorialBuilder;

namespace SlimeHunter.EditorTools
{
    /// <summary>
    /// "floresta final" — Start e Save diegéticos (fase 3).
    ///   • Clareira do Título (fora do mapa, em T): o jogador nasce aqui, vê o letreiro "SLIME SLIME HUNTER"
    ///     flutuando e escolhe pulando dentro de um ovo de gosma: Novo Jogo (→ tutorial), Continuar (carrega o save), Sair.
    ///   • Totens de Gosma (SaveTotem) na chegada do hub, na entrada do Bosque, das Ruínas, do Lago e da sala do Rei.
    /// Menu: Slime Hunter > Floresta Final > Construir Titulo e Totens (também no "Construir Tudo", por último).
    /// </summary>
    public static class FlorestaFinalTitulo
    {
        const string ScenePath = "Assets/_Project/Scenes/floresta final.unity";
        const string RootName = "Titulo e Save (ProBuilder)";
        public const string SpawnName = "SpawnDoTitulo";

        public static readonly Vector3 T = new Vector3(0f, 30f, 260f);
        const float R = 14f;

        static Material grassM, rockM, eggM, crystalM, textM;

        struct TotemSpot
        {
            public string name; public Vector3 pos; public Vector3 facing;
            public TotemSpot(string n, Vector3 p, Vector3 f) { name = n; pos = p; facing = f; }
        }

        // Ao lado do ponto de chegada de cada área, sem bloquear caminho (o totem não tem colisão sólida).
        static readonly TotemSpot[] Totems =
        {
            new TotemSpot("Hub", new Vector3(11f, 0f, -1.5f), Vector3.left),
            new TotemSpot("Bosque", new Vector3(-11.5f, 5f, 47f), Vector3.forward),
            new TotemSpot("Ruinas", new Vector3(15f, 0f, 36f), Vector3.forward),
            new TotemSpot("Lago", new Vector3(-9.5f, -2f, -57.5f), Vector3.back),
            new TotemSpot("Rei", new Vector3(-30.5f, -39.9f, -19f), Vector3.forward),
        };

        [MenuItem("Slime Hunter/Floresta Final/Construir Titulo e Totens")]
        public static void Build()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                Debug.LogError("[Slime Hunter] Abra a cena 'floresta final' antes de construir o Título.");
                return;
            }
            foreach (var go in scene.GetRootGameObjects().Where(g => g.name == RootName)) Object.DestroyImmediate(go);

            grassM = Mat("M_FF_GramaTitulo", new Color(0.3f, 0.55f, 0.28f));
            rockM = Mat("M_FF_PedraTitulo", new Color(0.42f, 0.42f, 0.46f));
            eggM = Emissive("M_FF_OvoDeGosma");
            crystalM = Emissive("M_FF_CristalTotem");
            textM = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf").material;

            var root = new GameObject(RootName).transform;
            var spawn = Clareira(Group(root, "Clareira do Titulo"));
            var totems = Group(root, "Totens de Save");
            Physics.SyncTransforms();
            foreach (var t in Totems) Totem(totems, t);

            var player = Object.FindAnyObjectByType<Player.PlayerController>();
            if (player != null) player.transform.SetPositionAndRotation(spawn.position, spawn.rotation);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Slime Hunter] Título e totens construídos em " + ScenePath);
        }

        // ---------- Clareira do Título ----------

        static Transform Clareira(Transform p)
        {
            var floor = ShapeGenerator.GenerateCylinder(PivotLocation.Center, 24, R, 1f, 0);
            Setup(floor, p, "Chao da Clareira (ProBuilder)", T + Vector3.down * 0.5f, Quaternion.identity, grassM, true);

            // Borda: pedras baixas (visuais) + parede invisível alta para não cair.
            for (int i = 0; i < 18; i++)
            {
                float a = i * 20f * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                float h = 0.8f + (i % 3) * 0.5f;
                var rock = Cube(p, "Pedra da Borda", T + dir * (R - 0.6f) + Vector3.up * (h / 2f), new Vector3(2.6f, h, 1.4f), rockM);
                rock.transform.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(0f, 0f, (i % 2 == 0 ? 4f : -6f));
            }
            var wall = new GameObject("Borda Invisivel");
            wall.transform.SetParent(p, false);
            for (int i = 0; i < 24; i++)
            {
                float a = i * 15f * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var piece = new GameObject("Parede");
                piece.transform.SetParent(wall.transform, false);
                piece.transform.SetPositionAndRotation(T + dir * (R + 0.2f) + Vector3.up * 3f, Quaternion.LookRotation(dir));
                piece.AddComponent<BoxCollider>().size = new Vector3(4f, 6f, 0.6f);
            }

            // Cogumelos e tufos (enfeites, sem colisão).
            for (int i = 0; i < 10; i++)
            {
                float a = (i * 37f + 15f) * Mathf.Deg2Rad;
                Vector3 pos = T + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (R - 3.5f - (i % 3));
                if (pos.z > T.z + 1f && Mathf.Abs(pos.x - T.x) < 8f) continue; // não esconde os ovos
                Mushroom(p, pos, 0.6f + (i % 4) * 0.25f, i);
            }

            // Letreiro do título flutuando (texto no mundo).
            var title = Text(p, "Letreiro SLIME SLIME HUNTER", T + new Vector3(0f, 6.2f, 9f), "SLIME SLIME HUNTER", 120, 0.12f, new Color(0.55f, 1f, 0.45f));
            var tb = title.AddComponent<Bobbing>();
            SetFloat(tb, "height", 0.3f);
            var sub = Text(p, "Letreiro subtitulo", T + new Vector3(0f, 4.6f, 9f), "Glunb! Pule dentro de um ovo de gosma", 60, 0.08f, Color.white);
            SetFloat(sub.AddComponent<Bobbing>(), "swayDegrees", 1.5f);

            AddLight(p, "Luz do Letreiro", T + new Vector3(0f, 6f, 6f), new Color(0.6f, 1f, 0.5f), 4f, 14f);
            AddLight(p, "Luz da Clareira", T + new Vector3(0f, 8f, -2f), new Color(1f, 0.9f, 0.75f), 3f, 26f);

            StyleTitleTexts();
            ControlsBoard(p, T + new Vector3(-8.5f, 0f, -3.5f), T + new Vector3(0f, 0f, -8f));

            var tutorialSpawn = GameObject.Find(FlorestaFinalTutorial.SpawnName);
            Egg(p, "Ovo Novo Jogo", T + new Vector3(-5f, 0f, 3.5f), TitleEgg.Choice.NewGame, "Novo Jogo", new Color(0.4f, 1f, 0.45f), tutorialSpawn != null ? tutorialSpawn.transform : null);
            Egg(p, "Ovo Continuar", T + new Vector3(0f, 0f, 5f), TitleEgg.Choice.Continue, "Continuar", new Color(0.35f, 0.75f, 1f), null);
            Egg(p, "Ovo Sair", T + new Vector3(5f, 0f, 3.5f), TitleEgg.Choice.Quit, "Sair", new Color(1f, 0.45f, 0.4f), null);

            return Marker(p, SpawnName, T + new Vector3(0f, 0.1f, -8f), Vector3.forward);
        }

        /// <summary>
        /// Letreiro legível contra o céu claro: verde mais forte + sombra escura atrás (cópia do texto deslocada).
        /// Pode rodar de novo na cena já construída (não mexe na hierarquia do resto).
        /// </summary>
        public static void StyleTitleTexts()
        {
            Style(GameObject.Find("Letreiro SLIME SLIME HUNTER"), new Color(0.38f, 0.95f, 0.28f), 0.07f);
            Style(GameObject.Find("Letreiro subtitulo"), Color.white, 0.035f);
        }

        static void Style(GameObject go, Color color, float offset)
        {
            if (go == null) return;
            var tm = go.GetComponent<TextMesh>();
            tm.color = color;
            go.GetComponent<MeshRenderer>().sortingOrder = 1;
            var old = go.transform.Find("Sombra");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var sh = new GameObject("Sombra");
            sh.transform.SetParent(go.transform, false);
            sh.transform.localPosition = new Vector3(offset, -offset, 0.05f) / Mathf.Max(0.001f, go.transform.lossyScale.x);
            var s = sh.AddComponent<TextMesh>();
            s.font = tm.font; s.text = tm.text; s.fontSize = tm.fontSize; s.characterSize = tm.characterSize;
            s.anchor = tm.anchor; s.alignment = tm.alignment; s.color = new Color(0.03f, 0.12f, 0.05f, 0.9f);
            var r = sh.GetComponent<MeshRenderer>();
            r.sharedMaterial = go.GetComponent<MeshRenderer>().sharedMaterial;
            r.sortingOrder = 0;
        }

        static void Egg(Transform p, string name, Vector3 pos, TitleEgg.Choice choice, string label, Color color, Transform target)
        {
            var root = new GameObject(name);
            root.transform.SetParent(p, false);
            root.transform.position = pos;
            var zone = root.AddComponent<BoxCollider>();
            zone.isTrigger = true;
            zone.center = new Vector3(0f, 1.2f, 0f);
            zone.size = new Vector3(2.2f, 2.4f, 2.2f);

            var pedestal = ShapeGenerator.GenerateCylinder(PivotLocation.Center, 12, 1.2f, 0.25f, 0);
            Setup(pedestal, root.transform, "Pedestal (ProBuilder)", pos + Vector3.up * 0.125f, Quaternion.identity, rockM, true);

            var egg = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            egg.name = "Ovo";
            Object.DestroyImmediate(egg.GetComponent<Collider>());
            egg.transform.SetParent(root.transform, false);
            egg.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            egg.transform.localScale = new Vector3(1.3f, 1.6f, 1.3f);
            egg.GetComponent<MeshRenderer>().sharedMaterial = eggM;

            var text = Text(root.transform, "Rotulo", pos + Vector3.up * 2.7f, label, 64, 0.045f, Color.white);
            text.AddComponent<Billboard>();
            var light = AddLight(root.transform, "Brilho", pos + Vector3.up * 1.2f, color, 2f, 5f);

            var te = root.AddComponent<TitleEgg>();
            var so = new SerializedObject(te);
            so.FindProperty("choice").enumValueIndex = (int)choice;
            so.FindProperty("target").objectReferenceValue = target;
            so.FindProperty("egg").objectReferenceValue = egg.transform;
            so.FindProperty("label").objectReferenceValue = text.GetComponent<TextMesh>();
            so.FindProperty("glow").objectReferenceValue = light;
            so.FindProperty("color").colorValue = color;
            so.FindProperty("text").stringValue = label;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Placa de madeira com os controles (substitui o texto de controles que ficava na tela).</summary>
        static void ControlsBoard(Transform p, Vector3 pos, Vector3 viewer)
        {
            Vector3 away = pos - viewer; away.y = 0f;
            var rot = Quaternion.LookRotation(away.normalized);
            var root = new GameObject("Placa de Controles");
            root.transform.SetParent(p, false);
            root.transform.SetPositionAndRotation(pos, rot);
            var wood = Mat("M_FF_Madeira", new Color(0.42f, 0.28f, 0.18f));
            var dark = Mat("M_FF_MadeiraEscura", new Color(0.22f, 0.15f, 0.1f));
            foreach (float x in new[] { -1.6f, 1.6f })
            {
                var post = Cube(p, "Poste", pos + rot * new Vector3(x, 1f, 0.05f), new Vector3(0.2f, 2f, 0.2f), wood);
                post.transform.SetParent(root.transform, true);
            }
            var board = Cube(p, "Tabua", pos + rot * new Vector3(0f, 2.05f, 0.1f), new Vector3(3.8f, 2.1f, 0.12f), dark);
            board.transform.rotation = rot;
            board.transform.SetParent(root.transform, true);
            var text = Text(root.transform, "Controles", pos + rot * new Vector3(0f, 2.05f, -0.02f),
                "CONTROLES\n" +
                "WASD  andar aos saltinhos\n" +
                "Espaço  pular (2x no ar)\n" +
                "Shift  dash\n" +
                "Clique  tiro rápido\n" +
                "Segurar/soltar  tiro carregado\n" +
                "E  absorver (em cima da poça)\n" +
                "Ctrl / C  impacto (no ar)\n" +
                "F  interagir", 56, 0.03f, new Color(1f, 0.95f, 0.8f));
            text.transform.rotation = rot;
        }

        static void Mushroom(Transform p, Vector3 pos, float s, int i)
        {
            var stem = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stem.name = "Cogumelo";
            Object.DestroyImmediate(stem.GetComponent<Collider>());
            stem.transform.SetParent(p, false);
            stem.transform.position = pos + Vector3.up * (0.5f * s);
            stem.transform.localScale = new Vector3(0.25f * s, 0.5f * s, 0.25f * s);
            stem.GetComponent<MeshRenderer>().sharedMaterial = Mat("M_FF_CauleCogumelo", new Color(0.92f, 0.88f, 0.8f));
            var cap = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            cap.name = "Chapeu";
            Object.DestroyImmediate(cap.GetComponent<Collider>());
            cap.transform.SetParent(stem.transform, false);
            cap.transform.localPosition = new Vector3(0f, 1f, 0f);
            cap.transform.localScale = new Vector3(3.2f, 1.1f, 3.2f);
            cap.GetComponent<MeshRenderer>().sharedMaterial = Mat(i % 2 == 0 ? "M_FF_ChapeuVermelho" : "M_FF_ChapeuRoxo",
                i % 2 == 0 ? new Color(0.85f, 0.25f, 0.25f) : new Color(0.55f, 0.35f, 0.85f));
        }

        // ---------- Totens de save ----------

        static void Totem(Transform p, TotemSpot spot)
        {
            Vector3 pos = spot.pos;
            int mask = ~LayerMask.GetMask("Player", "Enemy");
            if (Physics.Raycast(pos + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 8f, mask, QueryTriggerInteraction.Ignore))
                pos = hit.point;
            else Debug.LogWarning("[Slime Hunter] Totem " + spot.name + " sem chão embaixo; ficou em " + pos);

            var root = new GameObject("Totem de Save - " + spot.name);
            root.transform.SetParent(p, false);
            root.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(spot.facing));
            var zone = root.AddComponent<BoxCollider>();
            zone.isTrigger = true;
            zone.center = new Vector3(0f, 1.5f, 0f);
            zone.size = new Vector3(2.4f, 3f, 2.4f);

            // Pedestal de pedra (sem colisão: nunca fecha um caminho) e cristal de gosma flutuando.
            var baseGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            baseGo.name = "Pedestal";
            Object.DestroyImmediate(baseGo.GetComponent<Collider>());
            baseGo.transform.SetParent(root.transform, false);
            baseGo.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            baseGo.transform.localScale = new Vector3(0.9f, 0.45f, 0.9f);
            baseGo.GetComponent<MeshRenderer>().sharedMaterial = rockM;

            var crystal = new GameObject("Cristal").transform;
            crystal.SetParent(root.transform, false);
            crystal.localPosition = new Vector3(0f, 1.9f, 0f);
            var gem = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gem.name = "Gema";
            Object.DestroyImmediate(gem.GetComponent<Collider>());
            gem.transform.SetParent(crystal, false);
            gem.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
            gem.transform.localScale = new Vector3(0.55f, 0.8f, 0.55f);
            gem.GetComponent<MeshRenderer>().sharedMaterial = crystalM;

            var light = AddLight(root.transform, "Luz", pos + Vector3.up * 2f, new Color(0.35f, 0.75f, 1f), 1.2f, 6f);
            var text = Text(root.transform, "Texto Salvo", pos + Vector3.up * 3f, "Glub! Progresso salvo", 56, 0.04f, Color.white);
            text.AddComponent<Billboard>();

            var spawn = Marker(root.transform, "Ponto de Save", pos + spot.facing.normalized * 2f + Vector3.up * 0.1f, spot.facing);

            var totem = root.AddComponent<SaveTotem>();
            var so = new SerializedObject(totem);
            so.FindProperty("spawnPoint").objectReferenceValue = spawn;
            so.FindProperty("crystal").objectReferenceValue = crystal;
            so.FindProperty("glow").objectReferenceValue = light;
            so.FindProperty("floatingText").objectReferenceValue = text.GetComponent<TextMesh>();
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------- Utilidades ----------

        static Material Emissive(string name)
        {
            var m = Mat(name, Color.white);
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.white * 0.5f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.85f);
            EditorUtility.SetDirty(m);
            return m;
        }

        static GameObject Text(Transform p, string name, Vector3 pos, string text, int fontSize, float charSize, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(p, false);
            go.transform.position = pos;
            var tm = go.AddComponent<TextMesh>();
            tm.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.text = text;
            tm.fontSize = fontSize;
            tm.characterSize = charSize;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            go.GetComponent<MeshRenderer>().sharedMaterial = textM;
            return go;
        }

        static Light AddLight(Transform p, string name, Vector3 pos, Color color, float intensity, float range)
        {
            var l = new GameObject(name).AddComponent<Light>();
            l.transform.SetParent(p, false);
            l.transform.position = pos;
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            return l;
        }
    }
}

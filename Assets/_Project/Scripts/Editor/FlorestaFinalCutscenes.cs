using System.Collections.Generic;
using System.Linq;
using SlimeHunter.Combat;
using SlimeHunter.Enemies;
using SlimeHunter.Save;
using SlimeHunter.Story;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.Timeline;
using static SlimeHunter.EditorTools.PlayerSetup;

namespace SlimeHunter.EditorTools
{
    /// <summary>
    /// Cutscenes no Timeline (fase 5), com câmeras Cinemachine, atores animados, falas (DialogueTrack) e sinais.
    ///   • Abertura (Novo Jogo): o protagonista acorda na Clareira do Despertar, tenta conversar com outro slime
    ///     ("Glunb?"), o Blorp responde "BLORP!!", cospe nele e foge → começa o tutorial.
    ///   • Final "O Novo Rei" (ao absorver o Rei): cresce, fica dourado e ganha a coroa ("GLUUUNB!!!"); na entrada
    ///     da floresta um slimezinho aparece ("...blorp?") e o Novo Rei sorri ameaçador → tela preta e créditos.
    /// Menu: Slime Hunter > Floresta Final > Construir Cutscenes (último passo do "Construir Tudo").
    /// </summary>
    public static class FlorestaFinalCutscenes
    {
        const string ScenePath = "Assets/_Project/Scenes/floresta final.unity";
        const string RootName = "Cutscenes (Timeline)";
        const string Dir = "Assets/_Project/Timeline";

        /// <summary>Nomes da equipe nos créditos — EDITE AQUI.</summary>
        const string Equipe = "Alan  ·  Chris  ·  (seu nome aqui)";

        // Abertura: spawn do tutorial (o protagonista acorda aqui, virado para -Z).
        static readonly Vector3 S = new Vector3(200f, 0f, 247f);
        static readonly Vector3 B = new Vector3(199.3f, 0f, 241.3f);
        // Final: sala do Rei (C = centro da arena) e a entrada (hub).
        static readonly Vector3 KC = new Vector3(-34f, -40f, -5f);
        static readonly Vector3 KA = KC + new Vector3(0f, 0f, 8f);
        static readonly Vector3 Kid0 = new Vector3(7.5f, 0f, -11f), Kid1 = new Vector3(10.5f, 0f, -8.5f);
        static readonly Vector3 King2 = new Vector3(14.5f, 0f, -9.5f);
        static readonly Vector3 CreditsAt = new Vector3(0f, -300f, 0f);

        static readonly Color ProtaGreen = new Color(0.4f, 1f, 0.45f);
        static readonly Color Gold = new Color(1f, 0.78f, 0.18f);

        [MenuItem("Slime Hunter/Floresta Final/Construir Cutscenes")]
        public static void Build()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) { Debug.LogError("[Slime Hunter] Abra a cena 'floresta final'."); return; }
            foreach (var go in scene.GetRootGameObjects().Where(g => g.name == RootName)) Object.DestroyImmediate(go);
            if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/_Project", "Timeline");

            var brain = Object.FindAnyObjectByType<CinemachineBrain>();
            if (brain == null) { Debug.LogError("[Slime Hunter] Sem CinemachineBrain (aplique o Cinemachine no Player)."); return; }

            var root = new GameObject(RootName).transform;
            var opening = Abertura(root, brain);
            var ending = Final(root, brain);

            // Gatilhos: ovo "Novo Jogo" → abertura; Rei absorvido → final.
            var egg = Object.FindObjectsByType<TitleEgg>(FindObjectsInactive.Include).FirstOrDefault(e => e.Kind == TitleEgg.Choice.NewGame);
            if (egg != null) { ClearListeners(egg.OnChosen); UnityEventTools.AddPersistentListener(egg.OnChosen, opening.Play); EditorUtility.SetDirty(egg); }
            else Debug.LogWarning("[Slime Hunter] Ovo Novo Jogo não encontrado (construa o Título).");

            var king = Object.FindAnyObjectByType<KingSlime>(FindObjectsInactive.Include);
            var kingAbsorb = king != null ? king.GetComponent<AbsorbableSlime>() : null;
            if (kingAbsorb != null) { ClearListeners(kingAbsorb.OnAbsorbed); UnityEventTools.AddPersistentListener(kingAbsorb.OnAbsorbed, ending.Play); EditorUtility.SetDirty(kingAbsorb); }
            else Debug.LogWarning("[Slime Hunter] Rei Slime não encontrado (construa a Sala do Rei).");

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Slime Hunter] Cutscenes construídas.");
        }

        static void ClearListeners(UnityEventBase e)
        {
            for (int i = e.GetPersistentEventCount() - 1; i >= 0; i--) UnityEventTools.RemovePersistentListener(e, i);
        }

        // =====================================================================
        // ABERTURA
        // =====================================================================

        static Cutscene Abertura(Transform root, CinemachineBrain brain)
        {
            var g = Group(root, "Abertura");
            var director = g.gameObject.AddComponent<PlayableDirector>();
            var tl = NewTimeline("Abertura");

            var actors = Group(g, "Atores"); actors.gameObject.AddComponent<Animator>();
            var prota = Actor(actors, "Protagonista", S, 180f, Mat("M_Ator_Protagonista", ProtaGreen), 1f);
            var blorp = Actor(actors, "Blorp", new Vector3(190f, 0f, 241.8f), 7f, Mat("M_Ator_Blorp", new Color(0.25f, 0.85f, 0.8f)), 0.95f);
            var cams = Group(g, "Cameras"); cams.gameObject.AddComponent<Animator>();
            var midTarget = new GameObject("Alvo Meio").transform; midTarget.SetParent(g, false); midTarget.position = new Vector3(199.6f, 0.6f, 244.2f);

            var cFeixe = Cam(cams, "Cam Feixe", new Vector3(200f, 7.5f, 232f), Alvo(prota));
            var cRosto = Cam(cams, "Cam Rosto", S + new Vector3(0.6f, 0.7f, -2f), Alvo(prota));
            var cLado = Cam(cams, "Cam Lado", new Vector3(199.6f, 4.6f, 238.8f), midTarget);
            var cOmbro = Cam(cams, "Cam Ombro", S + new Vector3(0.6f, 1.3f, 1.6f), Alvo(blorp));
            var cImpacto = Cam(cams, "Cam Impacto", new Vector3(200.7f, 0.9f, 244.3f), Alvo(prota));

            // --- Câmeras (cortes) ---
            var camTrack = tl.CreateTrack<CinemachineTrack>(null, "Cameras Cinemachine");
            director.SetGenericBinding(camTrack, brain);
            Shot(director, camTrack, cFeixe, 0f, 4f);
            Shot(director, camTrack, cRosto, 4f, 3.5f);
            Shot(director, camTrack, cLado, 7.5f, 4f);
            Shot(director, camTrack, cOmbro, 11.5f, 2.5f);
            Shot(director, camTrack, cImpacto, 14f, 1.5f);

            // --- Movimento da câmera do feixe (desce devagar) ---
            var camClip = NewClip(tl, "Abertura_Cameras");
            Vec(camClip, "Cam Feixe", "m_LocalPosition", (0f, new Vector3(200f, 7.5f, 232f)), (4f, new Vector3(200f, 5f, 238.5f)));
            Vec(camClip, "Cam Lado", "m_LocalPosition", (7.5f, new Vector3(199.6f, 4.6f, 238.8f)), (11.5f, new Vector3(200.3f, 4.2f, 239.3f)));
            AnimTrack(tl, director, "Camera (movimento)", cams.GetComponent<Animator>(), camClip);

            // --- Atores ---
            var act = NewClip(tl, "Abertura_Atores");
            // Protagonista: deitado (espalhado) → acorda em 3 tempos; vira para o Blorp; leva o cuspe.
            Vec(act, "Protagonista", "m_LocalPosition", (0f, S), (15.5f, S));
            Vec(act, "Protagonista", "m_LocalScale",
                (0f, new Vector3(1.4f, 0.35f, 1.4f)), (4.6f, new Vector3(1.4f, 0.35f, 1.4f)), (4.9f, new Vector3(1.45f, 0.3f, 1.45f)),
                (5.2f, new Vector3(0.8f, 1.3f, 0.8f)), (5.5f, new Vector3(1.15f, 0.85f, 1.15f)), (5.8f, Vector3.one),
                (14.05f, Vector3.one), (14.2f, new Vector3(1.35f, 0.65f, 1.35f)), (14.6f, Vector3.one));
            Float(act, "Protagonista", typeof(Transform), "localEulerAnglesRaw.y", (0f, 180f), (9.2f, 180f), (9.6f, 187f), (15.5f, 187f));
            // Olhos fechados (dormindo) até acordar.
            Vec(act, "Protagonista/Olhos", "m_LocalScale", (0f, new Vector3(1f, 0.15f, 1f)), (5.0f, new Vector3(1f, 0.15f, 1f)), (5.3f, Vector3.one));
            // Blorp: chega aos pulinhos, infla e cospe.
            Hops(act, "Blorp", new Vector3(190f, 0f, 241.8f), B, 7.5f, 9.6f, 3, 0.8f);
            Vec(act, "Blorp", "m_LocalScale",
                (0f, Vector3.zero), (7.49f, Vector3.zero), (7.5f, Vector3.one), (11.6f, Vector3.one), (12.9f, new Vector3(1.35f, 1.5f, 1.35f)),
                (13.05f, new Vector3(0.85f, 1.25f, 0.85f)), (13.4f, Vector3.one));
            var blorpPath = "Blorp";
            Vec(act, blorpPath + "/Boca", "m_LocalScale", (0f, Vector3.zero), (12.7f, Vector3.zero), (12.95f, new Vector3(0.35f, 0.3f, 0.2f)), (13.5f, Vector3.zero));
            AnimTrack(tl, director, "Atores", actors.GetComponent<Animator>(), act);

            // --- Falas ---
            var talk = tl.CreateTrack<DialogueTrack>(null, "Falas");
            Line(director, talk, prota, "...glunb?", 5.6f, 1.7f, 1f);
            Line(director, talk, prota, "Glunb! Glunb glunb?", 9.6f, 1.8f, 1f);
            Line(director, talk, blorp, "BLORP!!", 11.7f, 1.5f, 1.25f);
            Line(director, talk, prota, "BLUB?!", 14.2f, 1.2f, 1.1f);

            // --- Sinal: o Blorp cospe (projétil de verdade, acerta o jogador) ---
            var actions = g.gameObject.AddComponent<StoryActions>();
            SetRef(actions, "projectilePrefab", AssetDatabase.LoadAssetAtPath<SlimeProjectile>(PrefabDir + "/EnemyGooProjectile.prefab"));
            SetRef(actions, "spitFrom", prota.parent.Find("Blorp/Boca"));
            SetFloat(actions, "spitSpeed", 6f);
            var receiver = g.gameObject.AddComponent<SignalReceiver>();
            var sigTrack = tl.CreateTrack<SignalTrack>(null, "Sinais");
            director.SetGenericBinding(sigTrack, receiver);
            Signal(sigTrack, receiver, "Sinal_Cuspe", 13.0f, actions.SpitAtPlayer);

            Finish(director, tl);

            var cut = g.gameObject.AddComponent<Cutscene>();
            SetRef(cut, "playerSpot", GameObject.Find(FlorestaFinalTutorial.SpawnName)?.transform);
            SetActors(cut, actors.gameObject, cams.gameObject);
            UnityEventTools.AddStringPersistentListener(cut.OnFinished, cut.HintAfter,
                "Esse slime cuspiu em você e fugiu! Glunb... aprenda a se mexer e vá atrás dele.");
            actors.gameObject.SetActive(false); cams.gameObject.SetActive(false);
            return cut;
        }

        // =====================================================================
        // FINAL: O NOVO REI
        // =====================================================================

        static Cutscene Final(Transform root, CinemachineBrain brain)
        {
            var g = Group(root, "Final - O Novo Rei");
            var director = g.gameObject.AddComponent<PlayableDirector>();
            var tl = NewTimeline("Final_ONovoRei");

            var actors = Group(g, "Atores"); actors.gameObject.AddComponent<Animator>();
            var gold = Mat("M_FF_Coroa", Gold);
            var prota = Actor(actors, "Protagonista", KA, 180f, Mat("M_Ator_Protagonista", ProtaGreen), 1f, crown: gold);
            var kid = Actor(actors, "Slimezinho", Kid0, 104f, Mat("M_Ator_Slimezinho", new Color(0.6f, 1f, 0.75f)), 0.55f);
            var rei = Actor(actors, "Novo Rei", King2, -76f, Mat("M_Ator_NovoRei", Gold), 2.8f, crown: gold);
            Credits(actors, "Creditos");

            var cams = Group(g, "Cameras"); cams.gameObject.AddComponent<Animator>();
            var cOrbita = Cam(cams, "Cam Orbita", KA + new Vector3(5f, 1.2f, -4f), Alvo(prota));
            var cEntrada = Cam(cams, "Cam Entrada", new Vector3(12.8f, 0.5f, -11.5f), Alvo(kid));
            var cRei = Cam(cams, "Cam Novo Rei", new Vector3(8.4f, 0.45f, -7.4f), Alvo(rei));
            var cCred = Cam(cams, "Cam Creditos", CreditsAt + new Vector3(0f, 0f, -12f), null);

            var camTrack = tl.CreateTrack<CinemachineTrack>(null, "Cameras Cinemachine");
            director.SetGenericBinding(camTrack, brain);
            Shot(director, camTrack, cOrbita, 0f, 6.5f);
            Shot(director, camTrack, cEntrada, 6.5f, 4f);
            Shot(director, camTrack, cRei, 10.5f, 5f);
            Shot(director, camTrack, cCred, 15.5f, 25f);

            var camClip = NewClip(tl, "Final_Cameras");
            Vec(camClip, "Cam Orbita", "m_LocalPosition",
                (0f, KA + new Vector3(5f, 1.2f, -4f)), (3f, KA + new Vector3(0f, 1.6f, -6.5f)), (6.5f, KA + new Vector3(-2.5f, 3.5f, -9.5f)));
            Vec(camClip, "Cam Novo Rei", "m_LocalPosition", (10.5f, new Vector3(8.4f, 0.45f, -7.4f)), (15.5f, new Vector3(9.3f, 0.75f, -7.6f)));
            AnimTrack(tl, director, "Camera (movimento)", cams.GetComponent<Animator>(), camClip);

            var act = NewClip(tl, "Final_Atores");
            // Protagonista absorve o Rei: tremelique, cresce, fica dourado e a coroa cai na cabeça.
            Vec(act, "Protagonista", "m_LocalPosition", (0f, KA), (6.5f, KA));
            Vec(act, "Protagonista", "m_LocalScale",
                (0f, Vector3.one), (0.4f, new Vector3(1.2f, 0.8f, 1.2f)), (0.8f, new Vector3(0.9f, 1.15f, 0.9f)),
                (1.5f, Vector3.one * 1.2f), (2.2f, new Vector3(1.9f, 1.4f, 1.9f)), (2.9f, new Vector3(1.6f, 2.1f, 1.6f)),
                (3.6f, Vector3.one * 2.4f), (4.2f, new Vector3(2.9f, 2.5f, 2.9f)), (4.6f, Vector3.one * 2.8f), (6.5f, Vector3.one * 2.8f));
            ColorCurve(act, "Protagonista/Corpo", (0f, ProtaGreen), (2f, ProtaGreen), (4.5f, Gold), (6.5f, Gold));
            Vec(act, "Protagonista/Coroa", "m_LocalPosition", (0f, new Vector3(0f, 3f, 0f)), (4.3f, new Vector3(0f, 3f, 0f)), (4.8f, new Vector3(0f, 0.86f, 0f)));
            Vec(act, "Protagonista/Coroa", "m_LocalScale", (0f, Vector3.zero), (4.29f, Vector3.zero), (4.3f, Vector3.one));
            // Slimezinho entra na floresta aos pulinhos.
            Hops(act, "Slimezinho", Kid0, Kid1, 6.6f, 8.4f, 3, 0.45f);
            // Novo Rei sorri: olhos apertam, boca aparece.
            Vec(act, "Novo Rei", "m_LocalPosition", (0f, King2), (15.5f, King2));
            Vec(act, "Novo Rei/Olhos", "m_LocalScale", (0f, Vector3.one), (11.4f, Vector3.one), (11.8f, new Vector3(1.1f, 0.45f, 1f)));
            Vec(act, "Novo Rei/Boca", "m_LocalScale", (0f, Vector3.zero), (11.4f, Vector3.zero), (11.9f, new Vector3(0.5f, 0.1f, 0.12f)),
                (12.8f, new Vector3(0.5f, 0.1f, 0.12f)), (13.1f, new Vector3(0.55f, 0.3f, 0.15f)));
            Vec(act, "Novo Rei", "m_LocalScale", (0f, Vector3.one * 2.8f), (12.8f, Vector3.one * 2.8f), (13.1f, new Vector3(3.1f, 2.5f, 3.1f)), (13.5f, Vector3.one * 2.9f));
            // Créditos sobem.
            Vec(act, "Creditos", "m_LocalPosition", (15.5f, CreditsAt + new Vector3(0f, -7f, 0f)), (39.5f, CreditsAt + new Vector3(0f, 24f, 0f)));
            AnimTrack(tl, director, "Atores", actors.GetComponent<Animator>(), act);

            var talk = tl.CreateTrack<DialogueTrack>(null, "Falas");
            Line(director, talk, prota, "GLUUUUUUNB!!!", 4.8f, 1.7f, 0.55f);
            Line(director, talk, kid, "...blorp?", 8.6f, 1.8f, 1.6f);
            Line(director, talk, rei, "Glunb...", 11.0f, 1.5f, 0.6f);
            Line(director, talk, rei, "GLUUUUUUUUNB!!!", 12.8f, 2.6f, 0.5f);

            var receiver = g.gameObject.AddComponent<SignalReceiver>();
            var sigTrack = tl.CreateTrack<SignalTrack>(null, "Sinais");
            director.SetGenericBinding(sigTrack, receiver);
            var cut = g.gameObject.AddComponent<Cutscene>();
            Signal(sigTrack, receiver, "Sinal_Tremor_Coroa", 4.85f, cut.ShakeBig);
            Signal(sigTrack, receiver, "Sinal_Tremor_Grito", 12.9f, cut.ShakeBig);

            Finish(director, tl);

            var spot = new GameObject("Jogador durante o final").transform;
            spot.SetParent(g, false);
            spot.SetPositionAndRotation(KC + new Vector3(0f, 0.1f, -13f), Quaternion.LookRotation(Vector3.forward));
            SetRef(cut, "playerSpot", spot);
            SetActors(cut, actors.gameObject, cams.gameObject);
            var so = new SerializedObject(cut);
            so.FindProperty("returnControl").boolValue = false;
            so.FindProperty("music").intValue = (int)Audio.MusicTrack.Ending;
            so.ApplyModifiedPropertiesWithoutUndo();
            var actions = g.gameObject.AddComponent<StoryActions>();
            UnityEventTools.AddPersistentListener(cut.OnFinished, actions.ReturnToTitle);
            actors.gameObject.SetActive(false); cams.gameObject.SetActive(false);
            return cut;
        }

        static void Credits(Transform p, string name)
        {
            var credits = new GameObject(name).transform;
            credits.SetParent(p, false);
            credits.localPosition = CreditsAt + new Vector3(0f, -7f, 0f);

            var back = GameObject.CreatePrimitive(PrimitiveType.Quad);
            back.name = "Tela Preta";
            Object.DestroyImmediate(back.GetComponent<Collider>());
            back.transform.SetParent(p, false);
            back.transform.localPosition = CreditsAt + new Vector3(0f, 0f, 3f);
            back.transform.localScale = new Vector3(80f, 50f, 1f);
            back.GetComponent<MeshRenderer>().sharedMaterial = Black();

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var tgo = new GameObject("Texto");
            tgo.transform.SetParent(credits, false);
            var tm = tgo.AddComponent<TextMesh>();
            tm.font = font;
            tm.fontSize = 64;
            tm.characterSize = 0.06f;
            tm.anchor = TextAnchor.UpperCenter;
            tm.alignment = TextAlignment.Center;
            tm.lineSpacing = 1.1f;
            tm.color = new Color(0.75f, 1f, 0.65f);
            tm.text =
                "<size=110>SLIME SLIME HUNTER</size>\n\n\n" +
                "Um jogo de\n<size=80>" + Equipe + "</size>\n\n\n" +
                "Dirigido por\n<size=80>Michael Bay</size>\n(mentira)\n\n\n" +
                "Música do final\n<size=80>\"Crawling\" - Linkin Park</size>\n(tocando na nossa cabeça)\n\n\n" +
                "Feito com Unity, Cinemachine, Timeline\ne muita, muita gosma\n\n\n" +
                "Nenhum slime foi ferido...\n(mentira, foram todos absorvidos)\n\n\n" +
                "<size=90>Obrigado por jogar!</size>\n\n<size=110>GLUUUUUNB!</size>";
            tgo.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        }

        // =====================================================================
        // Peças
        // =====================================================================

        /// <summary>
        /// Ator de cutscene: "Mover" (filho do grupo animado) com corpo, olhos, boca e, se pedido, coroa.
        /// O pivô fica no chão; a escala do Mover faz o squash sem tirar o slime do chão.
        /// </summary>
        static Transform Actor(Transform group, string name, Vector3 pos, float yaw, Material body, float scale, Material crown = null)
        {
            var mover = new GameObject(name).transform;
            mover.SetParent(group, false);
            mover.localPosition = pos;
            mover.localRotation = Quaternion.Euler(0f, yaw, 0f);
            mover.localScale = Vector3.one * scale;

            var corpo = Prim(PrimitiveType.Sphere, "Corpo", mover, new Vector3(0f, 0.45f, 0f), new Vector3(1.1f, 0.9f, 1.1f), body);
            corpo.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            var eyeMat = Mat("M_SlimeEye", new Color(0.08f, 0.05f, 0.05f));
            var olhos = new GameObject("Olhos").transform;
            olhos.SetParent(mover, false);
            olhos.localPosition = new Vector3(0f, 0.55f, 0.46f);
            foreach (float x in new[] { -0.18f, 0.18f })
                Prim(PrimitiveType.Sphere, "Olho", olhos, new Vector3(x, 0f, 0f), new Vector3(0.13f, 0.2f, 0.08f), eyeMat);
            var boca = Prim(PrimitiveType.Sphere, "Boca", mover, new Vector3(0f, 0.33f, 0.5f), Vector3.zero, eyeMat);
            boca.transform.localScale = Vector3.zero;

            var alvo = new GameObject("Alvo").transform;
            alvo.SetParent(mover, false);
            alvo.localPosition = new Vector3(0f, 0.5f, 0f);

            if (crown != null)
            {
                var coroa = new GameObject("Coroa").transform;
                coroa.SetParent(mover, false);
                coroa.localPosition = new Vector3(0f, 0.86f, 0f);
                Prim(PrimitiveType.Cylinder, "Aro", coroa, Vector3.zero, new Vector3(0.5f, 0.06f, 0.5f), crown);
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 72f * Mathf.Deg2Rad;
                    var tip = Prim(PrimitiveType.Cube, "Ponta", coroa, new Vector3(Mathf.Cos(a) * 0.22f, 0.12f, Mathf.Sin(a) * 0.22f), new Vector3(0.08f, 0.2f, 0.08f), crown);
                    tip.transform.localRotation = Quaternion.Euler(0f, -i * 72f, 0f);
                }
            }
            return mover;
        }

        static Transform Alvo(Transform actor) => actor.Find("Alvo");

        static GameObject Prim(PrimitiveType t, string name, Transform parent, Vector3 pos, Vector3 scale, Material m)
        {
            var go = GameObject.CreatePrimitive(t);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            return go;
        }

        static CinemachineCamera Cam(Transform parent, string name, Vector3 pos, Transform lookAt)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var cam = go.AddComponent<CinemachineCamera>();
            cam.Priority = 0;
            var lens = cam.Lens; lens.FieldOfView = 55f; lens.NearClipPlane = 0.05f; lens.FarClipPlane = 500f; cam.Lens = lens;
            if (lookAt != null)
            {
                cam.Target.CustomLookAtTarget = true;
                cam.Target.LookAtTarget = lookAt;
                var comp = go.AddComponent<CinemachineRotationComposer>();
                comp.Damping = new Vector2(0.3f, 0.3f);
                go.transform.rotation = Quaternion.LookRotation(lookAt.position - pos);
            }
            else go.transform.rotation = Quaternion.LookRotation(Vector3.forward);
            return cam;
        }

        static Transform Group(Transform p, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(p, false);
            return t;
        }

        static Material Black()
        {
            const string path = "Assets/_Project/Materials/M_FF_Preto.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", Color.black);
            EditorUtility.SetDirty(m);
            return m;
        }

        static void SetActors(Cutscene cut, params GameObject[] objs)
        {
            var so = new SerializedObject(cut);
            var arr = so.FindProperty("actors");
            arr.arraySize = objs.Length;
            for (int i = 0; i < objs.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = objs[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------- Timeline ----------

        static TimelineAsset NewTimeline(string name)
        {
            string path = $"{Dir}/{name}.playable";
            AssetDatabase.DeleteAsset(path);
            var tl = ScriptableObject.CreateInstance<TimelineAsset>();
            AssetDatabase.CreateAsset(tl, path);
            return tl;
        }

        static void Finish(PlayableDirector director, TimelineAsset tl)
        {
            director.playableAsset = tl;
            director.playOnAwake = false;
            director.extrapolationMode = DirectorWrapMode.None;
            EditorUtility.SetDirty(tl);
            EditorUtility.SetDirty(director);
        }

        static void Shot(PlayableDirector director, CinemachineTrack track, CinemachineCamera cam, float start, float duration)
        {
            var clip = track.CreateClip<CinemachineShot>();
            clip.start = start;
            clip.duration = duration;
            clip.displayName = cam.name;
            var shot = (CinemachineShot)clip.asset;
            var id = new PropertyName(GUID.Generate().ToString());
            shot.VirtualCamera = new ExposedReference<CinemachineVirtualCameraBase> { exposedName = id };
            director.SetReferenceValue(id, cam);
        }

        static void Line(PlayableDirector director, DialogueTrack track, Transform speaker, string line, float start, float duration, float pitch)
        {
            var clip = track.CreateClip<DialogueClip>();
            clip.start = start;
            clip.duration = duration;
            clip.displayName = speaker.name + ": " + line;
            var a = (DialogueClip)clip.asset;
            a.line = line;
            a.pitch = pitch;
            var id = new PropertyName(GUID.Generate().ToString());
            a.speaker = new ExposedReference<Transform> { exposedName = id };
            director.SetReferenceValue(id, speaker);
            EditorUtility.SetDirty(a);
        }

        static void Signal(SignalTrack track, SignalReceiver receiver, string assetName, float time, UnityAction action)
        {
            string path = $"{Dir}/{assetName}.signal";
            var sig = AssetDatabase.LoadAssetAtPath<SignalAsset>(path);
            if (sig == null)
            {
                sig = ScriptableObject.CreateInstance<SignalAsset>();
                AssetDatabase.CreateAsset(sig, path);
            }
            var e = track.CreateMarker<SignalEmitter>(time);
            e.asset = sig;
            e.retroactive = false;
            e.emitOnce = true;
            var evt = new UnityEvent();
            UnityEventTools.AddPersistentListener(evt, action);
            receiver.AddReaction(sig, evt);
        }

        static AnimationClip NewClip(TimelineAsset tl, string name)
        {
            var clip = new AnimationClip { name = name, frameRate = 30f };
            AssetDatabase.AddObjectToAsset(clip, tl);
            return clip;
        }

        static void AnimTrack(TimelineAsset tl, PlayableDirector director, string name, Animator animator, AnimationClip clip)
        {
            var track = tl.CreateTrack<AnimationTrack>(null, name);
            var tc = track.CreateClip(clip);
            tc.start = 0d;
            tc.displayName = clip.name;
            director.SetGenericBinding(track, animator);
            EditorUtility.SetDirty(clip);
        }

        static void Float(AnimationClip clip, string path, System.Type type, string prop, params (float t, float v)[] keys)
        {
            var curve = new AnimationCurve(keys.Select(k => new Keyframe(k.t, k.v)).ToArray());
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, type, prop), curve);
        }

        static void Vec(AnimationClip clip, string path, string prop, params (float t, Vector3 v)[] keys)
        {
            Float(clip, path, typeof(Transform), prop + ".x", keys.Select(k => (k.t, k.v.x)).ToArray());
            Float(clip, path, typeof(Transform), prop + ".y", keys.Select(k => (k.t, k.v.y)).ToArray());
            Float(clip, path, typeof(Transform), prop + ".z", keys.Select(k => (k.t, k.v.z)).ToArray());
        }

        static void ColorCurve(AnimationClip clip, string path, params (float t, Color c)[] keys)
        {
            Float(clip, path, typeof(MeshRenderer), "material._BaseColor.r", keys.Select(k => (k.t, k.c.r)).ToArray());
            Float(clip, path, typeof(MeshRenderer), "material._BaseColor.g", keys.Select(k => (k.t, k.c.g)).ToArray());
            Float(clip, path, typeof(MeshRenderer), "material._BaseColor.b", keys.Select(k => (k.t, k.c.b)).ToArray());
            Float(clip, path, typeof(MeshRenderer), "material._BaseColor.a", keys.Select(k => (k.t, 1f)).ToArray());
        }

        /// <summary>Pulinhos de A até B (posição com arco em cada pulo + squash no pouso).</summary>
        static void Hops(AnimationClip clip, string path, Vector3 a, Vector3 b, float t0, float t1, int hops, float height)
        {
            var pos = new List<(float, Vector3)> { (0f, a), (t0, a) };
            float step = (t1 - t0) / hops;
            for (int i = 0; i < hops; i++)
            {
                float s = t0 + i * step;
                Vector3 p0 = Vector3.Lerp(a, b, i / (float)hops), p1 = Vector3.Lerp(a, b, (i + 1) / (float)hops);
                pos.Add((s + step * 0.5f, (p0 + p1) * 0.5f + Vector3.up * height));
                pos.Add((s + step, p1));
            }
            Vec(clip, path, "m_LocalPosition", pos.ToArray());
        }
    }
}

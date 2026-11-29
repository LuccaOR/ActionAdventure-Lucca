using System.Collections.Generic;
using System.Text;
using SlimeHunter.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace SlimeHunter.Player
{
    /// <summary>
    /// Interface só DIEGÉTICA e ESPACIAL (requisito do trabalho): nada é desenhado na tela.
    ///  Diegética (no próprio slime, filha da câmera):
    ///   • Núcleos de gosma no canto da visão: tamanho (barras), vidas (núcleos vermelhos), dash (núcleo roxo)
    ///     e as chaves carregadas (gemas boiando dentro do corpo).
    ///   • Bola de gosma crescendo na boca durante o tiro carregado.
    ///   • "Pálpebra" de gosma: o fade de portal/teletransporte e o escurecer do Game Over.
    ///  Espacial (objetos no mundo):
    ///   • Mira: gotinha que pousa onde o jogador mira (verde quando dá para absorver).
    ///   • Prompts ([E] absorver, [F] encaixar...) e barra de absorção em cima da poça/mecanismo.
    ///   • Balão de pensamento flutuando à frente (dicas de puzzle, "perdeu uma vida", "clique para jogar").
    ///   • Nome da área em letras grandes no ar, barra de vida flutuando sobre o chefe, GAME OVER no mundo.
    /// A API estática (ShowHint, ShowAreaTitle, Fade, SetBoss) é a mesma de antes.
    /// </summary>
    public class PlayerHUD : MonoBehaviour
    {
        [SerializeField] bool showHud = true;

        [Header("Materiais (Slime Hunter > HUD > Aplicar HUD no Player)")]
        [Tooltip("Gosma translúcida do corpo.")]
        [SerializeField] Material gooMaterial;
        [Tooltip("Lit com emissão: núcleos, gemas, mira, barras.")]
        [SerializeField] Material glowMaterial;
        [Tooltip("Unlit transparente: pálpebra e fundo dos balões.")]
        [SerializeField] Material shadeMaterial;

        [Header("Layout do corpo (metros, na frente da câmera)")]
        [SerializeField] Vector3 bodyAnchor = new Vector3(-0.6f, -0.39f, 0.62f);
        [SerializeField] Vector3 keysAnchor = new Vector3(0.56f, -0.39f, 0.62f);
        [SerializeField] float coreSpacing = 0.075f;

        PlayerSize size;
        PlayerMotor motor;
        PlayerShooter shooter;
        PlayerAbsorb absorb;
        PlayerInteractor interactor;
        PlayerInventory inventory;
        PlayerController controller;
        PlayerLook look;
        Camera cam;
        Font font;
        Material fontMaterial;

        // ---------- Estado estático (API usada pelo resto do jogo) ----------

        static string hint;
        static float hintUntil;
        static float fadeStart = float.NegativeInfinity;
        static float fadeDuration = 1f;
        static string areaTitle, areaSubtitle;
        static float areaStart = float.NegativeInfinity, areaDuration = 3f;
        static Health bossHealth;
        static string bossName;

        /// <summary>
        /// Play mode sem recarregar o domínio: estes estáticos sobreviveriam entre sessões
        /// (um fade "do futuro" deixava a tela preta). Zera tudo no início de cada Play.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            hint = null;
            hintUntil = 0f;
            hintPriority = 0;
            fadeStart = float.NegativeInfinity;
            fadeDuration = 1f;
            areaTitle = areaSubtitle = null;
            areaStart = float.NegativeInfinity;
            areaDuration = 3f;
            bossHealth = null;
            bossName = null;
        }

        /// <summary>Nome da área em letras grandes no ar, à frente do jogador.</summary>
        public static void ShowAreaTitle(string title, string subtitle, float seconds = 3f)
        {
            areaTitle = title;
            areaSubtitle = subtitle;
            areaStart = Time.time;
            areaDuration = Mathf.Max(0.5f, seconds);
        }

        /// <summary>Pálpebra de gosma fecha e abre em 'seconds' (portais, teletransporte).</summary>
        public static void Fade(float seconds)
        {
            fadeStart = Time.time;
            fadeDuration = Mathf.Max(0.05f, seconds);
        }

        /// <summary>Dica no balão de pensamento por alguns instantes (puzzles chamam enquanto o jogador está perto).</summary>
        public static void ShowHint(string text, float seconds = 0.25f) => ShowHint(text, seconds, 0);

        /// <param name="priority">Dica de prioridade maior não é coberta pelas menores enquanto durar
        /// (ex.: a fala depois da cutscene não some sob a dica da área do tutorial).</param>
        public static void ShowHint(string text, float seconds, int priority)
        {
            if (Time.time < hintUntil && priority < hintPriority) return;
            hint = text;
            hintUntil = Time.time + seconds;
            hintPriority = priority;
        }

        static int hintPriority;

        /// <summary>Barra de vida flutuando sobre o chefe (null esconde).</summary>
        public static void SetBoss(Health health, string name)
        {
            bossHealth = health;
            bossName = name;
        }

        /// <summary>Para testes: dica visível agora (ou null).</summary>
        public static string CurrentHint => !string.IsNullOrEmpty(hint) && Time.time < hintUntil ? hint : null;
        /// <summary>Para testes: quanto a pálpebra está fechada (0..1).</summary>
        public static float FadeAmount => Time.time < fadeStart ? 0f : Mathf.Clamp01(1f - (Time.time - fadeStart) / fadeDuration);

        static readonly Color SizeColor = new Color(0.45f, 0.85f, 1f);
        static readonly Color GrowColor = new Color(0.35f, 0.95f, 0.5f);
        static readonly Color LifeColor = new Color(1f, 0.3f, 0.4f);
        static readonly Color DashColor = new Color(0.75f, 0.55f, 1f);
        static readonly Color ChargeColor = new Color(1f, 0.8f, 0.25f);
        static readonly Color EmptyColor = new Color(0.18f, 0.2f, 0.24f);
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        // ---------- Objetos ----------

        Transform body;
        Transform[] lips;
        Vector3[] lipScales;
        // Mola do corpo: >0 amassa (pouso/saltinho), <0 estica (pulo/dash); recuo do tiro.
        float bounce, bounceVel, recoil;
        readonly List<Renderer> sizeCores = new List<Renderer>();
        readonly List<Renderer> lifeCores = new List<Renderer>();
        Renderer dashCore;
        Transform keysRoot;
        readonly List<Renderer> keyGems = new List<Renderer>();
        readonly List<string> keyIds = new List<string>();
        Renderer chargeBall;
        Renderer blink;
        Renderer aimDot;

        Transform promptRoot;
        TextMesh promptText;
        Transform promptBarFill;
        GameObject promptBar;

        Transform bubbleRoot;
        TextMesh bubbleText;
        Transform bubblePlate;

        Transform areaRoot;
        TextMesh areaTitleText, areaSubText;

        Transform bossRoot;
        TextMesh bossText;
        Transform bossFill;

        Transform gameOverRoot;

        MaterialPropertyBlock mpb;
        readonly StringBuilder sb = new StringBuilder();
        Vector3 bubblePos;
        bool bubbleVisible;
        int lastLives = -1;
        float lifeLostAt = float.NegativeInfinity;
        float areaPlacedFor = float.NaN;

        public bool ShowHud { get => showHud; set => showHud = value; }

        void Awake()
        {
            size = GetComponent<PlayerSize>();
            motor = GetComponent<PlayerMotor>();
            shooter = GetComponent<PlayerShooter>();
            absorb = GetComponent<PlayerAbsorb>();
            interactor = GetComponent<PlayerInteractor>();
            inventory = GetComponent<PlayerInventory>();
            controller = GetComponent<PlayerController>();
            look = GetComponent<PlayerLook>();
            cam = look != null ? look.Camera : GetComponentInChildren<Camera>();
            mpb = new MaterialPropertyBlock();
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            fontMaterial = font.material;
            EnsureMaterials();
            Build();
        }

        void OnEnable()
        {
            if (motor != null)
            {
                motor.Hopped += OnHop;
                motor.Landed += OnLand;
                motor.Jumped += OnJump;
                motor.Dashed += OnDash;
            }
            if (shooter != null) shooter.Fired += OnFired;
        }

        void OnDisable()
        {
            if (motor != null)
            {
                motor.Hopped -= OnHop;
                motor.Landed -= OnLand;
                motor.Jumped -= OnJump;
                motor.Dashed -= OnDash;
            }
            if (shooter != null) shooter.Fired -= OnFired;
        }

        void OnHop() => bounceVel += 2.5f;
        void OnLand(float speed) => bounceVel += Mathf.Clamp(speed * 0.5f, 1.5f, 9f);
        void OnJump(bool air) => bounceVel -= air ? 4f : 5f;
        void OnDash() => bounceVel -= 6f;
        void OnFired(bool charged) => recoil = charged ? 1.6f : 0.7f;

        /// <summary>Mola do corpo em primeira pessoa (o slime quica, amassa, estica, recua e treme).</summary>
        void AnimateBody(float dt)
        {
            const float k = 140f, damp = 11f;
            bounceVel += (-k * bounce - damp * bounceVel) * dt;
            bounce += bounceVel * dt;
            bounce = Mathf.Clamp(bounce, -0.6f, 0.6f);
            recoil = Mathf.MoveTowards(recoil, 0f, dt * 6f);
            Vector3 shake = Vector3.zero;
            if (shooter != null && shooter.IsCharging)
                shake = new Vector3(Mathf.Sin(Time.time * 53f), Mathf.Sin(Time.time * 61f), 0f) * 0.006f * shooter.Charge01;
            body.localPosition = new Vector3(0f, -bounce * 0.05f, -recoil * 0.035f) + shake;
            if (lips != null)
                for (int i = 0; i < lips.Length; i++)
                    lips[i].localScale = new Vector3(lipScales[i].x * (1f + bounce * 0.3f), lipScales[i].y * (1f - bounce * 0.45f), lipScales[i].z * (1f + bounce * 0.2f));
        }

        /// <summary>Para testes: quanto o corpo está amassado/esticado agora.</summary>
        public float BodyBounce => bounce;

        void OnDestroy()
        {
            // Os objetos do mundo não são filhos do jogador.
            foreach (var t in new[] { promptRoot, bubbleRoot, areaRoot, bossRoot, gameOverRoot, aimDot != null ? aimDot.transform : null })
                if (t != null) Destroy(t.gameObject);
        }

        void EnsureMaterials()
        {
            // Fallback (cena de teste sem os materiais atribuídos).
            if (glowMaterial == null)
            {
                glowMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                glowMaterial.EnableKeyword("_EMISSION");
            }
            if (gooMaterial == null) gooMaterial = glowMaterial;
            if (shadeMaterial == null) shadeMaterial = glowMaterial;
        }

        // ---------- Montagem ----------

        void Build()
        {
            Transform camT = cam.transform;

            body = new GameObject("HUD Corpo (diegetico)").transform;
            body.SetParent(camT, false);

            // Lábio de gosma: o pedaço do próprio corpo que o slime enxerga no canto da visão.
            var lip = Prim(PrimitiveType.Sphere, "Gosma do Corpo", body, bodyAnchor + new Vector3(0.14f, -0.08f, 0.06f), new Vector3(0.52f, 0.13f, 0.24f), gooMaterial);
            lip.transform.localRotation = Quaternion.Euler(0f, 0f, 8f);
            var lip2 = Prim(PrimitiveType.Sphere, "Gosma do Corpo (direita)", body, keysAnchor + new Vector3(-0.05f, -0.08f, 0.06f), new Vector3(0.32f, 0.12f, 0.22f), gooMaterial);
            lip2.transform.localRotation = Quaternion.Euler(0f, 0f, -8f);
            lips = new[] { lip.transform, lip2.transform };
            lipScales = new[] { lip.transform.localScale, lip2.transform.localScale };

            int bars = Mathf.CeilToInt(size != null ? size.Max : 5f);
            for (int i = 0; i < bars; i++)
                sizeCores.Add(Prim(PrimitiveType.Sphere, "Nucleo de Tamanho " + (i + 1), body,
                    bodyAnchor + new Vector3(i * coreSpacing, 0f, 0f), Vector3.one * 0.05f, glowMaterial));

            int lives = controller != null ? controller.MaxLives : 3;
            for (int i = 0; i < lives; i++)
                lifeCores.Add(Prim(PrimitiveType.Sphere, "Nucleo de Vida " + (i + 1), body,
                    bodyAnchor + new Vector3(0.02f + i * 0.055f, 0.065f, 0.01f), Vector3.one * 0.038f, glowMaterial));

            dashCore = Prim(PrimitiveType.Sphere, "Nucleo do Dash", body, bodyAnchor + new Vector3(bars * coreSpacing + 0.03f, 0.02f, 0f), Vector3.one * 0.05f, glowMaterial);

            keysRoot = new GameObject("Chaves no Corpo").transform;
            keysRoot.SetParent(body, false);
            keysRoot.localPosition = keysAnchor;

            Vector3 muzzleLocal = new Vector3(0.18f, -0.15f, 0.5f);
            chargeBall = Prim(PrimitiveType.Sphere, "Bola do Tiro Carregado", body, muzzleLocal, Vector3.one * 0.02f, glowMaterial);

            // Pálpebra: plano escuro logo depois do near clip (só aparece no fade e no Game Over).
            blink = Prim(PrimitiveType.Quad, "Palpebra de Gosma", body, new Vector3(0f, 0f, cam.nearClipPlane + 0.02f), new Vector3(1f, 0.6f, 1f), shadeMaterial);

            // ---- No mundo ----
            aimDot = Prim(PrimitiveType.Sphere, "Mira (gotinha)", null, Vector3.zero, Vector3.one * 0.1f, glowMaterial);

            promptRoot = new GameObject("HUD Prompt (espacial)").transform;
            promptText = Text(promptRoot, Vector3.zero, 48, 0.012f, TextAnchor.LowerCenter);
            promptBar = new GameObject("Barra");
            promptBar.transform.SetParent(promptRoot, false);
            promptBar.transform.localPosition = new Vector3(0f, -0.12f, 0f);
            Prim(PrimitiveType.Cube, "Fundo", promptBar.transform, Vector3.zero, new Vector3(0.6f, 0.07f, 0.02f), shadeMaterial);
            promptBarFill = Prim(PrimitiveType.Cube, "Preenchimento", promptBar.transform, new Vector3(0f, 0f, -0.012f), new Vector3(0.56f, 0.05f, 0.02f), glowMaterial).transform;

            bubbleRoot = new GameObject("HUD Balao de Pensamento (espacial)").transform;
            bubblePlate = Prim(PrimitiveType.Quad, "Fundo", bubbleRoot, new Vector3(0f, 0f, 0.02f), Vector3.one, shadeMaterial).transform;
            bubbleText = Text(bubbleRoot, Vector3.zero, 56, 0.013f, TextAnchor.MiddleCenter);

            areaRoot = new GameObject("HUD Nome da Area (espacial)").transform;
            areaTitleText = Text(areaRoot, Vector3.zero, 96, 0.04f, TextAnchor.MiddleCenter);
            areaSubText = Text(areaRoot, new Vector3(0f, -0.55f, 0f), 56, 0.04f, TextAnchor.MiddleCenter);

            bossRoot = new GameObject("HUD Barra do Chefe (espacial)").transform;
            bossText = Text(bossRoot, new Vector3(0f, 0.3f, 0f), 72, 0.05f, TextAnchor.LowerCenter);
            Prim(PrimitiveType.Cube, "Fundo", bossRoot, Vector3.zero, new Vector3(4.2f, 0.32f, 0.05f), shadeMaterial);
            bossFill = Prim(PrimitiveType.Cube, "Vida", bossRoot, new Vector3(0f, 0f, -0.04f), new Vector3(4f, 0.22f, 0.05f), glowMaterial).transform;

            gameOverRoot = new GameObject("HUD Game Over (espacial)").transform;
            var go1 = Text(gameOverRoot, Vector3.zero, 120, 0.03f, TextAnchor.MiddleCenter);
            go1.text = "GAME OVER"; go1.color = LifeColor;
            var go2 = Text(gameOverRoot, new Vector3(0f, -0.55f, 0f), 56, 0.016f, TextAnchor.MiddleCenter);
            go2.text = "Glunb... (R ou Enter para recomeçar)";
            gameOverRoot.gameObject.SetActive(false);
        }

        Renderer Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }

        TextMesh Text(Transform parent, Vector3 localPos, int fontSize, float charSize, TextAnchor anchor)
        {
            var go = new GameObject("Texto");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var tm = go.AddComponent<TextMesh>();
            tm.font = font;
            tm.fontSize = fontSize;
            tm.characterSize = charSize;
            tm.anchor = anchor;
            tm.alignment = TextAlignment.Center;
            tm.richText = true;
            go.GetComponent<MeshRenderer>().sharedMaterial = fontMaterial;
            return tm;
        }

        // ---------- Atualização ----------

        void LateUpdate()
        {
            if (cam == null) return;
            bool on = showHud && cam.isActiveAndEnabled;
            body.gameObject.SetActive(on);
            aimDot.gameObject.SetActive(on);
            if (!on)
            {
                promptRoot.gameObject.SetActive(false);
                bubbleRoot.gameObject.SetActive(false);
                areaRoot.gameObject.SetActive(false);
                bossRoot.gameObject.SetActive(false);
                gameOverRoot.gameObject.SetActive(false);
                return;
            }

            bool gameOver = controller != null && controller.IsGameOver;
            UpdateBody();
            AnimateBody(Mathf.Min(Time.deltaTime, 0.05f));
            UpdateAim(gameOver);
            UpdatePrompt(gameOver);
            UpdateBubble(gameOver);
            UpdateArea();
            UpdateBoss();
            UpdateGameOver(gameOver);
            UpdateBlink(gameOver);
        }

        void UpdateBody()
        {
            float t = Time.time;
            if (size != null)
            {
                for (int i = 0; i < sizeCores.Count; i++)
                {
                    float fill = Mathf.Clamp01(size.Current - i);
                    Color c = fill <= 0f ? EmptyColor : (i < size.Start ? SizeColor : GrowColor);
                    float wobble = 1f + Mathf.Sin(t * 3f + i) * 0.06f;
                    float s = Mathf.Lerp(0.022f, 0.055f, fill) * wobble;
                    sizeCores[i].transform.localScale = Vector3.one * s;
                    sizeCores[i].transform.localPosition = bodyAnchor + new Vector3(i * coreSpacing, Mathf.Sin(t * 2f + i * 0.8f) * 0.004f, 0f);
                    Paint(sizeCores[i], c, fill > 0f ? 0.9f : 0f);
                }
            }

            if (controller != null)
            {
                if (lastLives >= 0 && controller.Lives < lastLives) lifeLostAt = t;
                lastLives = controller.Lives;
                for (int i = 0; i < lifeCores.Count; i++)
                {
                    bool alive = i < controller.Lives;
                    bool popping = !alive && i == controller.Lives && t - lifeLostAt < 0.5f;
                    float s = alive ? 0.038f * (1f + Mathf.Sin(t * 4f + i) * 0.08f) : popping ? 0.06f * (1f - (t - lifeLostAt) / 0.5f) + 0.012f : 0.014f;
                    lifeCores[i].transform.localScale = Vector3.one * s;
                    Paint(lifeCores[i], alive || popping ? LifeColor : EmptyColor, alive ? 1.1f : popping ? 2f : 0f);
                }
            }

            if (motor != null)
            {
                float ready = motor.DashReady01;
                dashCore.transform.localScale = Vector3.one * Mathf.Lerp(0.02f, 0.05f, ready) * (ready >= 1f ? 1f + Mathf.Sin(t * 6f) * 0.05f : 1f);
                Paint(dashCore, ready >= 1f ? DashColor : Color.Lerp(EmptyColor, DashColor, ready * 0.6f), ready >= 1f ? 1.2f : 0.2f);
            }

            UpdateKeys(t);

            if (shooter != null && shooter.IsCharging)
            {
                bool afford = shooter.CanAffordCharged;
                bool full = shooter.Charge01 >= 1f;
                chargeBall.gameObject.SetActive(true);
                float s = Mathf.Lerp(0.02f, 0.11f, shooter.Charge01) * (full ? 1f + Mathf.Sin(t * 18f) * 0.06f : 1f);
                chargeBall.transform.localScale = Vector3.one * s;
                Paint(chargeBall, !afford ? EmptyColor : full ? GrowColor : ChargeColor, afford ? 1.3f : 0f);
                if (!afford) ShowHint("Blorp... pequeno demais para o tiro carregado", 0.2f);
            }
            else chargeBall.gameObject.SetActive(false);
        }

        void UpdateKeys(float t)
        {
            keyIds.Clear();
            if (inventory != null)
                foreach (var kv in inventory.Items)
                    for (int n = 0; n < kv.Value && keyIds.Count < 8; n++) keyIds.Add(kv.Key);

            while (keyGems.Count < keyIds.Count)
            {
                var g = Prim(PrimitiveType.Cube, "Gema", keysRoot, Vector3.zero, Vector3.one * 0.035f, glowMaterial);
                keyGems.Add(g);
            }
            for (int i = 0; i < keyGems.Count; i++)
            {
                bool show = i < keyIds.Count;
                keyGems[i].gameObject.SetActive(show);
                if (!show) continue;
                var tr = keyGems[i].transform;
                tr.localPosition = new Vector3(-i * 0.065f, 0.01f + Mathf.Sin(t * 2.2f + i) * 0.008f, 0f);
                tr.localRotation = Quaternion.Euler(45f, t * 90f + i * 40f, 45f);
                Paint(keyGems[i], KeyColor(keyIds[i]), 1.2f);
            }
        }

        static Color KeyColor(string id)
        {
            id = id.ToLowerInvariant();
            if (id.Contains("esmeralda")) return new Color(0.25f, 1f, 0.4f);
            if (id.Contains("rubi")) return new Color(1f, 0.25f, 0.3f);
            if (id.Contains("safira")) return new Color(0.3f, 0.5f, 1f);
            return new Color(1f, 0.82f, 0.3f);
        }

        void UpdateAim(bool gameOver)
        {
            bool canAbsorb = absorb != null && absorb.Available != null;
            if (gameOver || Cursor.lockState != CursorLockMode.Locked) { aimDot.gameObject.SetActive(false); return; }
            Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            int mask = ~LayerMask.GetMask("Player");
            float dist = 40f;
            if (Physics.Raycast(ray, out RaycastHit hit, 40f, mask, QueryTriggerInteraction.Ignore)) dist = hit.distance;
            // Um pouco antes da superfície, para não afundar nela.
            Vector3 p = ray.GetPoint(Mathf.Max(0.3f, dist - 0.05f));
            aimDot.transform.position = p;
            aimDot.transform.localScale = Vector3.one * Mathf.Clamp(dist * 0.0075f, 0.008f, 0.3f);
            Paint(aimDot, canAbsorb ? GrowColor : Color.white, canAbsorb ? 1.6f : 0.9f);
        }

        void UpdatePrompt(bool gameOver)
        {
            string text = null;
            Vector3 at = Vector3.zero;
            float bar = -1f;

            if (!gameOver && absorb != null && (absorb.IsAbsorbing || absorb.Available != null))
            {
                var c = absorb.Available as Component;
                if (c != null)
                {
                    at = c.transform.position + Vector3.up * 1.1f;
                    if (absorb.IsAbsorbing) { text = "Glunb... glunb..."; bar = absorb.Progress01; }
                    else text = "[E] Segure para absorver";
                }
            }
            if (text == null && !gameOver && interactor != null)
            {
                string prompt = interactor.CurrentPrompt;
                if (!string.IsNullOrEmpty(prompt))
                {
                    text = prompt;
                    Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
                    float d = Physics.Raycast(ray, out RaycastHit hit, 3.5f, ~LayerMask.GetMask("Player"), QueryTriggerInteraction.Collide) ? hit.distance : 2f;
                    at = ray.GetPoint(Mathf.Max(0.6f, d * 0.8f)) + Vector3.up * 0.25f;
                }
            }

            promptRoot.gameObject.SetActive(text != null);
            if (text == null) return;
            promptRoot.position = at;
            FaceCamera(promptRoot);
            float scale = Mathf.Clamp(Vector3.Distance(cam.transform.position, at) / 2.5f, 0.35f, 1.6f);
            promptRoot.localScale = Vector3.one * scale;
            promptText.text = Wrap(text, 40);
            promptText.color = bar >= 0f ? GrowColor : Color.white;
            promptBar.SetActive(bar >= 0f);
            if (bar >= 0f)
            {
                promptBarFill.localScale = new Vector3(0.56f * bar, 0.05f, 0.02f);
                promptBarFill.localPosition = new Vector3(-0.28f + 0.28f * bar, 0f, -0.012f);
                Paint(promptBarFill.GetComponent<Renderer>(), GrowColor, 1.2f);
            }
        }

        void UpdateBubble(bool gameOver)
        {
            string text = null;
            if (!gameOver)
            {
                if (controller != null && controller.IsRecovering) text = "BLORP! Perdeu uma vida";
                else if (Cursor.lockState != CursorLockMode.Locked) text = "Clique para jogar";
                else text = CurrentHint;
            }

            bool show = !string.IsNullOrEmpty(text);
            bubbleRoot.gameObject.SetActive(show);
            if (!show) { bubbleVisible = false; return; }

            // Fica no mundo, à frente e abaixo do olhar, e segue a câmera com atraso (não grudado na tela).
            Transform ct = cam.transform;
            float scale = transform.lossyScale.y;
            Vector3 flatFwd = Vector3.ProjectOnPlane(ct.forward, Vector3.up);
            if (flatFwd.sqrMagnitude < 0.01f) flatFwd = transform.forward;
            Vector3 target = ct.position + (flatFwd.normalized * 2.4f + Vector3.down * 0.55f) * Mathf.Max(0.6f, scale);
            bubblePos = bubbleVisible ? Vector3.Lerp(bubblePos, target, 1f - Mathf.Exp(-6f * Time.deltaTime)) : target;
            bubbleVisible = true;
            bubbleRoot.position = bubblePos;
            FaceCamera(bubbleRoot);
            bubbleRoot.localScale = Vector3.one * Mathf.Max(0.6f, scale);

            string wrapped = Wrap(text, 46);
            bubbleText.text = wrapped;
            int lines = 1; foreach (char ch in wrapped) if (ch == '\n') lines++;
            int longest = 0, cur = 0;
            foreach (char ch in wrapped) { if (ch == '\n') { longest = Mathf.Max(longest, cur); cur = 0; } else cur++; }
            longest = Mathf.Max(longest, cur);
            bubblePlate.localScale = new Vector3(longest * 0.034f + 0.2f, lines * 0.1f + 0.1f, 1f);
            Paint(bubblePlate.GetComponent<Renderer>(), new Color(0.05f, 0.12f, 0.1f, 0.6f), 0f);
        }

        void UpdateArea()
        {
            float at = (Time.time - areaStart) / areaDuration;
            bool show = !string.IsNullOrEmpty(areaTitle) && at >= 0f && at < 1f;
            areaRoot.gameObject.SetActive(show);
            if (!show) return;
            if (areaPlacedFor != areaStart)
            {
                areaPlacedFor = areaStart;
                Vector3 flatFwd = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
                areaRoot.position = cam.transform.position + flatFwd * 7f + Vector3.up * 2.6f;
            }
            areaRoot.position += Vector3.up * (0.15f * Time.deltaTime); // sobe devagar
            FaceCamera(areaRoot);
            float alpha = Mathf.Clamp01(Mathf.Min(at * 6f, (1f - at) * 4f));
            areaTitleText.text = areaTitle;
            areaSubText.text = areaSubtitle ?? "";
            areaTitleText.color = new Color(0.85f, 1f, 0.7f, alpha);
            areaSubText.color = new Color(1f, 1f, 1f, alpha);
        }

        void UpdateBoss()
        {
            bool show = bossHealth != null && !bossHealth.IsDead && bossHealth.isActiveAndEnabled;
            bossRoot.gameObject.SetActive(show);
            if (!show) return;
            float top = bossHealth.transform.position.y + 1f;
            var r = bossHealth.GetComponentInChildren<Renderer>();
            if (r != null) top = r.bounds.max.y;
            bossRoot.position = new Vector3(bossHealth.transform.position.x, top + 1.2f, bossHealth.transform.position.z);
            FaceCamera(bossRoot);
            // Cresce com a distância para continuar legível do outro lado da arena.
            bossRoot.localScale = Vector3.one * Mathf.Clamp(Vector3.Distance(cam.transform.position, bossRoot.position) / 9f, 1f, 3f);
            float n = bossHealth.Normalized;
            bossFill.localScale = new Vector3(4f * n, 0.22f, 0.05f);
            bossFill.localPosition = new Vector3(-2f + 2f * n, 0f, -0.04f);
            Paint(bossFill.GetComponent<Renderer>(), Color.Lerp(LifeColor, new Color(0.45f, 0.85f, 0.3f), n), 1f);
            bossText.text = bossName;
        }

        void UpdateGameOver(bool gameOver)
        {
            if (gameOver && !gameOverRoot.gameObject.activeSelf)
            {
                Vector3 flatFwd = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
                gameOverRoot.position = cam.transform.position + flatFwd * 4f + Vector3.up * 0.3f;
            }
            gameOverRoot.gameObject.SetActive(gameOver);
            if (gameOver)
            {
                FaceCamera(gameOverRoot);
                gameOverRoot.localScale = Vector3.one * (1f + Mathf.Sin(Time.time * 2f) * 0.03f);
            }
        }

        void UpdateBlink(bool gameOver)
        {
            float a = Mathf.Max(FadeAmount, gameOver ? 0.65f : 0f);
            blink.gameObject.SetActive(a > 0.001f);
            if (a > 0.001f) Paint(blink, new Color(0.02f, 0.06f, 0.03f, Mathf.Min(1f, a)), 0f);
        }

        // ---------- Utilidades ----------

        void FaceCamera(Transform t)
        {
            Vector3 dir = t.position - cam.transform.position;
            if (dir.sqrMagnitude > 0.0001f) t.rotation = Quaternion.LookRotation(dir, Vector3.up);
        }

        void Paint(Renderer r, Color c, float emission)
        {
            if (mpb == null) mpb = new MaterialPropertyBlock(); // recarga de domínio no Play zera campos não serializados
            r.GetPropertyBlock(mpb);
            mpb.SetColor(BaseColorId, c);
            mpb.SetColor(EmissionId, c * emission);
            r.SetPropertyBlock(mpb);
        }

        string Wrap(string text, int max)
        {
            if (text.Length <= max || text.Contains("\n")) return text;
            sb.Clear();
            int line = 0;
            foreach (var word in text.Split(' '))
            {
                if (line > 0 && line + 1 + word.Length > max) { sb.Append('\n'); line = 0; }
                else if (line > 0) { sb.Append(' '); line++; }
                sb.Append(word);
                line += word.Length;
            }
            return sb.ToString();
        }
    }
}

using System.Collections.Generic;
using System.IO;
using System.Linq;
using SlimeHunter.Interaction;
using SlimeHunter.Puzzles;
using SlimeHunter.Save;
using SlimeHunter.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace SlimeHunter.EditorTools
{
    /// <summary>
    /// Fase 7 — cenário vivo:
    ///   • SceneryMotion nas peças que já existem (cristais e runas brilhando, seiva e frutos pulsando, cogumelos
    ///     fazendo squash, vitórias-régias boiando, raízes penduradas balançando, vagalumes flutuando).
    ///   • Decoração low poly espalhada por raycast no chão (mato, flores, arbustos e pedras com malhas geradas aqui),
    ///     sem colisão e longe de puzzles/caminhos — mato, flores e arbustos balançam com o vento do shader toon.
    /// Menu: Slime Hunter > Floresta Final > Construir Cenario Vivo (no "Construir Tudo", antes da atmosfera).
    /// </summary>
    public static class FlorestaFinalCenario
    {
        const string ScenePath = "Assets/_Project/Scenes/floresta final.unity";
        const string RootName = "Cenario Vivo (decoracao)";
        const string MeshDir = "Assets/_Project/Meshes";

        static Mesh rockMesh, bushMesh, tuftMesh, stemMesh, petalMesh;
        static Material grassM, bushM, rockM, stemM;
        static Material[] flowerMs;
        static List<Vector3> keepOut;

        [MenuItem("Slime Hunter/Floresta Final/Construir Cenario Vivo")]
        public static string Build()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) { Debug.LogError("[Slime Hunter] Abra a cena 'floresta final'."); return "cena errada"; }
            foreach (var go in scene.GetRootGameObjects().Where(g => g.name == RootName)) Object.DestroyImmediate(go);
            Meshes();
            Materials();

            int animated = AnimateExisting();
            KeepOutPoints();
            Physics.SyncTransforms();

            var root = new GameObject(RootName).transform;
            int n = 0;
            // Áreas: centro, meia-largura, altura esperada do chão, quantidades (mato, flores, arbustos, pedras).
            n += Scatter(root, "Hub", new Vector3(5f, 0f, -5f), 19f, 0f, 110, 35, 16, 12, 10f, 1);
            n += Scatter(root, "Bosque", new Vector3(-20f, 4f, 62f), 17f, 4f, 140, 25, 26, 14, 0f, 2);
            n += Scatter(root, "Ruinas", new Vector3(17f, 0f, 51f), 9.5f, 0f, 40, 6, 0, 10, 0f, 3);
            n += Scatter(root, "Titulo", FlorestaFinalTitulo.T, 12.5f, FlorestaFinalTitulo.T.y, 70, 45, 6, 4, 9f, 4);
            n += Scatter(root, "Caverna", new Vector3(200f, 0f, 236f), 13f, 0f, 0, 0, 0, 18, 0f, 5);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return $"animados={animated} decoracao={n}";
        }

        // ---------- Animações nas peças existentes ----------

        static int AnimateExisting()
        {
            int count = 0;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
            {
                if (r.transform.root.name == RootName) continue;
                string n = r.name;
                Color baseCol = r.sharedMaterial != null && r.sharedMaterial.HasProperty("_BaseColor") ? r.sharedMaterial.GetColor("_BaseColor") : Color.white;
                bool done = true;
                if (n.StartsWith("Cristal da Caverna")) Motion(r, 0f, 0f, 0.04f, 0f, baseCol * 0.9f);
                else if (n.StartsWith("Seiva")) Motion(r, 0f, 0f, 0.08f, 0f, baseCol * 0.8f);
                else if (n.StartsWith("Fruto")) Motion(r, 0.08f, 0f, 0.05f, 0f, baseCol * 0.7f);
                else if (n.StartsWith("Cogumelo_Chapeu") || (n == "Chapeu" && r.transform.parent != null && r.transform.parent.name.StartsWith("Cogumelo"))) Motion(r, 0f, 0f, 0.06f, 0f, Color.black);
                else if (n.StartsWith("Vitoria-Regia")) Motion(r, 0.03f, 4f, 0f, 0f, Color.black);
                else if (n.StartsWith("Runa")) Motion(r, 0f, 0f, 0f, 0f, baseCol * 0.9f);
                else if (n.StartsWith("Vagalume")) Motion(r, 0.25f, 0f, 0f, 0f, baseCol * 1.2f);
                else if (n.StartsWith("Raiz Pendurada")) Motion(r, 0f, 0f, 0f, 4f, Color.black);
                else done = false;
                if (done) count++;
            }
            return count;
        }

        static void Motion(Renderer r, float bob, float spin, float pulse, float sway, Color glow)
        {
            var go = r.gameObject;
            // Objeto estático é agrupado (static batching) e não pode se mexer.
            GameObjectUtility.SetStaticEditorFlags(go, 0);
            var m = go.GetComponent<SceneryMotion>();
            if (m == null) m = go.AddComponent<SceneryMotion>();
            m.Configure(bob, spin, pulse, sway, glow);
            EditorUtility.SetDirty(m);
        }

        // ---------- Decoração ----------

        static void KeepOutPoints()
        {
            keepOut = new List<Vector3>();
            void Add<T>() where T : Component { foreach (var c in Object.FindObjectsByType<T>(FindObjectsInactive.Include)) keepOut.Add(c.transform.position); }
            Add<WeightPlate>(); Add<Pickup>(); Add<Portal>(); Add<SaveTotem>(); Add<KeyGate>(); Add<ShootableCrystal>();
            Add<MechanismDoor>(); Add<TimedGrate>(); Add<TitleEgg>(); Add<Elevator>(); Add<Checkpoint>();
            var spawn = GameObject.Find(FlorestaFinalTitulo.SpawnName); if (spawn != null) keepOut.Add(spawn.transform.position);
            var tut = GameObject.Find(FlorestaFinalTutorial.SpawnName); if (tut != null) { keepOut.Add(tut.transform.position); keepOut.Add(new Vector3(199.3f, 0f, 241.3f)); keepOut.Add(new Vector3(194.5f, 0f, 241.6f)); }
            var board = GameObject.Find("Placa de Controles"); if (board != null) keepOut.Add(board.transform.position);
            // Bocas de túnel, arcos e passagens: decoração ali esconderia o caminho.
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
                if (t.name.Contains("Tunel") || t.name.Contains("Arco") || t.name.Contains("Passagem") || t.name.Contains("Fenda") || t.name.Contains("Vao"))
                {
                    var r = t.GetComponent<Renderer>();
                    keepOut.Add(r != null ? r.bounds.center : t.position);
                    if (r != null) { keepOut.Add(r.bounds.min); keepOut.Add(r.bounds.max); }
                }
        }

        static readonly string[] BadSurfaces = { "Escada", "Caminho", "Rampa", "Plataforma", "Placa", "Plate", "Ponte", "Elevador", "Pedestal", "Porta", "Laje", "Degrau", "Altar", "Toco", "Tronco", "Raiz", "Estatua", "Portal" };

        static int Scatter(Transform root, string area, Vector3 center, float half, float floorY, int grass, int flowers, int bushes, int rocks, float minFromCenter, int seed)
        {
            var g = new GameObject("Decoracao - " + area).transform;
            g.SetParent(root, false);
            var rng = new System.Random(seed * 1013);
            int placed = 0;
            placed += Place(g, rng, center, half, floorY, grass, 0f, (p, r) => Tuft(g, p, r));
            placed += Place(g, rng, center, half, floorY, flowers, 0f, (p, r) => Flower(g, p, r));
            placed += Place(g, rng, center, half, floorY, bushes, minFromCenter, (p, r) => Bush(g, p, r));
            placed += Place(g, rng, center, half, floorY, rocks, minFromCenter * 0.6f, (p, r) => Rock(g, p, r));
            return placed;
        }

        static int Place(Transform g, System.Random rng, Vector3 center, float half, float floorY, int count, float minFromCenter,
                         System.Action<Vector3, System.Random> make)
        {
            int placed = 0, tries = 0;
            int mask = ~LayerMask.GetMask("Player", "Enemy", "Ignore Raycast");
            while (placed < count && tries < count * 12)
            {
                tries++;
                var p = center + new Vector3(((float)rng.NextDouble() * 2f - 1f) * half, 0f, ((float)rng.NextDouble() * 2f - 1f) * half);
                if (minFromCenter > 0f && new Vector2(p.x - center.x, p.z - center.z).magnitude < minFromCenter) continue;
                if (!Physics.Raycast(new Vector3(p.x, floorY + 3f, p.z), Vector3.down, out var hit, 5f, mask, QueryTriggerInteraction.Ignore)) continue;
                if (hit.normal.y < 0.85f || Mathf.Abs(hit.point.y - floorY) > 0.7f) continue;
                string hn = hit.collider.name;
                var mr = hit.collider.GetComponent<Renderer>();
                string mn = mr != null && mr.sharedMaterial != null ? mr.sharedMaterial.name : "";
                if (BadSurfaces.Any(b => hn.Contains(b) || mn.Contains(b))) continue;
                if (keepOut.Any(k => (k - hit.point).sqrMagnitude < 2.4f * 2.4f)) continue;
                make(hit.point, rng);
                placed++;
            }
            return placed;
        }

        static void Tuft(Transform p, Vector3 at, System.Random r)
        {
            float s = 0.7f + (float)r.NextDouble() * 0.7f;
            Obj(p, "Mato", at, (float)r.NextDouble() * 360f, Vector3.one * s, tuftMesh, grassM, false);
        }

        static void Flower(Transform p, Vector3 at, System.Random r)
        {
            float s = 0.8f + (float)r.NextDouble() * 0.5f;
            var stem = Obj(p, "Flor", at, (float)r.NextDouble() * 360f, Vector3.one * s, stemMesh, stemM, false);
            var head = Obj(stem.transform, "Petalas", at + Vector3.up * 0.36f * s, (float)r.NextDouble() * 360f, Vector3.one, petalMesh, flowerMs[r.Next(flowerMs.Length)], false);
            head.transform.localPosition = new Vector3(0f, 0.36f, 0f);
            head.transform.localScale = Vector3.one;
            var sm = head.AddComponent<SceneryMotion>();
            sm.Configure(0f, 0f, 0f, 6f, Color.black);
        }

        static void Bush(Transform p, Vector3 at, System.Random r)
        {
            float s = 0.6f + (float)r.NextDouble() * 0.6f;
            Obj(p, "Arbusto", at + Vector3.down * 0.1f * s, (float)r.NextDouble() * 360f, new Vector3(s * 1.2f, s * 0.85f, s * 1.1f), bushMesh, bushM, false);
        }

        static void Rock(Transform p, Vector3 at, System.Random r)
        {
            float s = 0.25f + (float)r.NextDouble() * 0.55f;
            var go = Obj(p, "Pedrinha", at + Vector3.down * 0.15f * s, (float)r.NextDouble() * 360f, new Vector3(s * 1.3f, s * 0.8f, s), rockMesh, rockM, true);
            go.transform.rotation *= Quaternion.Euler((float)r.NextDouble() * 20f, 0f, (float)r.NextDouble() * 20f);
        }

        static GameObject Obj(Transform parent, string name, Vector3 pos, float yaw, Vector3 scale, Mesh mesh, Material mat, bool isStatic)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = isStatic ? ShadowCastingMode.On : ShadowCastingMode.Off;
            go.isStatic = isStatic;
            return go;
        }

        // ---------- Materiais ----------

        static void Materials()
        {
            var toon = Shader.Find("SlimeHunter/Toon");
            grassM = ToonMat("M_Deco_Mato", new Color(0.42f, 0.72f, 0.3f), 0.22f, toon);
            bushM = ToonMat("M_Deco_Arbusto", new Color(0.28f, 0.55f, 0.27f), 0.07f, toon);
            stemM = ToonMat("M_Deco_Caule", new Color(0.35f, 0.62f, 0.28f), 0.25f, toon);
            rockM = ToonMat("M_Deco_Pedra", new Color(0.55f, 0.55f, 0.6f), 0f, toon);
            flowerMs = new[]
            {
                ToonMat("M_Deco_FlorRosa", new Color(1f, 0.55f, 0.75f), 0f, toon),
                ToonMat("M_Deco_FlorAmarela", new Color(1f, 0.85f, 0.3f), 0f, toon),
                ToonMat("M_Deco_FlorAzul", new Color(0.5f, 0.65f, 1f), 0f, toon),
                ToonMat("M_Deco_FlorBranca", new Color(0.95f, 0.95f, 0.9f), 0f, toon),
            };
        }

        static Material ToonMat(string name, Color c, float wind, Shader toon)
        {
            string path = $"Assets/_Project/Materials/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(toon); AssetDatabase.CreateAsset(m, path); }
            m.shader = toon;
            m.SetColor("_BaseColor", c);
            m.SetFloat("_WindStrength", wind);
            m.SetFloat("_WindBase", 0f);
            m.SetFloat("_WindHeight", 2.5f);
            m.SetFloat("_RimStrength", 0.15f);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        // ---------- Malhas low poly (geradas e salvas como assets) ----------

        static void Meshes()
        {
            if (!AssetDatabase.IsValidFolder(MeshDir)) AssetDatabase.CreateFolder("Assets/_Project", "Meshes");
            rockMesh = SaveMesh("Deco_Pedra", Blob(1, 0.28f, 11));
            bushMesh = SaveMesh("Deco_Arbusto", Blob(1, 0.18f, 23, 0.55f));
            tuftMesh = SaveMesh("Deco_Mato", Blades(6, 0.45f, 0.07f, 0.12f, 5));
            stemMesh = SaveMesh("Deco_Caule", Blades(1, 0.38f, 0.035f, 0f, 9));
            petalMesh = SaveMesh("Deco_Petalas", Petals(6, 0.11f));
        }

        static Mesh SaveMesh(string name, Mesh m)
        {
            string path = $"{MeshDir}/{name}.asset";
            AssetDatabase.DeleteAsset(path);
            m.name = name;
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        /// <summary>Icosfera "amassada" com faces chapadas (visual low poly). Pivô na base.</summary>
        static Mesh Blob(int subdivisions, float jitter, int seed, float radius = 0.5f)
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var v = new List<Vector3>
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
            };
            var f = new List<int>
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1,
            };
            for (int s = 0; s < subdivisions; s++)
            {
                var cache = new Dictionary<long, int>();
                int Mid(int a, int b)
                {
                    long key = a < b ? ((long)a << 32) + b : ((long)b << 32) + a;
                    if (cache.TryGetValue(key, out int i)) return i;
                    v.Add((v[a] + v[b]) * 0.5f);
                    return cache[key] = v.Count - 1;
                }
                var nf = new List<int>();
                for (int i = 0; i < f.Count; i += 3)
                {
                    int a = f[i], b = f[i + 1], c = f[i + 2];
                    int ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                    nf.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                f = nf;
            }
            var rng = new System.Random(seed);
            for (int i = 0; i < v.Count; i++)
                v[i] = v[i].normalized * radius * (1f + ((float)rng.NextDouble() * 2f - 1f) * jitter) + Vector3.up * radius;
            // Faces chapadas: cada triângulo com vértices próprios.
            var verts = new Vector3[f.Count];
            var tris = new int[f.Count];
            for (int i = 0; i < f.Count; i++) { verts[i] = v[f[i]]; tris[i] = i; }
            var m = new Mesh { vertices = verts, triangles = tris };
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Folhas finas em leque (dos dois lados), pivô na base.</summary>
        static Mesh Blades(int count, float height, float width, float lean, int seed)
        {
            var rng = new System.Random(seed);
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int i = 0; i < count; i++)
            {
                float ang = i * Mathf.PI * 2f / count + (float)rng.NextDouble() * 0.6f;
                var dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                var side = Vector3.Cross(Vector3.up, dir) * width * 0.5f;
                float h = height * (0.7f + (float)rng.NextDouble() * 0.5f);
                Vector3 tip = Vector3.up * h + dir * lean * h;
                int b = verts.Count;
                verts.Add(-side); verts.Add(side); verts.Add(tip);
                tris.AddRange(new[] { b, b + 2, b + 1, b, b + 1, b + 2 }); // frente e verso
            }
            var m = new Mesh { vertices = verts.ToArray(), triangles = tris.ToArray() };
            m.RecalculateNormals();
            var n = m.normals;
            for (int i = 0; i < n.Length; i++) n[i] = Vector3.Lerp(n[i], Vector3.up, 0.6f).normalized; // luz macia de folhagem
            m.normals = n;
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Flor: pétalas em estrela ao redor de um miolo, levemente em pé.</summary>
        static Mesh Petals(int count, float radius)
        {
            var verts = new List<Vector3> { Vector3.up * 0.02f };
            var tris = new List<int>();
            for (int i = 0; i < count; i++)
            {
                float a0 = i * Mathf.PI * 2f / count, a1 = a0 + Mathf.PI / count, a2 = a0 + Mathf.PI * 2f / count;
                int b = verts.Count;
                verts.Add(new Vector3(Mathf.Cos(a0), 0.4f, Mathf.Sin(a0)) * radius * 0.45f);
                verts.Add(new Vector3(Mathf.Cos(a1) * radius, 0.05f, Mathf.Sin(a1) * radius));
                verts.Add(new Vector3(Mathf.Cos(a2), 0.4f, Mathf.Sin(a2)) * radius * 0.45f);
                tris.AddRange(new[] { 0, b + 2, b + 1, 0, b + 1, b, b, b + 1, b + 2 });
                tris.AddRange(new[] { 0, b + 1, b + 2, 0, b, b + 1 });
            }
            var m = new Mesh { vertices = verts.ToArray(), triangles = tris.ToArray() };
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}

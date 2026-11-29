using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using SlimeHunter.Combat;
using SlimeHunter.Core;
using SlimeHunter.Enemies;
using SlimeHunter.Interaction;
using SlimeHunter.Player;
using SlimeHunter.Puzzles;
using SlimeHunter.World;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SlimeHunter.Save
{
    /// <summary>
    /// Save em JSON (Application.persistentDataPath). Grava o jogador (checkpoint do totem, vidas, tamanho, itens)
    /// e o mundo: portas, portais, elevadores, placas, cristais, portão das chaves, grupos de inimigos,
    /// inimigos mortos e itens pegos. Cada objeto da cena é identificado pelo caminho na hierarquia
    /// (nome + índice entre irmãos) — estável enquanto a cena não for reconstruída pelos builders.
    /// O save só é feito nos totens (SaveTotem) e carregado no ovo "Continuar" da área de título.
    /// </summary>
    public static class SaveGame
    {
        public const int Version = 1;

        [Serializable]
        public class Item { public string id; public int count; public string name; }

        [Serializable]
        public class Data
        {
            public int version = Version;
            public string savedAt;
            public string scene;
            public string totem;
            public Vector3 position;
            public Vector3 euler;
            public int lives;
            public float size;
            public List<Item> items = new List<Item>();
            /// <summary>"tipo:caminho" de tudo que mudou de estado (porta aberta, inimigo morto, item pego...).</summary>
            public List<string> done = new List<string>();
            /// <summary>"caminho=0,2" chaves encaixadas por portão.</summary>
            public List<string> gates = new List<string>();
        }

        /// <summary>Nome do arquivo (testes trocam para não apagar o save de verdade).</summary>
        public static string FileName = "slime_slime_hunter_save.json";
        public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);
        public static bool HasSave => File.Exists(FilePath);

        /// <summary>Último totem usado (para o totem acender como "ativo").</summary>
        public static string LastTotem { get; private set; }
        public static event Action<Data> Saved;
        public static event Action<Data> Loaded;

        // Objetos que podem SUMIR durante o jogo (destruídos): registrados no carregamento da cena.
        static readonly Dictionary<string, Health> enemies = new Dictionary<string, Health>();
        static readonly Dictionary<string, Pickup> pickups = new Dictionary<string, Pickup>();
        // Chave de cada objeto calculada UMA vez, no carregamento: o índice entre irmãos muda quando um
        // inimigo vizinho é destruído, e a chave precisa ser a mesma na cena nova do "Continuar".
        static readonly Dictionary<Component, string> keys = new Dictionary<Component, string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            enemies.Clear(); pickups.Clear(); keys.Clear();
            LastTotem = null; Saved = null; Loaded = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Register(); // a primeira cena já carregou antes deste ponto
        }

        static void OnSceneLoaded(Scene s, LoadSceneMode m) => Register();

        /// <summary>Lembra de todos os inimigos e itens permanentes da cena enquanto ainda existem.</summary>
        public static void Register()
        {
            enemies.Clear(); pickups.Clear(); keys.Clear();
            foreach (var h in Object.FindObjectsByType<Health>(FindObjectsInactive.Include))
                if (h.GetComponent<SlimeEnemy>() != null || h.GetComponent<AbsorbableSlime>() != null)
                    enemies[KeyOf(h)] = h;
            foreach (var p in Object.FindObjectsByType<Pickup>(FindObjectsInactive.Include))
                if (p.IsPermanent) pickups[KeyOf(p)] = p;
            foreach (var x in Find<MechanismDoor>()) KeyOf(x);
            foreach (var x in Find<Portal>()) KeyOf(x);
            foreach (var x in Find<Elevator>()) KeyOf(x);
            foreach (var x in Find<WeightPlate>()) KeyOf(x);
            foreach (var x in Find<CrystalSequencePuzzle>()) KeyOf(x);
            foreach (var x in Find<EnemyGroup>()) KeyOf(x);
            foreach (var x in Find<KeyGate>()) KeyOf(x);
            foreach (var x in Find<SaveTotem>()) KeyOf(x);
        }

        /// <summary>Chave guardada no carregamento da cena (ou calculada agora, se o objeto é novo).</summary>
        public static string KeyOf(Component c)
        {
            if (!keys.TryGetValue(c, out var k)) keys[c] = k = Key(c.transform);
            return k;
        }

        // ---------- Gravar ----------

        public static Data Save(PlayerController player, string totemKey)
        {
            var d = Capture(player, totemKey);
            File.WriteAllText(FilePath, JsonUtility.ToJson(d, true));
            LastTotem = totemKey;
            Saved?.Invoke(d);
            return d;
        }

        public static void Delete()
        {
            if (File.Exists(FilePath)) File.Delete(FilePath);
            LastTotem = null;
        }

        static Data Capture(PlayerController player, string totemKey)
        {
            var d = new Data
            {
                savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
                scene = SceneManager.GetActiveScene().name,
                totem = totemKey,
                position = player.CheckpointPosition,
                euler = player.CheckpointRotation.eulerAngles,
                lives = player.Lives,
                size = player.GetComponent<PlayerSize>().Current,
            };
            var inv = player.GetComponent<PlayerInventory>();
            if (inv != null)
                foreach (var kv in inv.Items)
                    d.items.Add(new Item { id = kv.Key, count = kv.Value, name = inv.GetDisplayName(kv.Key) });

            foreach (var x in Find<MechanismDoor>()) if (x.IsOpen) d.done.Add("door:" + KeyOf(x));
            foreach (var x in Find<Portal>()) if (x.IsActive) d.done.Add("portal:" + KeyOf(x));
            foreach (var x in Find<Elevator>()) if (x.IsActive) d.done.Add("elevator:" + KeyOf(x));
            foreach (var x in Find<WeightPlate>()) if (x.IsPressed && x.Latches) d.done.Add("plate:" + KeyOf(x));
            foreach (var x in Find<CrystalSequencePuzzle>()) if (x.IsSolved) d.done.Add("crystals:" + KeyOf(x));
            foreach (var x in Find<EnemyGroup>()) if (x.IsCleared) d.done.Add("group:" + KeyOf(x));
            foreach (var x in Find<KeyGate>())
            {
                if (x.IsOpen) d.done.Add("gate:" + KeyOf(x));
                if (x.InsertedCount > 0) d.gates.Add(KeyOf(x) + "=" + string.Join(",", x.InsertedSlots.OrderBy(i => i)));
            }
            foreach (var kv in enemies)
                if (kv.Value == null || kv.Value.IsDead || !kv.Value.gameObject.activeInHierarchy) d.done.Add("dead:" + kv.Key);
            foreach (var kv in pickups)
                if (kv.Value == null) d.done.Add("picked:" + kv.Key);
            return d;
        }

        // ---------- Carregar ----------

        public static Data Read()
        {
            if (!HasSave) return null;
            try
            {
                var d = JsonUtility.FromJson<Data>(File.ReadAllText(FilePath));
                return d != null && d.version == Version ? d : null;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SaveGame] Save ilegível: " + e.Message);
                return null;
            }
        }

        /// <summary>Aplica o save no mundo e no jogador. Chamar com a cena recém-carregada (estado inicial).</summary>
        public static bool Load(PlayerController player)
        {
            var d = Read();
            if (d == null) return false;
            var done = new HashSet<string>(d.done);
            bool Has(string type, Component c) => done.Contains(type + ":" + KeyOf(c));

            // Mortos/pegos primeiro: os grupos recontam depois.
            foreach (var kv in enemies)
                if (kv.Value != null && done.Contains("dead:" + kv.Key)) Object.Destroy(kv.Value.gameObject);
            foreach (var kv in pickups)
                if (kv.Value != null && done.Contains("picked:" + kv.Key)) Object.Destroy(kv.Value.gameObject);
            // Destroy só vale no fim do quadro: desliga já para os grupos contarem certo.
            foreach (var kv in enemies)
                if (kv.Value != null && done.Contains("dead:" + kv.Key)) kv.Value.gameObject.SetActive(false);

            foreach (var x in Find<MechanismDoor>()) if (Has("door", x)) x.RestoreOpen(true);
            foreach (var x in Find<Portal>()) if (Has("portal", x)) x.RestoreActive(true);
            foreach (var x in Find<Elevator>()) if (Has("elevator", x)) x.RestoreActive(true);
            foreach (var x in Find<WeightPlate>()) if (Has("plate", x)) x.RestorePressed();
            foreach (var x in Find<CrystalSequencePuzzle>()) if (Has("crystals", x)) x.RestoreSolved();
            foreach (var x in Find<EnemyGroup>()) x.RestoreState(Has("group", x));

            var gateSlots = new Dictionary<string, int[]>();
            foreach (var g in d.gates)
            {
                int eq = g.LastIndexOf('=');
                if (eq < 0) continue;
                gateSlots[g.Substring(0, eq)] = g.Substring(eq + 1).Split(',').Where(s => s.Length > 0).Select(int.Parse).ToArray();
            }
            foreach (var x in Find<KeyGate>())
            {
                string k = KeyOf(x);
                x.RestoreState(gateSlots.TryGetValue(k, out var s) ? s : Array.Empty<int>(), done.Contains("gate:" + k));
            }

            // Jogador
            var inv = player.GetComponent<PlayerInventory>();
            if (inv != null) foreach (var it in d.items) inv.Add(it.id, it.count, it.name);
            player.RestoreLives(d.lives);
            player.GetComponent<PlayerSize>().RestoreSize(d.size);
            var rot = Quaternion.Euler(d.euler);
            player.SetCheckpoint(d.position, rot);
            player.GetComponent<PlayerMotor>().Teleport(d.position, rot);

            LastTotem = d.totem;
            Loaded?.Invoke(d);
            return true;
        }

        // ---------- Utilidades ----------

        static T[] Find<T>() where T : Object => Object.FindObjectsByType<T>(FindObjectsInactive.Include);

        /// <summary>Caminho estável na hierarquia: "Raiz[0]/Filho[3]/Neto[1]".</summary>
        public static string Key(Transform t)
        {
            var sb = new StringBuilder();
            for (var c = t; c != null; c = c.parent)
            {
                int index = c.parent != null ? c.GetSiblingIndex() : RootIndex(c);
                sb.Insert(0, "/" + c.name + "[" + index + "]");
            }
            return sb.ToString(1, sb.Length - 1);
        }

        static int RootIndex(Transform t)
        {
            var roots = t.gameObject.scene.GetRootGameObjects();
            return Array.IndexOf(roots, t.gameObject);
        }
    }
}

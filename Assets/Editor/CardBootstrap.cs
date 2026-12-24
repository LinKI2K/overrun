#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Overrun.EditorTools
{
    /// <summary>
    /// P2 一次性装配：生成 12 张补给卡 + 卡池 + 三波次表，并在场景里挂好 WaveDirector。
    /// 菜单：Tools/Overrun/Bootstrap Cards
    /// </summary>
    public static class CardBootstrap
    {
        const string CardDir = "Assets/Configs/Cards";
        const string PoolPath = "Assets/Configs/CardPool_Core.asset";
        const string TablePath = "Assets/Configs/WaveTable_Standard.asset";

        struct Seed
        {
            public string id, title, desc;
            public CardRarity rarity;
            public float dmg, rate, range, move, heal, weight;

            public Seed(string id, string title, string desc, CardRarity rarity,
                        float dmg, float rate, float range, float move, float heal, float weight)
            {
                this.id = id; this.title = title; this.desc = desc; this.rarity = rarity;
                this.dmg = dmg; this.rate = rate; this.range = range; this.move = move;
                this.heal = heal; this.weight = weight;
            }
        }

        static readonly Seed[] Seeds =
        {
            // C：小幅增益，保底有得选
            new Seed("c_swift",  "疾行", "移动速度 +12%",            CardRarity.C, 1f,    1f,    1f,    1.12f, 0f,  1f),
            new Seed("c_supply", "补给", "立即回复 25% 最大生命",     CardRarity.C, 1f,    1f,    1f,    1f,    0.25f, 1f),
            new Seed("c_chip",   "磨刀", "伤害 +10%",               CardRarity.C, 1.10f, 1f,    1f,    1f,    0f,  1f),

            // B：标准增益
            new Seed("b_lethal", "致命", "伤害 +25%",               CardRarity.B, 1.25f, 1f,    1f,    1f,    0f,  1f),
            new Seed("b_rapid",  "连发", "射速 +20%",               CardRarity.B, 1f,    1.20f, 1f,    1f,    0f,  1f),
            new Seed("b_scope",  "远望", "射程 +20%",               CardRarity.B, 1f,    1f,    1.20f, 1f,    0f,  1f),

            // A：带取舍
            new Seed("a_precise", "精准", "伤害 +15%，射程 +15%",    CardRarity.A, 1.15f, 1f,    1.15f, 1f,    0f,  1f),
            new Seed("a_dash",    "疾走", "移速 +15%，回复 15% 生命", CardRarity.A, 1f,    1f,    1f,    1.15f, 0.15f, 1f),
            new Seed("a_pierce",  "穿甲", "伤害 +35%，射速 −10%",    CardRarity.A, 1.35f, 0.90f, 1f,    1f,    0f,  1f),

            // S：强力但明确付代价
            new Seed("s_hammer", "重锤", "伤害 +60%，移速 −10%",     CardRarity.S, 1.60f, 1f,    1f,    0.90f, 0f,  1f),
            new Seed("s_storm",  "暴雨", "射速 +35%，射程 −10%",     CardRarity.S, 1f,    1.35f, 0.90f, 1f,    0f,  1f),
            new Seed("s_hunt",   "猎杀", "射程 +40%，伤害 +20%",     CardRarity.S, 1.20f, 1f,    1.40f, 1f,    0f,  1f),
        };

        [MenuItem("Tools/Overrun/Bootstrap Cards")]
        public static void Run()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Configs")) AssetDatabase.CreateFolder("Assets", "Configs");
            if (!AssetDatabase.IsValidFolder(CardDir)) AssetDatabase.CreateFolder("Assets/Configs", "Cards");

            var cards = new CardConfig[Seeds.Length];
            for (int i = 0; i < Seeds.Length; i++)
            {
                var s = Seeds[i];
                string path = CardDir + "/" + s.id + ".asset";
                var card = AssetDatabase.LoadAssetAtPath<CardConfig>(path);
                if (card == null)
                {
                    card = ScriptableObject.CreateInstance<CardConfig>();
                    AssetDatabase.CreateAsset(card, path);
                }

                card.id = s.id;
                card.title = s.title;
                card.description = s.desc;
                card.rarity = s.rarity;
                card.damageMul = s.dmg;
                card.fireRateMul = s.rate;
                card.rangeMul = s.range;
                card.moveSpeedMul = s.move;
                card.healPercent = s.heal;
                card.weight = s.weight;
                EditorUtility.SetDirty(card);
                cards[i] = card;
            }

            var pool = AssetDatabase.LoadAssetAtPath<CardPool>(PoolPath);
            if (pool == null)
            {
                pool = ScriptableObject.CreateInstance<CardPool>();
                AssetDatabase.CreateAsset(pool, PoolPath);
            }
            pool.cards = cards;
            EditorUtility.SetDirty(pool);

            var table = AssetDatabase.LoadAssetAtPath<WaveTable>(TablePath);
            if (table == null)
            {
                table = ScriptableObject.CreateInstance<WaveTable>();
                AssetDatabase.CreateAsset(table, TablePath);
            }
            var basicConfig = AssetDatabase.LoadAssetAtPath<EnemyConfig>("Assets/Configs/Enemy_Basic.asset");
            var basicPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemy.prefab");
            WaveEntry[] BasicEntries(int count)
            {
                return new[] { new WaveEntry { config = basicConfig, prefab = basicPrefab, count = count } };
            }

            table.waves = new[]
            {
                new WaveDefinition { waveIndex = 1, duration = 30f, entries = BasicEntries(40),
                    endWhenArenaEmpty = true, emptyGrace = 0.6f,
                    baseInterval = 0.55f, minInterval = 0.10f, spawnRadius = 11f,
                    batchStepSeconds = 25f, intervalDecayPerSecond = 0.008f,
                    enemyHpMul = 1f, enemySpeedMul = 1f },
                new WaveDefinition { waveIndex = 2, duration = 30f, entries = BasicEntries(70),
                    endWhenArenaEmpty = true, emptyGrace = 0.6f,
                    baseInterval = 0.42f, minInterval = 0.08f, spawnRadius = 11f,
                    batchStepSeconds = 20f, intervalDecayPerSecond = 0.010f,
                    enemyHpMul = 1.8f, enemySpeedMul = 1.05f },
                new WaveDefinition { waveIndex = 3, duration = 30f, entries = BasicEntries(100),
                    endWhenArenaEmpty = true, emptyGrace = 0.6f,
                    baseInterval = 0.32f, minInterval = 0.06f, spawnRadius = 12f,
                    batchStepSeconds = 15f, intervalDecayPerSecond = 0.012f,
                    enemyHpMul = 3f, enemySpeedMul = 1.1f },
            };
            EditorUtility.SetDirty(table);

            // 场景：挂 WaveDirector 并接线
            var go = GameObject.Find("WaveDirector");
            if (go == null) go = new GameObject("WaveDirector");
            var director = go.GetComponent<WaveDirector>();
            if (director == null) director = go.AddComponent<WaveDirector>();

            var gm = Object.FindObjectOfType<GameManager>();
            if (gm != null)
            {
                var soGm = new SerializedObject(gm);
                soGm.FindProperty("waveDirector").objectReferenceValue = director;
                soGm.ApplyModifiedPropertiesWithoutUndo();
            }

            var so = new SerializedObject(director);
            so.FindProperty("waveTable").objectReferenceValue = table;
            so.FindProperty("cardPool").objectReferenceValue = pool;
            so.FindProperty("player").objectReferenceValue = Object.FindObjectOfType<PlayerController>();
            so.FindProperty("weapon").objectReferenceValue = Object.FindObjectOfType<AutoWeapon>();
            so.FindProperty("spawner").objectReferenceValue = Object.FindObjectOfType<EnemySpawner>();
            so.ApplyModifiedPropertiesWithoutUndo();

            AssetDatabase.SaveAssets();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();

            Debug.Log("[Overrun] 卡与波次已装配：12 张卡 / 3 波 / WaveDirector 已接线");
        }
    }
}
#endif

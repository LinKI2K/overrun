#if UNITY_EDITOR
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Overrun.EditorTools
{
    /// <summary>
    /// P1 配置抽离：创建 ScriptableObject 配置资产并接到预制体与场景对象上。
    /// 菜单：Tools/Overrun/Bootstrap Configs（只需跑一次）
    /// </summary>
    public static class ConfigBootstrap
    {
        const string Dir = "Assets/Configs";
        const string EnemyPath = Dir + "/Enemy_Basic.asset";
        const string WeaponPath = Dir + "/Weapon_Basic.asset";
        const string WavePath = Dir + "/Wave_Default.asset";

        [MenuItem("Tools/Overrun/Bootstrap Configs")]
        public static void Run()
        {
            if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets", "Configs");

            var enemy = LoadOrCreate<EnemyConfig>(EnemyPath);
            var weapon = LoadOrCreate<WeaponConfig>(WeaponPath);
            var wave = LoadOrCreate<WaveConfig>(WavePath);

            // 预制体上的 Enemy
            var prefabPath = "Assets/Prefabs/Enemy.prefab";
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            var enemyComp = root.GetComponent<Enemy>();
            if (enemyComp != null)
            {
                var so = new SerializedObject(enemyComp);
                so.FindProperty("config").objectReferenceValue = enemy;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);

            // 场景里的武器与刷怪器
            var weaponComp = Object.FindObjectOfType<AutoWeapon>();
            if (weaponComp != null)
            {
                var so = new SerializedObject(weaponComp);
                so.FindProperty("config").objectReferenceValue = weapon;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            var spawnerComp = Object.FindObjectOfType<EnemySpawner>();
            if (spawnerComp != null)
            {
                var so = new SerializedObject(spawnerComp);
                so.FindProperty("config").objectReferenceValue = wave;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            AssetDatabase.SaveAssets();
            EditorUtility.SetDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()[0]);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();

            Debug.Log("[Overrun] 配置已创建并接好：" + EnemyPath + " / " + WeaponPath + " / " + WavePath);
        }

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        [MenuItem("Tools/Overrun/Validate Configs")]
        public static void Validate()
        {
            var sb = new StringBuilder();
            int problems = 0;

            var enemy = AssetDatabase.LoadAssetAtPath<EnemyConfig>(EnemyPath);
            problems += Check(sb, "Enemy", enemy != null, "资产缺失");
            if (enemy != null)
            {
                problems += Check(sb, "Enemy.speed", enemy.speed > 0f, "必须 > 0");
                problems += Check(sb, "Enemy.maxHp", enemy.maxHp > 0f, "必须 > 0");
                problems += Check(sb, "Enemy.touchDps", enemy.touchDps >= 0f, "不能为负");
                problems += Check(sb, "Enemy.separationRadius", enemy.separationRadius > 0f, "必须 > 0（空间哈希的格子边长）");
            }

            var weapon = AssetDatabase.LoadAssetAtPath<WeaponConfig>(WeaponPath);
            problems += Check(sb, "Weapon", weapon != null, "资产缺失");
            if (weapon != null)
            {
                problems += Check(sb, "Weapon.interval", weapon.interval > 0.01f, "过小会导致每帧开火");
                problems += Check(sb, "Weapon.range", weapon.range > 0f, "必须 > 0");
                problems += Check(sb, "Weapon.bulletSpeed", weapon.bulletSpeed > 0f, "必须 > 0");
            }

            var wave = AssetDatabase.LoadAssetAtPath<WaveConfig>(WavePath);
            problems += Check(sb, "Wave", wave != null, "资产缺失");
            if (wave != null)
            {
                problems += Check(sb, "Wave.baseInterval", wave.baseInterval > 0f, "必须 > 0");
                problems += Check(sb, "Wave.minInterval", wave.minInterval > 0f, "必须 > 0");
                problems += Check(sb, "Wave.minInterval < base", wave.minInterval <= wave.baseInterval, "下限不能大于起始值");
                problems += Check(sb, "Wave.spawnRadius", wave.spawnRadius > 0f, "必须 > 0");
                problems += Check(sb, "Wave.batchStepSeconds", wave.batchStepSeconds > 0f, "必须 > 0，否则除零");
            }

            string report = problems == 0
                ? "[Overrun] 配置校验通过，无问题。"
                : "[Overrun] 配置校验发现 " + problems + " 处问题：\n" + sb;
            Debug.Log(report);
        }

        static int Check(StringBuilder sb, string name, bool ok, string message)
        {
            if (ok) return 0;
            sb.AppendLine("  - " + name + "：" + message);
            return 1;
        }
    }
}
#endif

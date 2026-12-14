#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Overrun.EditorTools
{
    /// <summary>
    /// 工程初始化与场景搭建。只做一次性装配，运行时不依赖这里的代码。
    /// 编辑器内：Tools/Overrun/Rebuild Scene
    /// 命令行：-executeMethod Overrun.EditorTools.ProjectSetup.Run
    /// </summary>
    public static class ProjectSetup
    {
        const string SpritePath = "Assets/Art/Placeholders/square.png";
        const string EnemyPrefabPath = "Assets/Prefabs/Enemy.prefab";
        const string BulletPrefabPath = "Assets/Prefabs/Bullet.prefab";
        const string ScenePath = "Assets/Scenes/Main.unity";

        [MenuItem("Tools/Overrun/Rebuild Scene")]
        public static void BuildScene()
        {
            var sprite = EnsureSquareSprite();

            var enemyPrefab = EnsurePrefab(EnemyPrefabPath, "Enemy", sprite,
                new Color(0.92f, 0.35f, 0.35f), 6, 0.55f, typeof(Enemy));

            var bulletPrefab = EnsurePrefab(BulletPrefabPath, "Bullet", sprite,
                new Color(1f, 0.87f, 0.45f), 8, 0.18f, typeof(Bullet));

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 相机
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 9f;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.07f, 0.08f, 0.10f);

            // 玩家
            var playerGo = new GameObject("Player");
            var psr = playerGo.AddComponent<SpriteRenderer>();
            psr.sprite = sprite;
            psr.color = new Color(0.35f, 0.85f, 0.95f);
            psr.sortingOrder = 10;
            playerGo.transform.localScale = new Vector3(0.7f, 0.7f, 1f);
            var player = playerGo.AddComponent<PlayerController>();
            var weapon = playerGo.AddComponent<AutoWeapon>();

            var muzzle = new GameObject("Muzzle");
            muzzle.transform.SetParent(playerGo.transform, false);
            muzzle.transform.localPosition = new Vector3(0.5f, 0f, 0f);

            // 刷怪器
            var spawnerGo = new GameObject("EnemySpawner");
            var spawner = spawnerGo.AddComponent<EnemySpawner>();
            var enemiesRoot = new GameObject("Enemies");
            enemiesRoot.transform.SetParent(spawnerGo.transform, false);

            // 管理器
            var gmGo = new GameObject("GameManager");
            var gm = gmGo.AddComponent<GameManager>();

            // HUD
            var hudGo = new GameObject("HUD");
            hudGo.AddComponent<HUD>();
            hudGo.AddComponent<DebugStress>();

            // 接线
            var soWeapon = new SerializedObject(weapon);
            soWeapon.FindProperty("bulletPrefab").objectReferenceValue = bulletPrefab;
            soWeapon.FindProperty("muzzle").objectReferenceValue = muzzle.transform;
            soWeapon.ApplyModifiedPropertiesWithoutUndo();

            var soSpawner = new SerializedObject(spawner);
            soSpawner.FindProperty("enemyPrefab").objectReferenceValue = enemyPrefab;
            soSpawner.FindProperty("spawnRoot").objectReferenceValue = enemiesRoot.transform;
            soSpawner.ApplyModifiedPropertiesWithoutUndo();

            var soGm = new SerializedObject(gm);
            soGm.FindProperty("player").objectReferenceValue = player;
            soGm.FindProperty("weapon").objectReferenceValue = weapon;
            soGm.FindProperty("spawner").objectReferenceValue = spawner;
            soGm.ApplyModifiedPropertiesWithoutUndo();

            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
                AssetDatabase.CreateFolder("Assets", "Scenes");

            EditorSceneManager.SaveScene(scene, ScenePath);

            if (System.IO.File.Exists(StartSceneBootstrap.StartScenePath))
            {
                EditorBuildSettings.scenes = new[]
                {
                    new EditorBuildSettingsScene(StartSceneBootstrap.StartScenePath, true),
                    new EditorBuildSettingsScene(ScenePath, true)
                };
            }
            else
            {
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[Overrun] 场景已重建：" + ScenePath);
        }

        public static void Run()
        {
            PlayerSettings.companyName = "Link";
            PlayerSettings.productName = "潮涌 Overrun";
            PlayerSettings.colorSpace = ColorSpace.Linear;

            // 关掉垂直同步，否则帧时被显示器刷新率钉死，测不出真实开销
            QualitySettings.vSyncCount = 0;

            // 必须开，否则 Unity 窗口失焦时播放循环直接停住（性能测试会全线失真）
            PlayerSettings.runInBackground = true;

            StartSceneBootstrap.Run();
            BuildScene();
        }

        static Sprite EnsureSquareSprite()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Art"))
                AssetDatabase.CreateFolder("Assets", "Art");
            if (!AssetDatabase.IsValidFolder("Assets/Art/Placeholders"))
                AssetDatabase.CreateFolder("Assets/Art", "Placeholders");

            if (!File.Exists(SpritePath))
            {
                var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
                var px = new Color32[256];
                for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
                tex.SetPixels32(px);
                tex.Apply();
                File.WriteAllBytes(SpritePath, tex.EncodeToPNG());
                AssetDatabase.ImportAsset(SpritePath, ImportAssetOptions.ForceUpdate);

                var importer = (TextureImporter)AssetImporter.GetAtPath(SpritePath);
                importer.textureType = TextureImporterType.Sprite;
                importer.spritePixelsPerUnit = 16f;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
        }

        static GameObject EnsurePrefab(string path, string name, Sprite sprite, Color color, int order, float scale, System.Type componentType)
        {
            if (File.Exists(path)) return AssetDatabase.LoadAssetAtPath<GameObject>(path);

            if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
                AssetDatabase.CreateFolder("Assets", "Prefabs");

            var tmp = new GameObject(name);
            var sr = tmp.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            tmp.transform.localScale = new Vector3(scale, scale, 1f);
            tmp.AddComponent(componentType);

            var prefab = PrefabUtility.SaveAsPrefabAsset(tmp, path);
            Object.DestroyImmediate(tmp);
            return prefab;
        }
    }
}
#endif

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Overrun.EditorTools
{
    /// <summary>
    /// 重建 UGUI 开始场景。所有界面内容都作为 Canvas 子对象保存进场景，
    /// 运行时不通过 OnGUI 或代码绘制界面。
    /// 菜单：Tools/Overrun/Bootstrap Start Scene
    /// </summary>
    public static class StartSceneBootstrap
    {
        public const string StartScenePath = "Assets/Scenes/StartScene.unity";
        const string MainScenePath = "Assets/Scenes/Main.unity";

        static readonly Color BackgroundColor = new Color(0.055f, 0.063f, 0.078f);
        static readonly Color TitleColor = new Color(0.55f, 0.88f, 0.95f);
        static readonly Color SubtitleColor = new Color(0.78f, 0.82f, 0.86f);
        static readonly Color ButtonColor = new Color(0.16f, 0.42f, 0.51f);
        static readonly Color ButtonHighlight = new Color(0.22f, 0.55f, 0.65f);

        [MenuItem("Tools/Overrun/Bootstrap Start Scene")]
        public static void Run()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
                AssetDatabase.CreateFolder("Assets", "Scenes");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateCamera();
            CreateEventSystem();

            var canvas = CreateCanvas();
            var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Placeholders/LegacyRuntime.ttf");
            if (font == null)
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            CreateBackground(canvas.transform);

            var content = CreateEmptyRect("Content", canvas.transform);
            content.anchorMin = content.anchorMax = new Vector2(0.5f, 0.5f);
            content.sizeDelta = new Vector2(1000f, 620f);

            CreateText("Title", content, "潮涌  OVERRUN", 52, FontStyle.Bold,
                TitleColor, new Vector2(0f, 235f), new Vector2(1000f, 86f), font);
            CreateText("Subtitle", content, "2D 弹幕生存 · 性能工程原型", 22, FontStyle.Normal,
                SubtitleColor, new Vector2(0f, 168f), new Vector2(900f, 40f), font);

            var menuGo = new GameObject("StartMenu", typeof(RectTransform));
            menuGo.transform.SetParent(content, false);
            var menu = menuGo.AddComponent<StartMenu>();

            var button = CreateButton("StartButton", content, "开始游戏", font,
                new Vector2(0f, 42f), new Vector2(320f, 66f));

            var menuSo = new SerializedObject(menu);
            menuSo.FindProperty("startButton").objectReferenceValue = button;
            menuSo.ApplyModifiedPropertiesWithoutUndo();

            CreateText("ModeHint", content, "三波生存  ·  自动攻击  ·  每波开始前选择一张补给卡", 18,
                FontStyle.Normal, SubtitleColor, new Vector2(0f, -78f), new Vector2(940f, 36f), font);

            var controls = CreateText("ControlsHint", canvas.transform,
                "WASD 移动  ·  数字键 1 / 2 / 3 选卡  ·  死亡后 R 从第一波重开  ·  通关后 R 返回",
                16, FontStyle.Normal, SubtitleColor, Vector2.zero, new Vector2(1200f, 32f), font);
            controls.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            controls.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            controls.rectTransform.pivot = new Vector2(0.5f, 0f);
            controls.rectTransform.anchoredPosition = new Vector2(0f, 34f);

            EditorSceneManager.SaveScene(scene, StartScenePath);

            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(StartScenePath, true)
            };
            if (System.IO.File.Exists(MainScenePath))
                scenes.Add(new EditorBuildSettingsScene(MainScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();

            AssetDatabase.SaveAssets();
            Debug.Log("[Overrun] UGUI 开始场景已重建：" + StartScenePath);
        }

        static void CreateCamera()
        {
            var cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 9f;
            camera.transform.position = new Vector3(0f, 0f, -10f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = BackgroundColor;
        }

        static void CreateEventSystem()
        {
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<StandaloneInputModule>();
        }

        static Canvas CreateCanvas()
        {
            var go = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        static void CreateBackground(Transform parent)
        {
            var image = CreateImage("Background", parent, BackgroundColor);
            var rect = image.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        static Button CreateButton(string name, Transform parent, string label, Font font,
            Vector2 position, Vector2 size)
        {
            var image = CreateImage(name, parent, ButtonColor);
            image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            image.rectTransform.sizeDelta = size;
            image.rectTransform.anchoredPosition = position;

            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = ButtonHighlight;
            colors.selectedColor = ButtonHighlight;
            colors.pressedColor = ButtonColor * 0.8f;
            button.colors = colors;

            var text = CreateText("Text", image.transform, label, 24, FontStyle.Bold,
                Color.white, Vector2.zero, size, font);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = Vector2.zero;
            text.rectTransform.offsetMax = Vector2.zero;
            return button;
        }

        static Image CreateImage(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        static Text CreateText(string name, Transform parent, string value, int fontSize,
            FontStyle fontStyle, Color color, Vector2 position, Vector2 size, Font font)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.text = value;
            text.font = font;
            text.fontSize = fontSize;
            text.fontStyle = fontStyle;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            text.rectTransform.anchorMin = text.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            text.rectTransform.sizeDelta = size;
            text.rectTransform.anchoredPosition = position;
            return text;
        }

        static RectTransform CreateEmptyRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }
    }
}
#endif

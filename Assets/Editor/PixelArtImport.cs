#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using System.IO;
using System.Linq;
using System.Text;

namespace Overrun.EditorTools
{
    /// <summary>
    /// 像素美术落地一次性工具：
    /// 1) Assets/Art/Pixel 下 PNG 统一导入设置（Sprite / Point / 无压缩 / PPU 96，Player 用旧表 PPU）
    /// 2) leon 序列帧按 96×96 网格切片（Grid By Cell Size）
    /// 3) 生成 LeonIdle(120ms/帧) / LeonWalkShoot(100ms/帧) 动画与 Leon 控制器（IsMoving），挂到 Player/Visual
    /// 4) 把 CardConfig.icon 从旧图标重指向新像素图标
    /// 菜单：Tools/Overrun/Apply Pixel Art
    /// </summary>
    public static class PixelArtImport
    {
        const string IconsDir = "Assets/Art/Pixel/Icons";
        const string UIDir = "Assets/Art/Pixel/UI";
        const string PlayerDir = "Assets/Art/Pixel/Player";
        const string AnimsDir = "Assets/Art/Pixel/Player/Anims";
        const string CtrlPath = "Assets/Art/Pixel/Player/Leon.controller";

        [MenuItem("Tools/Overrun/Apply Pixel Art")]
        public static string Run()
        {
            var sb = new StringBuilder();
            AssetDatabase.Refresh();

            // ---- 1. 导入设置 ----
            float ppu = 96f;
            var oldImp = AssetImporter.GetAtPath("Assets/Art/leon_idle_30f_sheet_96.png") as TextureImporter;
            if (oldImp != null) ppu = oldImp.spritePixelsPerUnit;
            sb.AppendLine("player sheet PPU = " + ppu);

            foreach (var dir in new[] { IconsDir, UIDir, PlayerDir })
            {
                if (!AssetDatabase.IsValidFolder(dir)) { sb.AppendLine("MISSING DIR " + dir); continue; }
                foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { dir }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (path.EndsWith(".controller") || path.EndsWith(".anim")) continue;
                    var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (ti == null) continue;
                    bool isSheet = path.StartsWith(PlayerDir) && path.EndsWith(".png") && !path.Contains("/Anims/");
                    ti.textureType = TextureImporterType.Sprite;
                    ti.spriteImportMode = isSheet ? SpriteImportMode.Multiple : SpriteImportMode.Single;
                    ti.filterMode = FilterMode.Point;
                    ti.textureCompression = TextureImporterCompression.Uncompressed;
                    ti.mipmapEnabled = false;
                    ti.spritePixelsPerUnit = isSheet ? ppu : 96f;
                    ti.maxTextureSize = 4096;
                    if (isSheet) Slice(ti, path);
                    ti.SaveAndReimport();
                    sb.AppendLine("import: " + path);
                }
            }

            // ---- 2. 动画 clips ----
            EnsureFolder(AnimsDir);
            var idle = BuildSpriteAnim(Path.Combine(AnimsDir, "LeonIdle.anim").Replace("\\", "/"),
                PlayerDir + "/leon_idle_sheet_q.png", 30, 0.12f);
            var walk = BuildSpriteAnim(Path.Combine(AnimsDir, "LeonWalkShoot.anim").Replace("\\", "/"),
                PlayerDir + "/leon_walkshoot_sheet_fixed.png", 24, 0.10f);

            // ---- 3. 控制器 ----
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(CtrlPath);
            if (ctrl == null)
            {
                ctrl = AnimatorController.CreateAnimatorControllerAtPath(CtrlPath);
                ctrl.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
                var sm = ctrl.layers[0].stateMachine;
                var idleState = sm.AddState("Idle", new Vector3(220, 60, 0));
                idleState.motion = idle;
                var walkState = sm.AddState("WalkShoot", new Vector3(220, 200, 0));
                walkState.motion = walk;
                sm.defaultState = idleState;
                var toWalk = idleState.AddTransition(walkState);
                toWalk.AddCondition(AnimatorConditionMode.If, 0, "IsMoving");
                toWalk.duration = 0.05f;
                var toIdle = walkState.AddTransition(idleState);
                toIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "IsMoving");
                toIdle.duration = 0.05f;
            }
            else
            {
                // 已存在则确保 motion 正确
                foreach (var st in ctrl.layers[0].stateMachine.states)
                {
                    if (st.state.name == "Idle") st.state.motion = idle;
                    if (st.state.name == "WalkShoot") st.state.motion = walk;
                }
            }

            var visual = GameObject.Find("Player/Visual");
            if (visual != null)
            {
                var anim = visual.GetComponent<Animator>();
                if (anim != null && anim.runtimeAnimatorController != null &&
                    anim.runtimeAnimatorController.name == "Player")
                {
                    anim.runtimeAnimatorController = ctrl;
                    sb.AppendLine("Player/Visual controller -> Leon");
                }
                else sb.AppendLine("Player/Visual controller: left as-is (" +
                    (anim == null || anim.runtimeAnimatorController == null ? "null" : anim.runtimeAnimatorController.name) + ")");
            }
            else sb.AppendLine("Player/Visual not found in open scene");

            // ---- 4. 卡图标重指向 ----
            int swapped = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:CardConfig", new[] { "Assets/Configs/Cards" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var card = AssetDatabase.LoadAssetAtPath<CardConfig>(path);
                if (card == null || card.icon == null) continue;
                string oldTexPath = AssetDatabase.GetAssetPath(card.icon);
                string oldName = Path.GetFileNameWithoutExtension(oldTexPath);
                string lookup = oldName.Replace("_", ""); // 卡图标_暴雨 -> 卡图标暴雨
                string newTexPath = IconsDir + "/" + lookup + ".png";
                var newSprite = AssetDatabase.LoadAssetAtPath<Sprite>(newTexPath);
                if (newSprite == null) { sb.AppendLine("no new icon for " + oldName); continue; }
                if (card.icon != newSprite) { card.icon = newSprite; EditorUtility.SetDirty(card); swapped++; }
            }
            AssetDatabase.SaveAssets();
            sb.AppendLine("card icons swapped: " + swapped);
            return sb.ToString();
        }

        static void Slice(TextureImporter ti, string path)
        {
            var tex = new Texture2D(2, 2);
            var data = File.ReadAllBytes(path);
            tex.LoadImage(data);
            int fw = 96, fh = 96;
            int cols = tex.width / fw, rows = tex.height / fh;
            var sheet = new SpriteMetaData[cols * rows];
            int i = 0;
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                    sheet[i++] = new SpriteMetaData
                    {
                        name = Path.GetFileNameWithoutExtension(path) + "_" + i,
                        rect = new Rect(c * fw, tex.height - (r + 1) * fh, fw, fh),
                        border = Vector4.zero,
                        pivot = new Vector2(0.5f, 0.5f),
                        alignment = (int)SpriteAlignment.Center
                    };
            ti.spritesheet = sheet;
        }

        static AnimationClip BuildSpriteAnim(string path, string sheetPath, int frameCount, float frameTime)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, path);
            }
            clip.frameRate = 1f / frameTime;
            var frames = new ObjectReferenceKeyframe[frameCount];
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(sheetPath);
            var sprites = AssetDatabase.LoadAllAssetRepresentationsAtPath(sheetPath)
                .OfType<Sprite>().OrderBy(s => {
                    var idx = s.name.LastIndexOf('_');
                    return idx >= 0 && int.TryParse(s.name.Substring(idx + 1), out int n) ? n : 0;
                }).ToArray();
            for (int i = 0; i < frameCount; i++)
                frames[i] = new ObjectReferenceKeyframe { time = i * frameTime, value = sprites[i] };
            var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
            AnimationUtility.SetObjectReferenceCurve(clip, binding, frames);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        static void EnsureFolder(string path)
        {
            var parts = path.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = cur + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(cur, parts[i]);
                cur = next;
            }
        }
    }
}
#endif

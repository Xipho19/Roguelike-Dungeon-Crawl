using Roguelike.Combat;
using UnityEditor;
using UnityEngine;

namespace Roguelike.EditorTools
{
    /// <summary>
    /// 第 5 层遗迹 Boss「刀狱机神·奥古斯」的新形象：
    /// 把 sampler 的 134×134 动画条切成底部对齐的 idle/run/attack/cast 帧，
    /// 身体位于裁切框左侧，使用自定义 X 轴心让身体对准 Boss 根节点。
    /// 菜单：Tools / Roguelike / Bosses / 导入第 5 层遗迹 Boss（Tier 2 General）
    /// </summary>
    public static class Tier2GeneralBossVisualFactory
    {
        private const string ArtRoot = "Assets/Art/Bosses/Tier2General";
        private const string AssetPath = "Assets/Resources/BossVisuals/RuinsGolem.asset";

        private const int IdleFrames = 14;
        private const int RunFrames = 8;
        private const int AttackFrames = 40;
        private const int CastFrames = 13;

        // 身体中心在裁切图中的归一化 X，见 extract_boss_tier2general.py。
        private const float PivotX = 0.369f;

        [MenuItem("Tools/Roguelike/Bosses/导入第 5 层遗迹 Boss（Tier 2 General）")]
        public static void Apply()
        {
            AssetDatabase.Refresh();

            Sprite[] idle = new Sprite[IdleFrames];
            Sprite[] run = new Sprite[RunFrames];
            Sprite[] attack = new Sprite[AttackFrames];
            Sprite[] cast = new Sprite[CastFrames];

            for (int i = 0; i < IdleFrames; i++)
                idle[i] = Configure($"idle_{i:00}.png");
            for (int i = 0; i < RunFrames; i++)
                run[i] = Configure($"run_{i:00}.png");
            for (int i = 0; i < AttackFrames; i++)
                attack[i] = Configure($"attack_{i:00}.png");
            for (int i = 0; i < CastFrames; i++)
                cast[i] = Configure($"cast_{i:00}.png");

            for (int i = 0; i < idle.Length; i++)
                if (idle[i] == null) { Debug.LogError("[Tier2General] 缺少 idle 帧，导入中止"); return; }
            for (int i = 0; i < run.Length; i++)
                if (run[i] == null) { Debug.LogError("[Tier2General] 缺少 run 帧，导入中止"); return; }
            for (int i = 0; i < attack.Length; i++)
                if (attack[i] == null) { Debug.LogError("[Tier2General] 缺少 attack 帧，导入中止"); return; }
            for (int i = 0; i < cast.Length; i++)
                if (cast[i] == null) { Debug.LogError("[Tier2General] 缺少 cast 帧，导入中止"); return; }

            BossVisualDefinition definition =
                AssetDatabase.LoadAssetAtPath<BossVisualDefinition>(AssetPath);
            if (definition == null)
            {
                Debug.LogError($"[Tier2General] 找不到 Boss 视觉资产：{AssetPath}");
                return;
            }

            definition.displayName = "刀狱机神·奥古斯";
            definition.subtitle = "回旋双刃与遗迹风暴";
            definition.visualScale = 0.95f;

            // 双刃风暴远大于身体，房间夹紧按身体尺寸计算。
            definition.clampWidth = 4.9f;
            definition.clampHeight = 4.3f;

            // 这套素材只有侧向动画：三方向共用，水平移动时由 SpriteAnimator 翻转。
            definition.idleDown = idle;
            definition.runDown = run;
            definition.idleSide = idle;
            definition.runSide = run;
            definition.idleUp = idle;
            definition.runUp = run;

            // 源节奏：breathing 6.67fps、run 14.29fps、attack/cast 12.5fps。
            definition.idleFps = 6.67f;
            definition.runFps = 14.29f;
            definition.attackFrames = attack;
            definition.attackFps = 15f;
            definition.castFrames = cast;
            definition.castFps = 14f;

            definition.portrait = idle[0];
            definition.hudIcon = idle[0];

            EditorUtility.SetDirty(definition);
            AssetDatabase.SaveAssets();
            Debug.Log("[Tier2General] 第 5 层遗迹 Boss 形象已更新为 刀狱机神·奥古斯");
        }

        private static Sprite Configure(string file)
        {
            string path = $"{ArtRoot}/{file}";
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[Tier2General] 找不到贴图：{path}");
                return null;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 16f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = new Vector2(PivotX, 0f);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}

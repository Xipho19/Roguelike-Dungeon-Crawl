using Roguelike.Combat;
using UnityEditor;
using UnityEngine;

namespace Roguelike.EditorTools
{
    /// <summary>
    /// 第 4 层下水道 Boss「凝冰之息·维瑟拉」的新形象：
    /// 把 sampler 的 120×120 动画条切成底部对齐的 idle/run/attack 帧，
    /// 身体位于裁切框左侧，使用自定义 X 轴心让身体对准 Boss 根节点。
    /// 菜单：Tools / Roguelike / Bosses / 导入第 4 层下水道 Boss（Great White North）
    /// </summary>
    public static class GreatWhiteNorthBossVisualFactory
    {
        private const string ArtRoot = "Assets/Art/Bosses/GreatWhiteNorth";
        private const string AssetPath = "Assets/Resources/BossVisuals/SewerTroll.asset";

        private const int IdleFrames = 14;
        private const int RunFrames = 8;
        private const int AttackFrames = 21;

        // 身体中心在裁切图中的归一化 X，见 extract_boss_greatwhitenorth.py。
        private const float PivotX = 0.406f;

        [MenuItem("Tools/Roguelike/Bosses/导入第 4 层下水道 Boss（Great White North）")]
        public static void Apply()
        {
            AssetDatabase.Refresh();

            Sprite[] idle = new Sprite[IdleFrames];
            Sprite[] run = new Sprite[RunFrames];
            Sprite[] attack = new Sprite[AttackFrames];

            for (int i = 0; i < IdleFrames; i++)
                idle[i] = Configure($"idle_{i:00}.png");
            for (int i = 0; i < RunFrames; i++)
                run[i] = Configure($"run_{i:00}.png");
            for (int i = 0; i < AttackFrames; i++)
                attack[i] = Configure($"attack_{i:00}.png");

            for (int i = 0; i < idle.Length; i++)
                if (idle[i] == null) { Debug.LogError("[GreatWhiteNorth] 缺少 idle 帧，导入中止"); return; }
            for (int i = 0; i < run.Length; i++)
                if (run[i] == null) { Debug.LogError("[GreatWhiteNorth] 缺少 run 帧，导入中止"); return; }
            for (int i = 0; i < attack.Length; i++)
                if (attack[i] == null) { Debug.LogError("[GreatWhiteNorth] 缺少 attack 帧，导入中止"); return; }

            BossVisualDefinition definition =
                AssetDatabase.LoadAssetAtPath<BossVisualDefinition>(AssetPath);
            if (definition == null)
            {
                Debug.LogError($"[GreatWhiteNorth] 找不到 Boss 视觉资产：{AssetPath}");
                return;
            }

            definition.displayName = "凝冰之息·维瑟拉";
            definition.subtitle = "冰晶风暴与寒霜爆发";
            definition.visualScale = 1f;

            // 冰晶爆发比身体大很多，房间夹紧只按身体尺寸计算。
            definition.clampWidth = 4.6f;
            definition.clampHeight = 4.6f;

            // 这套素材只有侧向动画：三方向共用，水平移动时由 SpriteAnimator 翻转。
            definition.idleDown = idle;
            definition.runDown = run;
            definition.idleSide = idle;
            definition.runSide = run;
            definition.idleUp = idle;
            definition.runUp = run;

            // 源节奏：breathing 11.11fps、run/attack 12.5fps。
            definition.idleFps = 11.11f;
            definition.runFps = 12.5f;
            definition.attackFrames = attack;
            definition.attackFps = 15f;
            definition.castFrames = null;
            definition.castFps = 0f;

            definition.portrait = idle[0];
            definition.hudIcon = idle[0];

            EditorUtility.SetDirty(definition);
            AssetDatabase.SaveAssets();
            Debug.Log("[GreatWhiteNorth] 第 4 层下水道 Boss 形象已更新为 凝冰之息·维瑟拉");
        }

        private static Sprite Configure(string file)
        {
            string path = $"{ArtRoot}/{file}";
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[GreatWhiteNorth] 找不到贴图：{path}");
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

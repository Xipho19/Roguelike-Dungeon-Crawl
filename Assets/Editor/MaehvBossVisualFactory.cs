using System.Collections.Generic;
using Roguelike.Combat;
using UnityEditor;
using UnityEngine;

namespace Roguelike.EditorTools
{
    /// <summary>
    /// 第 1 层地牢 Boss「炎鞭刑吏·莫尔甘」的新形象：
    /// 把 sampler 的 130×130 动画条切成底部对齐的 idle/run/attack/cast 帧，
    /// 导入后替换 Resources/BossVisuals/Ogre.asset。
    /// 菜单：Tools / Roguelike / Bosses / 导入第 1 层地牢 Boss（Maehv MK2）
    /// </summary>
    public static class MaehvBossVisualFactory
    {
        private const string ArtRoot = "Assets/Art/Bosses/MaehvMk2";
        private const string AssetPath = "Assets/Resources/BossVisuals/Ogre.asset";

        private const int IdleFrames = 14;
        private const int RunFrames = 8;
        private const int AttackFrames = 29;
        private const int CastFrames = 11;

        [MenuItem("Tools/Roguelike/Bosses/导入第 1 层地牢 Boss（Maehv MK2）")]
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
                if (idle[i] == null) { Debug.LogError("[Maehv] 缺少 idle 帧，导入中止"); return; }
            for (int i = 0; i < run.Length; i++)
                if (run[i] == null) { Debug.LogError("[Maehv] 缺少 run 帧，导入中止"); return; }
            for (int i = 0; i < attack.Length; i++)
                if (attack[i] == null) { Debug.LogError("[Maehv] 缺少 attack 帧，导入中止"); return; }
            for (int i = 0; i < cast.Length; i++)
                if (cast[i] == null) { Debug.LogError("[Maehv] 缺少 cast 帧，导入中止"); return; }

            BossVisualDefinition definition =
                AssetDatabase.LoadAssetAtPath<BossVisualDefinition>(AssetPath);
            if (definition == null)
            {
                Debug.LogError($"[Maehv] 找不到 Boss 视觉资产：{AssetPath}");
                return;
            }

            definition.displayName = "炎鞭刑吏·莫尔甘";
            definition.subtitle = "魔焰鞭刃与爆炎";
            // 原始帧 80×90 像素，按 PPU16 约 5.0×5.63 世界单位；
            // 收到 0.85 后与其它 Boss 的 4 单位左右视觉高度一致。
            definition.visualScale = 0.85f;

            // 这套素材只有侧向动画：三方向共用，水平移动时由 SpriteAnimator 翻转。
            definition.idleDown = idle;
            definition.runDown = run;
            definition.idleSide = idle;
            definition.runSide = run;
            definition.idleUp = idle;
            definition.runUp = run;

            // 源节奏：breathing 8.33fps、run 12.5fps、attack 12.5fps、cast 12.5fps。
            // 攻击动画略微加速，避免 2.3 秒的完整挥鞭拖慢战斗；施法保持约 0.8 秒。
            definition.idleFps = 8.33f;
            definition.runFps = 12.5f;
            definition.attackFrames = attack;
            definition.attackFps = 18f;
            definition.castFrames = cast;
            definition.castFps = 14f;

            definition.portrait = idle[0];
            definition.hudIcon = idle[0];

            EditorUtility.SetDirty(definition);
            AssetDatabase.SaveAssets();
            Debug.Log("[Maehv] 第 1 层地牢 Boss 形象已更新为 炎鞭刑吏·莫尔甘");
        }

        private static Sprite Configure(string file)
        {
            string path = $"{ArtRoot}/{file}";
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[Maehv] 找不到贴图：{path}");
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
            settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}

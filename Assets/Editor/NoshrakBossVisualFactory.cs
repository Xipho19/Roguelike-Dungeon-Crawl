using Roguelike.Combat;
using UnityEditor;
using UnityEngine;

namespace Roguelike.EditorTools
{
    /// <summary>
    /// 第 2 层墓穴 Boss「雷葬蜂皇·瓦兹兰」的新形象：
    /// 把 sampler 的 130×130 动画条切成底部对齐的 idle/run/attack 帧，
    /// 导入后替换 Resources/BossVisuals/BigZombie.asset。
    /// 菜单：Tools / Roguelike / Bosses / 导入第 2 层墓穴 Boss（Noshrak）
    /// </summary>
    public static class NoshrakBossVisualFactory
    {
        private const string ArtRoot = "Assets/Art/Bosses/Noshrak";
        private const string AssetPath = "Assets/Resources/BossVisuals/BigZombie.asset";

        private const int IdleFrames = 14;
        private const int RunFrames = 8;
        private const int AttackFrames = 35;

        [MenuItem("Tools/Roguelike/Bosses/导入第 2 层墓穴 Boss（Noshrak）")]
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
                if (idle[i] == null) { Debug.LogError("[Noshrak] 缺少 idle 帧，导入中止"); return; }
            for (int i = 0; i < run.Length; i++)
                if (run[i] == null) { Debug.LogError("[Noshrak] 缺少 run 帧，导入中止"); return; }
            for (int i = 0; i < attack.Length; i++)
                if (attack[i] == null) { Debug.LogError("[Noshrak] 缺少 attack 帧，导入中止"); return; }

            BossVisualDefinition definition =
                AssetDatabase.LoadAssetAtPath<BossVisualDefinition>(AssetPath);
            if (definition == null)
            {
                Debug.LogError($"[Noshrak] 找不到 Boss 视觉资产：{AssetPath}");
                return;
            }

            definition.displayName = "雷葬蜂皇·瓦兹兰";
            definition.subtitle = "冰雷法阵与雷光";
            definition.visualScale = 0.85f;

            // 这套素材只有侧向动画：三方向共用，水平移动时由 SpriteAnimator 翻转。
            definition.idleDown = idle;
            definition.runDown = run;
            definition.idleSide = idle;
            definition.runSide = run;
            definition.idleUp = idle;
            definition.runUp = run;

            // 源节奏：breathing 11.11fps、run/attack 12.5fps。
            // 35 帧攻击略加速到 15fps（约 2.3 秒），双段雷击不至于太拖。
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
            Debug.Log("[Noshrak] 第 2 层墓穴 Boss 形象已更新为 雷葬蜂皇·瓦兹兰");
        }

        private static Sprite Configure(string file)
        {
            string path = $"{ArtRoot}/{file}";
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[Noshrak] 找不到贴图：{path}");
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

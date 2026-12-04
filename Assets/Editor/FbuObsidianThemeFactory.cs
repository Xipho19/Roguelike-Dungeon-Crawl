using Roguelike.Dungeon;
using UnityEditor;
using UnityEngine;

namespace Roguelike.EditorTools
{
    /// <summary>
    /// 第 6 层黑曜的 FBU 32px 地图：黑曜石神殿废墟。
    /// 菜单：Tools / Roguelike / FBU / 应用第 6 层黑曜试点
    ///
    /// 素材组合（只使用石造废墟与晶体，不放木箱、书柜等家具）：
    ///   - 地板：Mountain Set 灰蓝石板（32×32，PPU32）
    ///   - 墙体：Dungeon Bonus 灰石砖墙（64×64，PPU64；竖墙旋转 90°）
    ///   - 神龛：Ancient Forest 石拱门
    ///   - 立柱：Ancient Forest 天使石像
    ///   - 可破坏容器：Mountain Set 紫/蓝黑曜水晶
    ///   - 宝箱：Ancient Forest 石箱；火盆沿用第 1 层铁盆
    ///   - 角落杂物：晶体碎块、黑曜尖塔、黑曜碎石
    /// </summary>
    public static class FbuObsidianThemeFactory
    {
        private const string ArtRoot = "Assets/Art/FBU/Obsidian";
        private const string SharedArtRoot = "Assets/Art/FBU/Dungeon";
        private const string ThemePath = "Assets/Resources/FloorThemes/FloorTheme_Obsidian.asset";

        [MenuItem("Tools/Roguelike/FBU/应用第 6 层黑曜试点")]
        public static void ApplyObsidianPilot()
        {
            AssetDatabase.Refresh();

            // 地板 32×32 = 1×1；墙体 64×64 按 PPU64 也是 1×1。
            ConfigureSprite($"{ArtRoot}/floor_base.png", 32f);
            ConfigureSprite($"{ArtRoot}/wall_h.png", 64f);
            ConfigureSprite($"{ArtRoot}/wall_v.png", 64f);

            string[] props =
            {
                "prop_obsidian_arch", "prop_obsidian_guardian",
                "prop_obsidian_spire", "prop_obsidian_chest",
                "prop_obsidian_crystal_purple", "prop_obsidian_crystal_blue",
                "prop_obsidian_shard_purple", "prop_obsidian_shard_blue",
                "prop_obsidian_rubble",
            };
            for (int i = 0; i < props.Length; i++)
                ConfigureSprite($"{ArtRoot}/props/{props[i]}.png", 32f);

            // 墙体阴影与共享道具沿用第 1 层
            ConfigureSprite("Assets/Resources/FBU/wall_shadow.png", 32f);
            ConfigureSprite($"{SharedArtRoot}/props/prop_brazier.png", 32f);
            ConfigureSprite($"{SharedArtRoot}/props/prop_rubble.png", 32f);

            FloorTheme theme = AssetDatabase.LoadAssetAtPath<FloorTheme>(ThemePath);
            if (theme == null)
            {
                Debug.LogError($"[FBU] 找不到楼层主题：{ThemePath}");
                return;
            }

            theme.floorTexture = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtRoot}/floor_base.png");
            theme.floorVariants = new Sprite[0];
            theme.allowFloorFlip = false;
            theme.useRoomTypeTint = false;
            theme.hideLegacyDecorations = true;
            // 门洞红色骷髅地毯是判断"门后还有战斗"的唯一提示，不能隐藏
            theme.hideDoorIndicators = false;
            theme.useDoorThresholds = true;
            theme.wallSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtRoot}/wall_h.png");
            theme.wallHorizontalSprite = theme.wallSprite;
            theme.wallVerticalSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtRoot}/wall_v.png");

            // 可破坏容器：黑曜水晶，不用木箱
            theme.crateSprite = LoadProp("prop_obsidian_crystal_purple");
            theme.crateAltSprite = LoadProp("prop_obsidian_crystal_blue");
            theme.crateSprites = new[]
            {
                LoadProp("prop_obsidian_crystal_purple"),
                LoadProp("prop_obsidian_crystal_blue"),
            };

            // 宝箱：石箱；开箱后保持石箱贴图（没有单独的开启帧）
            theme.chestSprite = LoadProp("prop_obsidian_chest");
            theme.chestOpenSprite = LoadProp("prop_obsidian_chest");
            // 墙边"骷髅位"改成石拱门
            theme.skullSprite = LoadProp("prop_obsidian_arch");
            // 立柱用天使石像
            theme.columnSprite = LoadProp("prop_obsidian_guardian");
            theme.columnLowerSprite = null;
            theme.columnUpperSprite = null;
            // 火盆沿用第 1 层铁盆火把
            theme.brazierSprite = LoadSharedProp("prop_brazier");
            // 石瓮位改成蓝色黑曜水晶
            theme.urnSprite = LoadProp("prop_obsidian_crystal_blue");

            // 角落杂物：晶体碎块 / 黑曜尖塔 / 黑曜碎石
            theme.floorClutterSprites = new[]
            {
                LoadProp("prop_obsidian_shard_purple"),
                LoadProp("prop_obsidian_shard_blue"),
                LoadProp("prop_obsidian_spire"),
                LoadProp("prop_obsidian_rubble"),
            };

            // 黑曜配色：紫黑石殿，背景近黑偏紫
            theme.floorTint = new Color(0.46f, 0.24f, 0.60f, 1f);
            theme.wallTint = new Color(0.38f, 0.20f, 0.52f, 1f);
            theme.cameraBackground = new Color(0.020f, 0.005f, 0.040f, 1f);

            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
            Debug.Log("[FBU] 第 6 层黑曜试点已应用到 FloorTheme_Obsidian");
        }

        private static Sprite LoadProp(string name)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtRoot}/props/{name}.png");
        }

        private static Sprite LoadSharedProp(string name)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{SharedArtRoot}/props/{name}.png");
        }

        private static void ConfigureSprite(string path, float ppu)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[FBU] 找不到贴图：{path}");
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ppu;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }
    }
}

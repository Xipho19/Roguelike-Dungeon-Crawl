using Roguelike.Dungeon;
using UnityEditor;
using UnityEngine;

namespace Roguelike.EditorTools
{
    /// <summary>
    /// 第 5 层遗迹的 FBU 32px 地图：使用 Green Sewer 素材配置贴图并写入 FloorTheme_Overgrown。
    /// 菜单：Tools / Roguelike / FBU / 应用第 5 层遗迹试点
    ///
    /// 与第 1–4 层同一套几何与开关，只换素材与配色：
    ///   - 地板：Green Sewer 苔绿石板（32×32，A5 上方图块）
    ///   - 墙体：Green Sewer 苔绿砖块（32×32，竖墙用横墙旋转 90°）
    ///   - 道具：绿光神龛、苔藓石柱、带面孔木箱、树桩、骸骨堆、碎石、兜帽幽灵、双角石像
    /// </summary>
    public static class FbuOvergrownThemeFactory
    {
        private const string ArtRoot = "Assets/Art/FBU/GreenSewer";
        private const string SharedArtRoot = "Assets/Art/FBU/Dungeon";
        private const string ThemePath = "Assets/Resources/FloorThemes/FloorTheme_Overgrown.asset";

        [MenuItem("Tools/Roguelike/FBU/应用第 5 层遗迹试点")]
        public static void ApplyOvergrownPilot()
        {
            AssetDatabase.Refresh();

            // 地板与墙体都是 32×32：PPU 32 → 每格 1×1 世界单位。
            ConfigureSprite($"{ArtRoot}/floor_base.png");
            ConfigureSprite($"{ArtRoot}/wall_h.png");
            ConfigureSprite($"{ArtRoot}/wall_v.png");

            string[] props =
            {
                "prop_green_shrine", "prop_green_pillar", "prop_green_crate", "prop_green_stump",
                "prop_green_log", "prop_green_skull_pile", "prop_green_rocks",
                "prop_green_hood", "prop_green_horn_statue", "prop_green_splash",
            };
            for (int i = 0; i < props.Length; i++)
                ConfigureSprite($"{ArtRoot}/props/{props[i]}.png");

            // 墙体阴影沿用第 1 层导入的贴图
            ConfigureSprite("Assets/Resources/FBU/wall_shadow.png");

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

            // 可破坏容器：带面孔的木箱与苔藓树桩
            theme.crateSprite = LoadProp("prop_green_crate");
            theme.crateAltSprite = LoadProp("prop_green_stump");
            theme.crateSprites = new[]
            {
                LoadProp("prop_green_crate"),
                LoadProp("prop_green_stump"),
            };

            theme.chestSprite = LoadSharedProp("prop_chest_closed");
            theme.chestOpenSprite = LoadSharedProp("prop_chest_open");
            // 墙边"骷髅位"改成绿光神龛：实心、不可破坏
            theme.skullSprite = LoadProp("prop_green_shrine");
            // 立柱用 2 格高的苔藓石柱：完整碰撞
            theme.columnSprite = LoadProp("prop_green_pillar");
            theme.columnLowerSprite = null;
            theme.columnUpperSprite = null;
            // 火盆沿用第 1 层的铁盆火把
            theme.brazierSprite = LoadSharedProp("prop_brazier");
            // 石瓮位改成可破坏的苔藓树桩
            theme.urnSprite = LoadProp("prop_green_stump");

            // 角落随机杂物：原木 / 骸骨堆 / 碎石 / 水面涟漪 / 兜帽幽灵 / 双角石像
            theme.floorClutterSprites = new[]
            {
                LoadProp("prop_green_log"),
                LoadProp("prop_green_skull_pile"),
                LoadProp("prop_green_rocks"),
                LoadProp("prop_green_splash"),
                LoadProp("prop_green_hood"),
                LoadProp("prop_green_horn_statue"),
            };

            // 绿下水道配色：苔绿石板与砖墙保持原色，背景近黑偏墨绿
            theme.floorTint = new Color(0.92f, 1f, 0.88f, 1f);
            theme.wallTint = new Color(0.85f, 0.98f, 0.82f, 1f);
            theme.cameraBackground = new Color(0.006f, 0.022f, 0.010f, 1f);

            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
            Debug.Log("[FBU] 第 5 层遗迹（Green Sewer）试点已应用到 FloorTheme_Overgrown");
        }

        private static Sprite LoadProp(string name)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtRoot}/props/{name}.png");
        }

        private static Sprite LoadSharedProp(string name)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{SharedArtRoot}/props/{name}.png");
        }

        private static void ConfigureSprite(string path)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[FBU] 找不到贴图：{path}");
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 32f;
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

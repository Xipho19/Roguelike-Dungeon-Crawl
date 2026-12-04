using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Roguelike.EditorTools
{
    /// <summary>
    /// 把 Resources/Effects/Sheets 下的 960×N 动画表切成 192×192 的 Sprite 序列。
    /// 每行 5 帧；帧名从 000 开始，运行时按名字排序播放。
    /// 菜单：Tools / Roguelike / Effects / 切片动画特效
    /// </summary>
    public static class EffectSheetImporter
    {
        private const string SheetsRoot = "Assets/Resources/Effects/Sheets";
        private const int FrameSize = 192;

        [MenuItem("Tools/Roguelike/Effects/切片动画特效")]
        public static void SliceAll()
        {
            AssetDatabase.Refresh();

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { SheetsRoot });
            int sliced = 0;

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (!path.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase)) continue;
                if (SliceSheet(path)) sliced++;
            }

            AssetDatabase.Refresh();
            Debug.Log($"[Effects] 已切片 {sliced} 张动画表");
        }

        private static bool SliceSheet(string path)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return false;

            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null) return false;

            if (texture.width % FrameSize != 0 || texture.height % FrameSize != 0)
            {
                Debug.LogWarning($"[Effects] {path} 尺寸 {texture.width}x{texture.height} 不是 {FrameSize} 的整数倍，跳过");
                return false;
            }

            int columns = texture.width / FrameSize;
            int rows = texture.height / FrameSize;
            if (columns < 1 || rows < 1)
            {
                Debug.LogWarning($"[Effects] {path} 没有可切片的 192×192 帧，跳过");
                return false;
            }

            string baseName = Path.GetFileNameWithoutExtension(path);
            var metas = new List<SpriteMetaData>(columns * rows);

            for (int row = 0; row < rows; row++)
            {
                for (int col = 0; col < columns; col++)
                {
                    int index = row * columns + col;
                    metas.Add(new SpriteMetaData
                    {
                        name = $"{baseName}_{index:000}",
                        rect = new Rect(
                            col * FrameSize,
                            texture.height - (row + 1) * FrameSize,
                            FrameSize,
                            FrameSize),
                        alignment = (int)SpriteAlignment.Center,
                        pivot = new Vector2(0.5f, 0.5f),
                    });
                }
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = FrameSize;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = 2048;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            importer.SetTextureSettings(settings);

            importer.spritesheet = metas.ToArray();
            importer.SaveAndReimport();

            Debug.Log($"[Effects] {baseName}: {metas.Count} 帧（{rows}×{columns}）");
            return true;
        }
    }
}

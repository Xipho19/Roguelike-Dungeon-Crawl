using UnityEngine;

namespace Roguelike.Dungeon
{
    /// <summary>
    /// 顶墙的垂直墙面：在墙体内侧铺一条更暗的砖面带，制造墙体高度与厚度。
    /// 纯视觉，无碰撞；门洞处断开，并在门洞两侧补出墙厚切口。
    /// </summary>
    public sealed class RoomWallDepth : MonoBehaviour
    {
        /// <summary>地砖 -10、墙脚阴影 -9，墙面 -8，仍低于所有地面实体。</summary>
        public const int SortingOrder = -8;

        [Tooltip("墙面高度（世界单位）")]
        [SerializeField] private float faceHeight = 0.6f;

        [Tooltip("墙脚接触阴影高度")]
        [SerializeField] private float baseShadowHeight = 0.14f;

        public void Rebuild(int width, int height, DoorDirections doors,
            Sprite wallSprite, Color wallTint)
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                GameObject child = transform.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(child);
                else DestroyImmediate(child);
            }

            if (wallSprite == null) return;

            float w = width;
            float h = height;
            float t = RoomGeometry.WallThickness;
            float doorWidth = RoomGeometry.DoorWidth;
            float sideLength = (w - doorWidth) * 0.5f;

            // 墙内边缘：顶墙占 h-t .. h，墙面从 h-t 往下铺
            float wallInner = h - t;
            float faceBottom = wallInner - faceHeight;

            Color faceColor = Color.Lerp(wallTint, Color.black, 0.36f);
            faceColor.a = 1f;
            Color baseColor = new Color(0f, 0f, 0f, 0.55f);
            Color jambColor = Color.Lerp(wallTint, Color.black, 0.62f);
            jambColor.a = 1f;

            bool hasDoor = (doors & DoorDirections.Up) != 0;

            Color capColor = Color.Lerp(wallTint, Color.white, 0.25f);
            capColor.a = 0.28f;
            const float capHeight = 0.045f;

            if (hasDoor)
            {
                if (sideLength > 0.05f)
                {
                    AddStrip("Face_L", sideLength * 0.5f, sideLength, faceBottom, faceHeight, wallSprite, faceColor);
                    AddStrip("Face_R", w - sideLength * 0.5f, sideLength, faceBottom, faceHeight, wallSprite, faceColor);
                    AddStrip("Base_L", sideLength * 0.5f, sideLength, faceBottom - baseShadowHeight, baseShadowHeight, wallSprite, baseColor);
                    AddStrip("Base_R", w - sideLength * 0.5f, sideLength, faceBottom - baseShadowHeight, baseShadowHeight, wallSprite, baseColor);
                    AddQuad("Cap_L", sideLength * 0.5f, sideLength, wallInner - capHeight, capHeight, capColor);
                    AddQuad("Cap_R", w - sideLength * 0.5f, sideLength, wallInner - capHeight, capHeight, capColor);
                }

                // 门洞两侧的墙厚切口
                float left = w * 0.5f - doorWidth * 0.5f;
                float right = w * 0.5f + doorWidth * 0.5f;
                AddStrip("Jamb_L", left, 0.12f, faceBottom, faceHeight, wallSprite, jambColor);
                AddStrip("Jamb_R", right, 0.12f, faceBottom, faceHeight, wallSprite, jambColor);
            }
            else
            {
                float span = w - t * 2f;
                AddStrip("Face", w * 0.5f, span, faceBottom, faceHeight, wallSprite, faceColor);
                AddStrip("Base", w * 0.5f, span, faceBottom - baseShadowHeight, baseShadowHeight, wallSprite, baseColor);
                AddQuad("Cap", w * 0.5f, span, wallInner - capHeight, capHeight, capColor);
            }
        }

        private static Sprite _whiteSprite;

        private static Sprite WhiteSprite
        {
            get
            {
                if (_whiteSprite != null) return _whiteSprite;

                const int size = 4;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear,
                };
                var pixels = new Color32[size * size];
                for (int i = 0; i < pixels.Length; i++)
                    pixels[i] = new Color32(255, 255, 255, 255);
                texture.SetPixels32(pixels);
                texture.Apply();

                _whiteSprite = Sprite.Create(
                    texture,
                    new Rect(0f, 0f, size, size),
                    new Vector2(0.5f, 0.5f),
                    size);
                _whiteSprite.name = "WallDepthWhite";
                return _whiteSprite;
            }
        }

        /// <summary>纯色四边形，用于墙顶高光等不需要纹理的细节。</summary>
        private void AddQuad(string objectName, float centerX, float width, float bottomY,
            float height, Color color)
        {
            if (width <= 0.01f || height <= 0.01f) return;

            var go = new GameObject(objectName);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(centerX, bottomY + height * 0.5f, 0f);
            go.transform.localScale = new Vector3(width, height, 1f);

            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = WhiteSprite;
            renderer.sortingOrder = SortingOrder;
            renderer.color = color;
        }

        /// <summary>按“左边界 + 底边”定位一条平铺砖带，避免依赖贴图轴心。</summary>
        private void AddStrip(string objectName, float centerX, float width, float bottomY,
            float height, Sprite sprite, Color color)
        {
            if (width <= 0.01f || height <= 0.01f) return;

            var go = new GameObject(objectName);
            go.transform.SetParent(transform, false);

            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.tileMode = SpriteTileMode.Continuous;
            renderer.size = new Vector2(width, height);
            renderer.sortingOrder = SortingOrder;
            renderer.color = color;

            // 先放到房间原点读取轴心偏移，再把条带左下角对齐到目标位置
            go.transform.localPosition = Vector3.zero;
            Bounds bounds = renderer.bounds;
            Vector3 offset = bounds.center - transform.position;

            Vector3 targetCenter = transform.TransformPoint(
                new Vector3(centerX, bottomY + height * 0.5f, 0f));
            go.transform.position = targetCenter - offset;
        }
    }
}

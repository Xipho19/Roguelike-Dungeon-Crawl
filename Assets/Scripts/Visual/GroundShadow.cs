using UnityEngine;

namespace Roguelike.Visual
{
    /// <summary>
    /// 角色脚下的柔和接触阴影：跟随主 SpriteRenderer 的包围盒自动缩放，
    /// 排序始终比脚底低 1，保证压在地砖与墙脚阴影之上、角色之下。
    /// </summary>
    public sealed class GroundShadow : MonoBehaviour
    {
        private static Sprite _sprite;

        private SpriteRenderer _target;
        private SpriteRenderer _shadow;
        private float _widthScale = 0.8f;
        private float _heightScale = 0.3f;

        public static void Attach(SpriteRenderer target, float widthScale = 0.8f, float heightScale = 0.3f)
        {
            if (target == null) return;
            if (target.GetComponentInChildren<GroundShadow>(true) != null) return;

            var go = new GameObject("GroundShadow");
            go.transform.SetParent(target.transform, false);

            var shadow = go.AddComponent<GroundShadow>();
            shadow._target = target;
            shadow._widthScale = widthScale;
            shadow._heightScale = heightScale;

            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = ShadowSprite;
            renderer.color = new Color(1f, 1f, 1f, 0.65f);
            shadow._shadow = renderer;
        }

        private static Sprite ShadowSprite
        {
            get
            {
                if (_sprite != null) return _sprite;

                const int size = 64;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear,
                };

                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float nx = (x + 0.5f) / size * 2f - 1f;
                        float ny = (y + 0.5f) / size * 2f - 1f;
                        float falloff = Mathf.Clamp01(1f - Mathf.Sqrt(nx * nx + ny * ny));
                        float alpha = falloff * falloff * 0.6f;
                        pixels[y * size + x] = new Color(0f, 0f, 0f, alpha);
                    }
                }

                texture.SetPixels32(pixels);
                texture.Apply();

                _sprite = Sprite.Create(
                    texture,
                    new Rect(0f, 0f, size, size),
                    new Vector2(0.5f, 0.5f),
                    size);
                _sprite.name = "GroundShadowSprite";
                return _sprite;
            }
        }

        private void LateUpdate()
        {
            if (_target == null || _shadow == null) return;

            bool visible = _target.enabled && _target.gameObject.activeInHierarchy;
            Bounds bounds = _target.bounds;
            if (!visible || bounds.size.x < 0.01f || bounds.size.y < 0.01f)
            {
                _shadow.enabled = false;
                return;
            }

            _shadow.enabled = true;

            float width = Mathf.Clamp(bounds.size.x * _widthScale, 0.25f, 4.5f);
            float height = Mathf.Clamp(width * _heightScale, 0.14f, 1.3f);

            transform.position = new Vector3(bounds.center.x, bounds.min.y + 0.04f, 0f);

            Vector3 parentScale = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
            transform.localScale = new Vector3(
                width / Mathf.Max(0.001f, parentScale.x),
                height / Mathf.Max(0.001f, parentScale.y),
                1f);

            _shadow.sortingOrder = DepthSort.OrderFor(bounds.min.y) - 1;
        }
    }
}

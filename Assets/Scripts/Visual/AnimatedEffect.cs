using System.Collections.Generic;
using UnityEngine;

namespace Roguelike.Visual
{
    /// <summary>
    /// 一次性序列帧特效：从 Resources/Effects/Sheets 读取切片，播完自毁。
    /// 每帧 192×192、PPU192，因此 scale=1 时约为 1×1 世界单位。
    /// </summary>
    public sealed class AnimatedEffect : MonoBehaviour
    {
        private const string Root = "Effects/Sheets/";
        private const float DefaultFps = 24f;

        private static readonly Dictionary<string, Sprite[]> Cache = new Dictionary<string, Sprite[]>();

        private SpriteRenderer _renderer;
        private Sprite[] _frames;
        private Color _color = Color.white;
        private bool _loop;
        private float _fps = DefaultFps;
        private float _elapsed;

        public static void Play(
            string sheet,
            Vector2 position,
            float scale = 1f,
            Color? tint = null,
            float rotation = 0f,
            bool flipX = false,
            int sortingOrder = DepthSort.Effect,
            float speed = 1f,
            bool loop = false,
            bool fadeOut = false)
        {
            if (string.IsNullOrEmpty(sheet)) return;

            Sprite[] frames = Load(sheet);
            if (frames == null || frames.Length == 0)
            {
                Debug.LogWarning($"[Effects] 找不到动画表：{Root}{sheet}（先执行 Tools/Roguelike/Effects/切片动画特效）");
                return;
            }

            var go = new GameObject($"Fx_{sheet}");
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(0f, 0f, rotation);
            go.transform.localScale = Vector3.one * Mathf.Max(0.05f, scale);

            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = frames[0];
            renderer.flipX = flipX;
            renderer.sortingOrder = sortingOrder;
            renderer.color = tint ?? Color.white;

            var effect = go.AddComponent<AnimatedEffect>();
            effect._renderer = renderer;
            effect._frames = frames;
            effect._color = tint ?? Color.white;
            effect._fps = DefaultFps;
            effect._loop = loop;
            effect.SetSpeed(speed);
            if (fadeOut) effect._fadeOut = true;
        }

        /// <summary>直接显示指定帧，用于截图或静态提示，不播放动画。</summary>
        public static void PlayFrame(
            string sheet,
            Vector2 position,
            int frameIndex,
            float scale = 1f,
            Color? tint = null,
            float rotation = 0f,
            bool flipX = false,
            int sortingOrder = DepthSort.Effect)
        {
            Sprite[] frames = Load(sheet);
            if (frames == null || frames.Length == 0) return;

            var go = new GameObject($"FxFrame_{sheet}");
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(0f, 0f, rotation);
            go.transform.localScale = Vector3.one * Mathf.Max(0.05f, scale);

            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = frames[Mathf.Clamp(frameIndex, 0, frames.Length - 1)];
            renderer.flipX = flipX;
            renderer.sortingOrder = sortingOrder;
            renderer.color = tint ?? Color.white;
        }

        private bool _fadeOut;

        private void SetSpeed(float speed)
        {
            // speed 仅影响播放帧率，不改变物体缩放
            _fps = DefaultFps * Mathf.Max(0.1f, speed);
        }

        private static Sprite[] Load(string sheet)
        {
            if (Cache.TryGetValue(sheet, out Sprite[] cached)) return cached;

            Sprite[] loaded = Resources.LoadAll<Sprite>(Root + sheet);
            if (loaded == null || loaded.Length == 0)
            {
                Cache[sheet] = System.Array.Empty<Sprite>();
                return Cache[sheet];
            }

            System.Array.Sort(loaded, (a, b) => string.CompareOrdinal(a.name, b.name));
            Cache[sheet] = loaded;
            return loaded;
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;

            int index = Mathf.FloorToInt(_elapsed * _fps);
            if (_loop)
            {
                index %= _frames.Length;
            }
            else if (index >= _frames.Length)
            {
                Destroy(gameObject);
                return;
            }

            _renderer.sprite = _frames[Mathf.Clamp(index, 0, _frames.Length - 1)];

            if (_fadeOut && !_loop)
            {
                float life = _frames.Length / Mathf.Max(1f, _fps);
                float k = Mathf.Clamp01(_elapsed / life);
                float alpha = k < 0.7f ? 1f : Mathf.InverseLerp(1f, 0.7f, k);
                Color c = _color;
                c.a *= alpha;
                _renderer.color = c;
            }
        }
    }
}

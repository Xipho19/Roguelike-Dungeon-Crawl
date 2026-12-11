using Roguelike.Characters;
using Roguelike.Player;
using UnityEngine;

namespace Roguelike.Visual
{
    /// <summary>
    /// 玩家角色外观：按角色定义替换 SpriteAnimator 的 idle / run 帧，
    /// 受击时短暂播放 hit 帧。由 RunManager 在开局时调用 Apply。
    /// </summary>
    public sealed class PlayerCharacterVisual : MonoBehaviour
    {
        [Tooltip("受击帧播放速度：单帧时约等于持续时间 1/fps 秒")]
        [SerializeField] private float hitFps = 8f;

        private SpriteAnimator _animator;
        private PlayerHealth _health;
        private Sprite[] _hitFrames;

        private void Awake()
        {
            _animator = GetComponentInChildren<SpriteAnimator>();
            _health = GetComponent<PlayerHealth>();
        }

        private void OnEnable()
        {
            if (_health != null) _health.Damaged += PlayHit;
        }

        private void OnDisable()
        {
            if (_health != null) _health.Damaged -= PlayHit;
        }

        /// <summary>切换到指定角色外观；hit 帧留空时保持普通受击闪烁。</summary>
        public void Apply(CharacterDefinition character)
        {
            if (character == null) return;

            if (_animator == null) _animator = GetComponentInChildren<SpriteAnimator>();
            if (_animator != null && character.HasVisual)
                _animator.Configure(character.idleFrames, character.runFrames);

            _hitFrames = character.hitFrames != null && character.hitFrames.Length > 0
                ? character.hitFrames
                : null;
        }

        private void PlayHit()
        {
            if (_animator == null || _hitFrames == null || _hitFrames.Length == 0) return;

            _animator.PlayAction(_hitFrames, hitFps);
        }
    }
}

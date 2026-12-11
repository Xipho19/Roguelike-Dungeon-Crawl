using System.Collections.Generic;
using Roguelike.Items;
using UnityEngine;

namespace Roguelike.Characters
{
    /// <summary>
    /// 可玩角色的静态定义（ScriptableObject）。
    ///
    /// 只存"定义"，不存运行时状态：
    ///   - 外观由 idle / run / hit 三组帧描述；
    ///   - 属性差异通过 StatModifier 描述，由 PlayerStats 与其他加成一起结算。
    /// </summary>
    [CreateAssetMenu(menuName = "Roguelike/Character Definition", fileName = "Character_New")]
    public sealed class CharacterDefinition : ScriptableObject
    {
        [Header("展示")]
        public string id = "knight";
        public string displayName = "骑士";

        [TextArea]
        public string description = string.Empty;

        [Tooltip("角色选择卡片的排列顺序，小的在前")]
        public int sortOrder;

        [Tooltip("卡片高亮与名字使用的强调色")]
        public Color accentColor = new Color(0.93f, 0.76f, 0.42f, 1f);

        [Header("外观帧")]
        public Sprite[] idleFrames = new Sprite[0];
        public Sprite[] runFrames = new Sprite[0];

        [Tooltip("受击时短暂播放的单帧，可留空")]
        public Sprite[] hitFrames = new Sprite[0];

        [Header("初始属性差异")]
        public List<StatModifier> modifiers = new List<StatModifier>();

        public Sprite PreviewSprite =>
            idleFrames != null && idleFrames.Length > 0 ? idleFrames[0] : null;

        public bool HasVisual =>
            idleFrames != null && idleFrames.Length > 0 &&
            runFrames != null && runFrames.Length > 0;
    }
}

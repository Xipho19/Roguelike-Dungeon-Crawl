using System.Collections.Generic;
using Roguelike.Characters;
using Roguelike.Items;
using UnityEditor;
using UnityEngine;

namespace Roguelike.EditorTools
{
    /// <summary>
    /// 生成三个可玩角色资产（骑士 / 精灵 / 巫师）。
    /// 菜单：Tools / Roguelike / 角色 / 生成角色资产
    ///
    /// 幂等：重复执行会更新已有资产，不会产生重复文件。
    /// 外观帧来自 0x72 地牢包 frames/anim 下已切好的 4 帧序列，
    /// 受击帧来自 characters 目录的单帧 hit PNG。
    /// </summary>
    public static class CharacterAssetFactory
    {
        public const string CharacterFolder = "Assets/Resources/Characters";

        [MenuItem("Tools/Roguelike/角色/生成角色资产")]
        public static void Rebuild()
        {
            EnsureFolder(CharacterFolder);

            Create(
                "Character_Knight",
                "knight",
                "骑士",
                "均衡的近战冒险者，攻守都没有短板。",
                new Color(0.93f, 0.76f, 0.42f, 1f),
                ThirdPartySprites.LoadFrames("frames/anim/knight_idle", 4),
                ThirdPartySprites.LoadFrames("frames/anim/knight_run", 4),
                ThirdPartySprites.Load("characters/knight_m_hit_anim.png"),
                1);

            Create(
                "Character_Elf",
                "elf",
                "精灵",
                "轻盈敏捷的游侠，移动与弹速更快，但更脆弱。",
                new Color(0.45f, 0.90f, 0.55f, 1f),
                ThirdPartySprites.LoadFrames("frames/anim/elf_idle", 4),
                ThirdPartySprites.LoadFrames("frames/anim/elf_run", 4),
                ThirdPartySprites.Load("characters/elf_m_hit_anim.png"),
                2,
                Mod(StatType.MaxHealth, StatOp.Add, -1f),
                Mod(StatType.MoveSpeed, StatOp.Multiply, 1.15f),
                Mod(StatType.TearSpeed, StatOp.Multiply, 1.08f));

            Create(
                "Character_Wizard",
                "wizard",
                "巫师",
                "驾驭奥术的施法者，伤害更高，但生命更少。",
                new Color(0.62f, 0.55f, 0.98f, 1f),
                ThirdPartySprites.LoadFrames("frames/anim/wizard_idle", 4),
                ThirdPartySprites.LoadFrames("frames/anim/wizard_run", 4),
                ThirdPartySprites.Load("characters/wizzart_m_hit_anim.png"),
                3,
                Mod(StatType.MaxHealth, StatOp.Add, -1f),
                Mod(StatType.Damage, StatOp.Multiply, 1.25f));

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Character] 已生成角色资产：{CharacterFolder}");
        }

        private static void Create(
            string fileName,
            string id,
            string displayName,
            string description,
            Color accentColor,
            Sprite[] idleFrames,
            Sprite[] runFrames,
            Sprite hitFrame,
            int sortOrder,
            params StatModifier[] modifiers)
        {
            string path = $"{CharacterFolder}/{fileName}.asset";

            var character = AssetDatabase.LoadAssetAtPath<CharacterDefinition>(path);
            bool created = character == null;
            if (created) character = ScriptableObject.CreateInstance<CharacterDefinition>();

            character.id = id;
            character.displayName = displayName;
            character.description = description;
            character.accentColor = accentColor;
            character.sortOrder = sortOrder;
            character.idleFrames = idleFrames ?? new Sprite[0];
            character.runFrames = runFrames ?? new Sprite[0];
            character.hitFrames = hitFrame != null ? new[] { hitFrame } : new Sprite[0];
            character.modifiers = new List<StatModifier>(modifiers);

            if (created) AssetDatabase.CreateAsset(character, path);
            else EditorUtility.SetDirty(character);

            if (idleFrames == null || idleFrames.Length == 0 ||
                idleFrames[0] == null || runFrames == null || runFrames.Length == 0 ||
                runFrames[0] == null)
            {
                Debug.LogWarning($"[Character] {displayName} 缺少外观帧，请检查 frames/anim 切片。");
            }
        }

        private static StatModifier Mod(StatType stat, StatOp op, float value) =>
            new StatModifier(stat, op, value);

        private static void EnsureFolder(string path)
        {
            string[] parts = path.Split('/');
            string current = parts[0];

            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}

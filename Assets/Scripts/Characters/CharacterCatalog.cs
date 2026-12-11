using System.Collections.Generic;
using UnityEngine;

namespace Roguelike.Characters
{
    /// <summary>
    /// 运行时可玩角色目录：从 Resources/Characters 读取全部 CharacterDefinition。
    /// 选择界面与 RunManager 都通过这里取角色，避免场景里手动挂引用。
    /// </summary>
    public static class CharacterCatalog
    {
        public const string ResourceFolder = "Characters";
        public const string DefaultId = "knight";

        private static CharacterDefinition[] _all;

        public static IReadOnlyList<CharacterDefinition> All
        {
            get
            {
                EnsureLoaded();
                return _all;
            }
        }

        public static CharacterDefinition Default => Find(DefaultId) ?? FirstValid();

        public static CharacterDefinition Find(string id)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(id)) return null;

            for (int i = 0; i < _all.Length; i++)
            {
                if (_all[i] != null && _all[i].id == id)
                    return _all[i];
            }

            return null;
        }

        public static CharacterDefinition Resolve(string id) => Find(id) ?? Default;

        public static void Reload()
        {
            _all = null;
        }

        private static void EnsureLoaded()
        {
            if (_all != null) return;

            CharacterDefinition[] loaded =
                Resources.LoadAll<CharacterDefinition>(ResourceFolder);
            System.Array.Sort(loaded, (a, b) =>
            {
                if (a == null) return 1;
                if (b == null) return -1;
                int order = a.sortOrder.CompareTo(b.sortOrder);
                return order != 0 ? order : string.CompareOrdinal(a.id, b.id);
            });
            _all = loaded;
        }

        private static CharacterDefinition FirstValid()
        {
            for (int i = 0; i < _all.Length; i++)
            {
                if (_all[i] != null) return _all[i];
            }

            return null;
        }
    }
}

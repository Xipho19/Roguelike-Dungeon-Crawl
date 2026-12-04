using Roguelike.Combat;
using UnityEditor;
using UnityEngine;

namespace Roguelike.EditorTools
{
    /// <summary>
    /// 六层 Boss 现已全部改用 sampler 单方向动画，
    /// 由各自的 BossVisualFactory 单独导入；这里保留菜单入口作为提示。
    /// </summary>
    public static class BossVisualFactory
    {
        [MenuItem("Tools/Roguelike/生成新 Boss 视觉资产")]
        public static void BuildAll()
        {
            Debug.Log("[Boss] 六层 Boss 均已使用 sampler 单方向动画，无需重建方向行走资产。");
        }

    }
}

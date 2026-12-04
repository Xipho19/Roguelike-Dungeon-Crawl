using Roguelike.Visual;
using UnityEngine;

namespace Roguelike.Weapons
{
    /// <summary>八件武器的枪口/挥砍/命中特效映射。</summary>
    public static class WeaponEffects
    {
        public struct ImpactStyle
        {
            public string sheet;
            public float scale;
            public Color color;
        }

        private static readonly Color StaffGreen = new Color(0.55f, 1f, 0.72f, 1f);
        private static readonly Color CrossbowBlue = new Color(0.72f, 0.92f, 1f, 1f);
        private static readonly Color EmberOrange = new Color(1f, 0.72f, 0.42f, 1f);
        private static readonly Color KatanaGold = new Color(1f, 0.86f, 0.5f, 1f);

        private static float AngleOf(Vector2 direction)
        {
            return Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        }

        /// <summary>开火瞬间的枪口/法杖特效；近战武器不走这里。</summary>
        public static void PlayFire(WeaponKind kind, Vector2 position, Vector2 direction)
        {
            float angle = AngleOf(direction);

            switch (kind)
            {
                case WeaponKind.Tears:
                    AnimatedEffect.Play("Flash", position, 1.8f, Color.white, angle);
                    break;
                case WeaponKind.Staff:
                    AnimatedEffect.Play("Magic1", position, 2.2f, StaffGreen, angle);
                    break;
                case WeaponKind.Rifle:
                    AnimatedEffect.Play("Gun1", position, 2.0f, Color.white, angle);
                    break;
                case WeaponKind.Shotgun:
                    AnimatedEffect.Play("Gun2", position, 2.6f, Color.white, angle);
                    break;
                case WeaponKind.Crossbow:
                    AnimatedEffect.Play("ArrowSpecial", position, 1.8f, CrossbowBlue, angle - 45f);
                    break;
                case WeaponKind.EmberStaff:
                    AnimatedEffect.Play("Fire2", position, 2.2f, EmberOrange, 0f);
                    break;
            }
        }

        /// <summary>近战终结技的大刀光；普通段仍使用武器原有的 slashFrames。</summary>
        public static void PlayMeleeFinisher(WeaponKind kind, Vector2 position, Vector2 direction)
        {
            float angle = AngleOf(direction);

            switch (kind)
            {
                case WeaponKind.Katana:
                    AnimatedEffect.Play("SlashSpecial2", position, 4.5f, Color.white, angle);
                    break;
                case WeaponKind.Waraxe:
                    AnimatedEffect.Play("SlashSpecial3", position, 5.0f, new Color(1f, 0.85f, 0.95f, 1f), angle);
                    break;
            }
        }

        public static ImpactStyle GetImpact(WeaponKind kind)
        {
            switch (kind)
            {
                case WeaponKind.Staff:
                    return new ImpactStyle { sheet = "HitSpecial1", scale = 2.0f, color = StaffGreen };
                case WeaponKind.Rifle:
                    return new ImpactStyle { sheet = "Hit1", scale = 1.5f, color = Color.white };
                case WeaponKind.Katana:
                    return new ImpactStyle { sheet = "HitSpecial1", scale = 2.0f, color = KatanaGold };
                case WeaponKind.Shotgun:
                    return new ImpactStyle { sheet = "Hit1", scale = 1.8f, color = Color.white };
                case WeaponKind.Crossbow:
                    return new ImpactStyle { sheet = "HitSpecial2", scale = 1.8f, color = CrossbowBlue };
                case WeaponKind.EmberStaff:
                    return new ImpactStyle { sheet = "Explosion1", scale = 3.0f, color = EmberOrange };
                case WeaponKind.Waraxe:
                    return new ImpactStyle { sheet = "HitSpecial1", scale = 2.2f, color = KatanaGold };
                default:
                    return new ImpactStyle { sheet = "Hit1", scale = 1.6f, color = Color.white };
            }
        }

        public static void PlayImpact(WeaponKind kind, Vector2 position)
        {
            ImpactStyle style = GetImpact(kind);
            AnimatedEffect.Play(style.sheet, position, style.scale, style.color, 0f);
        }
    }
}

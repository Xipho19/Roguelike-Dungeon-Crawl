using System.Collections.Generic;
using Roguelike.Audio;
using Roguelike.Dungeon;
using Roguelike.Player;
using Roguelike.Visual;
using UnityEngine;

namespace Roguelike.Combat
{
    public enum BossState
    {
        Intro,
        Chase,
        RadialWindup,
        SpiralFiring,
        MeleeWindup,
        TrinityStrike,
        SlamWindup,
        SummonWindup,
        VolleyWindup,
        LightningCast,
        HomingWindup,
        BlinkWindup,
    }

    /// <summary>
    /// Boss 基类：按楼层主题切换形象，并拥有六种自带动画攻击。
    ///
    /// 地牢炎鞭刑吏·莫尔甘：鞭刃横扫（播放自带攻击动画）
    /// 墓穴雷葬蜂皇·瓦兹兰：双段雷击（雷电压制）
    /// 黄金城金斧断魂·巴尔：黄金裂空斩（自带攻击动画）
    /// 下水道凝冰之息·维瑟拉：冰晶爆发（自带攻击动画）
    /// 遗迹刀狱机神·奥古斯：回旋双刃（自带攻击动画）
    /// 黑曜终焉黑翼·涅赫洛斯：三翼裁决（自带攻击动画）
    ///
    /// 所有 Boss 共用：追击、接触伤害、50% 血量进入二阶段、楼层成长。
    /// 最终层终焉黑翼·涅赫洛斯额外拥有 66% / 33% 两个转阶段点与第三阶段。
    /// </summary>
    public sealed class BossEnemy : Enemy
    {
        public static BossEnemy Active { get; private set; }

        [Header("Boss 攻击")]
        [SerializeField] private EnemyProjectile projectilePrefab;

        [Header("通用节奏")]
        [SerializeField] private float chaseDuration = 2f;
        [SerializeField] private float radialWindup = 0.5f;
        [SerializeField] private float projectileSpeed = 5f;
        [SerializeField] private float projectileLifetime = 4f;

        [Header("Boss 伤害")]
        [Tooltip("第 1 层所有直接攻击的伤害；之后每层 +1")]
        [SerializeField] private int baseFloorDamage = 3;

        private int _attackDamage = 3;

        public int CurrentAttackDamage => _attackDamage;

        [Header("刀狱机神·奥古斯：回旋双刃")]
        [Tooltip("第一段回旋在攻击动画中的时间比例")]
        [SerializeField, Range(0.05f, 0.9f)] private float ruinFirstHitRatio = 0.37f;

        [Tooltip("第二段遗迹风暴在攻击动画中的时间比例")]
        [SerializeField, Range(0.1f, 0.98f)] private float ruinSecondHitRatio = 0.86f;

        [SerializeField] private float ruinFirstRadius = 3.2f;
        [SerializeField] private float ruinSecondRadius = 4.4f;

        [Header("终焉黑翼·涅赫洛斯：三翼裁决")]
        [Tooltip("第一段三翼斩击在攻击动画中的时间比例")]
        [SerializeField, Range(0.05f, 0.9f)] private float trinityFirstHitRatio = 0.28f;

        [Tooltip("第二段冰晶柱在攻击动画中的时间比例")]
        [SerializeField, Range(0.1f, 0.98f)] private float trinitySecondHitRatio = 0.42f;

        [Tooltip("第三段深渊裂地在攻击动画中的时间比例")]
        [SerializeField, Range(0.15f, 0.99f)] private float trinityThirdHitRatio = 0.65f;

        [SerializeField] private float trinityWingRadius = 3.2f;
        [SerializeField] private float trinityColumnRadius = 3.8f;
        [SerializeField] private float trinityEruptionRadius = 4.6f;

        [Header("凝冰之息·维瑟拉：冰晶爆发")]
        [Tooltip("第一段冰晶在攻击动画中的时间比例")]
        [SerializeField, Range(0.05f, 0.9f)] private float frostFirstHitRatio = 0.34f;

        [Tooltip("第二段寒霜爆发在攻击动画中的时间比例")]
        [SerializeField, Range(0.1f, 0.98f)] private float frostSecondHitRatio = 0.65f;

        [SerializeField] private float frostStrikeRadius = 3.0f;
        [SerializeField] private float frostBurstRadius = 4.2f;

        [Header("炎鞭刑吏·莫尔甘：鞭刃横扫")]
        [Tooltip("近身鞭击的伤害半径")]
        [SerializeField] private float whipRadius = 3.0f;

        [Tooltip("第一段鞭击（第一次星爆）造成伤害的时刻占整段攻击动画的比例")]
        [SerializeField, Range(0.05f, 0.9f)] private float whipFirstHitRatio = 0.33f;

        [Tooltip("第二段鞭击（第二次星爆）造成伤害的时刻占整段攻击动画的比例")]
        [SerializeField, Range(0.1f, 0.95f)] private float whipHitRatio = 0.58f;

        [SerializeField] private float slamWindup = 0.8f;
        [SerializeField] private float slamRadius = 2.8f;
        [SerializeField] private Sprite slamSprite;

        [Header("Big Zombie：亡灵军团")]
        [SerializeField] private Enemy minionPrefab;
        [SerializeField] private int summonCount = 2;
        [SerializeField] private int maxSummons = 4;
        [SerializeField] private float summonWindup = 0.7f;

        [Header("雷葬蜂皇·瓦兹兰：双段雷击")]
        [Tooltip("第一段雷击在攻击动画中的时间比例（约第 8/35 帧）")]
        [SerializeField, Range(0.05f, 0.9f)] private float firstStrikeRatio = 0.23f;

        [Tooltip("第二段雷击在攻击动画中的时间比例（约第 24/35 帧）")]
        [SerializeField, Range(0.1f, 0.98f)] private float secondStrikeRatio = 0.69f;

        [Tooltip("第一段近身雷击的伤害半径")]
        [SerializeField] private float lightningFirstRadius = 3.2f;

        [Tooltip("第二段雷暴的伤害半径")]
        [SerializeField] private float lightningSecondRadius = 4.4f;

        [SerializeField] private int volleyCount = 5;
        [SerializeField] private float volleySpread = 50f;
        [SerializeField] private float volleySpeed = 4.5f;
        [SerializeField] private Color zombieProjectileTint = new Color(0.55f, 1f, 0.55f, 1f);

        [Header("金斧断魂·巴尔：黄金裂空斩")]
        [Tooltip("第一段斩击在攻击动画中的时间比例")]
        [SerializeField, Range(0.05f, 0.9f)] private float goldenFirstHitRatio = 0.32f;

        [Tooltip("第二段金焰旋风在攻击动画中的时间比例")]
        [SerializeField, Range(0.1f, 0.98f)] private float goldenSecondHitRatio = 0.82f;

        [SerializeField] private float goldenStrikeRadius = 3.0f;
        [SerializeField] private float goldenCycloneRadius = 4.2f;

        [Header("Big Demon：黄金城弹幕")]
        [SerializeField] private int spiralWaves = 3;
        [SerializeField] private int spiralBullets = 10;
        [SerializeField] private float spiralStep = 15f;
        [SerializeField] private float spiralWaveInterval = 0.22f;
        [SerializeField] private int homingCount = 3;
        [SerializeField] private float homingSpeed = 3.2f;
        [SerializeField] private float homingTurnSpeed = 140f;
        [SerializeField] private float homingLifetime = 4f;
        [SerializeField] private Color demonProjectileTint = new Color(1f, 0.55f, 0.25f, 1f);

        [Tooltip("血量低于该比例进入二阶段")]
        [SerializeField] private float phase2Threshold = 0.5f;

        [Header("楼层成长")]
        [Tooltip("每多少层额外增加 1 发环形/扇形弹幕")]
        [SerializeField] private int extraBulletEveryFloors = 2;

        [SerializeField] private int maxExtraBullets = 2;

        [Tooltip("每层弹速成长比例")]
        [SerializeField] private float projectileSpeedGrowthPerFloor = 0.04f;

        [SerializeField] private float maxProjectileSpeedBonus = 0.15f;

        [Header("Boss 形象")]
        [SerializeField] private Sprite[] ogreIdleFrames;
        [SerializeField] private Sprite[] ogreRunFrames;
        [SerializeField] private Sprite[] bigZombieIdleFrames;
        [SerializeField] private Sprite[] bigZombieRunFrames;
        [SerializeField] private Sprite[] bigDemonIdleFrames;
        [SerializeField] private Sprite[] bigDemonRunFrames;

        [Header("第 4-6 层 Boss 形象")]
        [SerializeField] private Sprite[] sewerTrollIdleFrames;
        [SerializeField] private Sprite[] sewerTrollRunFrames;
        [SerializeField] private Sprite[] ruinsGolemIdleFrames;
        [SerializeField] private Sprite[] ruinsGolemRunFrames;
        [SerializeField] private Sprite[] obsidianKingIdleFrames;
        [SerializeField] private Sprite[] obsidianKingRunFrames;

        private SpriteRenderer _body;
        private SpriteAnimator _animator;
        private readonly List<Enemy> _summons = new List<Enemy>();

        private static readonly Color FinalBossTint = new Color(0.68f, 0.4f, 1f, 1f);
        private static readonly Color GolemShockwaveTint = new Color(0.7f, 0.8f, 1f, 1f);

        private BossState _state = BossState.Intro;
        private FloorBossVisual _archetype = FloorBossVisual.BigDemon;
        private BossVisualDefinition _visualDefinition;
        private float _timer;
        private bool _phase2;
        private bool _phase3;
        private bool _isFinalBoss;
        private int _attackCounter;
        private float _actionHitTimer;
        private bool _actionHitPending;
        private float _firstStrikeTimer;
        private bool _firstStrikePending;
        private float _secondStrikeTimer;
        private bool _secondStrikePending;
        private float _thirdStrikeTimer;
        private bool _thirdStrikePending;
        private int _spiralWavesLeft;
        private int _spiralIndex;
        private float _spiralTimer;
        private int _floorIndex = 1;
        private int _whipHitGroup;
        private static int _nextHitGroup = 1;

        public BossState CurrentState => _state;
        public bool IsPhase2 => _phase2;
        public bool IsPhase3 => _phase3;
        public bool IsFinalBoss => _isFinalBoss;
        public int CurrentPhase => _phase3 ? 3 : (_phase2 ? 2 : 1);
        public int PhaseCount => _isFinalBoss ? 3 : 2;
        public FloorBossVisual Archetype => _archetype;

        public string DisplayName
        {
            get
            {
                if (_visualDefinition != null &&
                    !string.IsNullOrEmpty(_visualDefinition.displayName))
                    return _visualDefinition.displayName;

                switch (_archetype)
                {
                    case FloorBossVisual.Ogre: return "炎鞭刑吏·莫尔甘";
                    case FloorBossVisual.BigZombie: return "雷葬蜂皇·瓦兹兰";
                    case FloorBossVisual.BigDemon: return "金斧断魂·巴尔";
                    case FloorBossVisual.SewerTroll: return "凝冰之息·维瑟拉";
                    case FloorBossVisual.RuinsGolem: return "刀狱机神·奥古斯";
                    case FloorBossVisual.ObsidianKing: return "终焉黑翼·涅赫洛斯";
                    default: return "地牢 Boss";
                }
            }
        }

        public string BossSubtitle
        {
            get
            {
                if (_visualDefinition != null &&
                    !string.IsNullOrEmpty(_visualDefinition.subtitle))
                    return _visualDefinition.subtitle;

                if (_isFinalBoss) return "三翼裁决与深渊裂地";
                switch (_archetype)
                {
                    case FloorBossVisual.Ogre: return "魔焰鞭刃与爆炎";
                    case FloorBossVisual.BigZombie: return "冰雷法阵与雷光";
                    case FloorBossVisual.BigDemon: return "黄金裂空斩与金焰旋风";
                    case FloorBossVisual.SewerTroll: return "冰晶风暴与寒霜爆发";
                    case FloorBossVisual.RuinsGolem: return "回旋双刃与遗迹风暴";
                    case FloorBossVisual.ObsidianKing: return "三翼裁决与深渊裂地";
                    default: return string.Empty;
                }
            }
        }

        public string PhaseLabel
        {
            get
            {
                if (_phase3) return "最终阶段";
                if (_phase2) return _isFinalBoss ? "第二阶段" : "狂暴阶段";
                return _isFinalBoss ? "第一阶段" : string.Empty;
            }
        }

        public string HudTitle
        {
            get
            {
                string title = $"◆ {DisplayName} ◆";
                return string.IsNullOrEmpty(PhaseLabel) ? title : $"{title}  ·  {PhaseLabel}";
            }
        }

        /// <summary>血量/移速由生成方按楼层缩放；这里只记录层数用于攻击成长。</summary>
        public void ApplyFloorScaling(int floor)
        {
            _floorIndex = Mathf.Max(1, floor);
            _attackDamage = Mathf.Max(1, baseFloorDamage + (_floorIndex - 1));
            SetContactDamage(_attackDamage);
        }

        /// <summary>最终层 Boss 额外获得第三阶段与更大体型。</summary>
        public void SetFinalBoss(bool isFinal)
        {
            _isFinalBoss = isFinal;
            if (!isFinal) _phase3 = false;
        }

        /// <summary>按楼层主题切换 Boss 的形象与攻击风格；行为由 _archetype 决定。</summary>
        public void SetVisual(FloorBossVisual visual)
        {
            _archetype = visual;

            if (_body == null) _body = GetComponentInChildren<SpriteRenderer>();
            if (_animator == null) _animator = GetComponent<SpriteAnimator>();
            if (_animator == null) return;

            BossVisualDefinition definition =
                Resources.Load<BossVisualDefinition>($"BossVisuals/{visual}");
            if (definition != null)
            {
                _visualDefinition = definition;
                float definitionScale = definition.visualScale * (_isFinalBoss ? 1.18f : 1f);
                if (_body != null && _body.transform != transform)
                    _body.transform.localScale = new Vector3(definitionScale, definitionScale, 1f);

                _animator.ConfigureDirectional(
                    definition.idleDown,
                    definition.runDown,
                    definition.idleSide,
                    definition.runSide,
                    definition.idleUp,
                    definition.runUp);
                _animator.SetFrameRates(definition.idleFps, definition.runFps);
                return;
            }

            _visualDefinition = null;
            Sprite[] idle;
            Sprite[] run;
            float visualScale = _isFinalBoss ? 1.18f : 1f;

            switch (visual)
            {
                case FloorBossVisual.Ogre:
                    idle = ogreIdleFrames;
                    run = ogreRunFrames;
                    break;
                case FloorBossVisual.BigZombie:
                    idle = bigZombieIdleFrames;
                    run = bigZombieRunFrames;
                    break;
                case FloorBossVisual.SewerTroll:
                    idle = sewerTrollIdleFrames;
                    run = sewerTrollRunFrames;
                    break;
                case FloorBossVisual.RuinsGolem:
                    idle = ruinsGolemIdleFrames;
                    run = ruinsGolemRunFrames;
                    break;
                case FloorBossVisual.ObsidianKing:
                    idle = obsidianKingIdleFrames;
                    run = obsidianKingRunFrames;
                    break;
                default:
                    idle = bigDemonIdleFrames;
                    run = bigDemonRunFrames;
                    break;
            }

            if (_body != null && _body.transform != transform)
                _body.transform.localScale = new Vector3(visualScale, visualScale, 1f);

            if (idle == null || idle.Length == 0) return;
            _animator.Configure(idle, run);
        }

        private int FloorBulletBonus =>
            extraBulletEveryFloors <= 0
                ? 0
                : Mathf.Clamp((_floorIndex - 1) / extraBulletEveryFloors, 0, Mathf.Max(0, maxExtraBullets));

        private float FloorProjectileSpeedScale =>
            1f + Mathf.Clamp(
                projectileSpeedGrowthPerFloor * Mathf.Max(0, _floorIndex - 1),
                0f,
                Mathf.Max(0f, maxProjectileSpeedBonus));

        private int PhaseBulletBonus => _phase3 ? 4 : (_phase2 ? 2 : 0);
        private int PhaseExtraSummons => _phase3 ? 2 : (_phase2 ? 1 : 0);
        private float PhaseWindupScale => _phase3 ? 0.65f : (_phase2 ? 0.8f : 1f);

        protected override void OnEnable()
        {
            base.OnEnable();
            Active = this;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (Active == this) Active = null;
        }

        protected override void Start()
        {
            base.Start();

            if (projectilePrefab == null)
                projectilePrefab = Resources.Load<EnemyProjectile>("Combat/EnemyProjectile");

            if (_animator == null) _animator = GetComponent<SpriteAnimator>();
            _body = GetComponentInChildren<SpriteRenderer>();
            _state = BossState.Intro;
            _timer = 0.8f;
        }

        public override void Initialize(
            float health,
            float speed,
            float scale,
            Color tint,
            bool isBoss,
            DungeonFlowController flow,
            bool playSpawnAnimation = true)
        {
            base.Initialize(health, speed, scale, tint, isBoss, flow, playSpawnAnimation);

            _state = BossState.Intro;
            _timer = 0.8f;
            _phase2 = false;
            _phase3 = false;
            _attackCounter = 0;
            _actionHitPending = false;
            _actionHitTimer = 0f;
            ClearLightningStrikes();
            _spiralWavesLeft = 0;
            _summons.Clear();
        }

        private void ClearLightningStrikes()
        {
            _firstStrikePending = false;
            _secondStrikePending = false;
            _thirdStrikePending = false;
            _firstStrikeTimer = 0f;
            _secondStrikeTimer = 0f;
            _thirdStrikeTimer = 0f;
        }

        protected override void OnCombatStarted()
        {
            base.OnCombatStarted();

            _state = BossState.Intro;
            _timer = 0.8f;
            _attackCounter = 0;
            _actionHitPending = false;
            _actionHitTimer = 0f;
            ClearLightningStrikes();
            _spiralWavesLeft = 0;
            _rb.linearVelocity = Vector2.zero;

            CombatDebugHud hud = FindFirstObjectByType<CombatDebugHud>();
            if (hud != null)
                hud.ShowToast($"◆ {DisplayName} ◆\n{BossSubtitle}", 2.6f);
        }

        protected override void FixedUpdate()
        {
            if (IsDead || _rb == null) return;

            // 玩家进入 Boss 房之前站在场地中央待机
            if (!CombatActive)
            {
                _rb.linearVelocity = Vector2.zero;
                return;
            }

            if (_target == null) return;

            float firstThreshold = _isFinalBoss ? 0.66f : phase2Threshold;
            if (!_phase2 && Health <= MaxHealth * firstThreshold)
                EnterPhase2();
            else if (_isFinalBoss && _phase2 && !_phase3 && Health <= MaxHealth * 0.33f)
                EnterPhase3();

            _timer -= Time.fixedDeltaTime;

            switch (_state)
            {
                case BossState.Intro:
                    _rb.linearVelocity = Vector2.zero;
                    if (_timer <= 0f) EnterChase();
                    break;

                case BossState.Chase:
                    MoveTowardTarget();
                    if (_timer <= 0f) ChooseAttack();
                    break;

                case BossState.RadialWindup:
                    _rb.linearVelocity = Vector2.zero;
                    if (_timer <= 0f) BeginSpiral();
                    break;

                case BossState.SpiralFiring:
                    _rb.linearVelocity = Vector2.zero;
                    UpdateSpiral();
                    break;

                case BossState.MeleeWindup:
                    _rb.linearVelocity = Vector2.zero;
                    if (_actionHitPending)
                    {
                        _actionHitTimer -= Time.fixedDeltaTime;
                        if (_actionHitTimer <= 0f)
                        {
                            _actionHitPending = false;
                            PerformMeleeBurst();
                        }
                    }
                    if (_secondStrikePending)
                    {
                        _secondStrikeTimer -= Time.fixedDeltaTime;
                        if (_secondStrikeTimer <= 0f)
                        {
                            _secondStrikePending = false;
                            PerformSecondBurst();
                        }
                    }
                    if (_timer <= 0f) EnterChase();
                    break;

                case BossState.TrinityStrike:
                    _rb.linearVelocity = Vector2.zero;
                    UpdateTrinityStrikes();
                    if (_timer <= 0f) EnterChase();
                    break;

                case BossState.SlamWindup:
                    _rb.linearVelocity = Vector2.zero;
                    if (_timer <= 0f)
                    {
                        PerformSlam();
                        EnterChase();
                    }
                    break;

                case BossState.SummonWindup:
                    _rb.linearVelocity = Vector2.zero;
                    if (_timer <= 0f)
                    {
                        PerformSummon();
                        EnterChase();
                    }
                    break;

                case BossState.VolleyWindup:
                    _rb.linearVelocity = Vector2.zero;
                    if (_timer <= 0f)
                    {
                        FireVolley();
                        EnterChase();
                    }
                    break;

                case BossState.LightningCast:
                    _rb.linearVelocity = Vector2.zero;
                    UpdateLightningStrikes();
                    if (_timer <= 0f) EnterChase();
                    break;

                case BossState.HomingWindup:
                    _rb.linearVelocity = Vector2.zero;
                    if (_timer <= 0f)
                    {
                        FireHomingOrbs();
                        EnterChase();
                    }
                    break;

                case BossState.BlinkWindup:
                    _rb.linearVelocity = Vector2.zero;
                    if (_timer <= 0f)
                    {
                        PerformBlink();
                        EnterChase();
                    }
                    break;
            }

            ClampBossToRoom();
        }

        /// <summary>大体积 Boss 的精灵不能伸进墙体：按当前 Sprite 尺寸把根节点夹在房间内。</summary>
        private void ClampBossToRoom()
        {
            if (_rb == null || _body == null || Room == null) return;

            Bounds bounds = _body.bounds;
            Rect interior = Room.InteriorRect;
            Vector2 position = _rb.position;

            // 攻击动画可能带很大的斩击/火焰特效；有单独配置时按身体尺寸夹紧，
            // 避免 Boss 因为特效包围盒变大而被推到房间底部。
            float bodyWidth = _visualDefinition != null && _visualDefinition.clampWidth > 0f
                ? _visualDefinition.clampWidth
                : bounds.size.x;
            float bodyHeight = _visualDefinition != null && _visualDefinition.clampHeight > 0f
                ? _visualDefinition.clampHeight
                : bounds.size.y;

            float halfWidth = bodyWidth * 0.5f;
            float fullHeight = bodyHeight;
            float minX = interior.xMin + halfWidth;
            float maxX = interior.xMax - halfWidth;
            float minY = interior.yMin;
            float maxY = interior.yMax - fullHeight;

            if (maxX < minX) position.x = interior.center.x;
            else position.x = Mathf.Clamp(position.x, minX, maxX);

            if (maxY < minY) position.y = minY;
            else position.y = Mathf.Clamp(position.y, minY, maxY);

            if (position == _rb.position) return;

            _rb.position = position;
            transform.position = new Vector3(position.x, position.y, transform.position.z);
        }

        private void MoveTowardTarget()
        {
            Vector2 toTarget = (Vector2)_target.position - _rb.position;
            Vector2 direction = toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : Vector2.zero;
            _rb.linearVelocity = GetSteeredDirection(direction) * moveSpeed;
        }

        private void EnterChase()
        {
            _state = BossState.Chase;
            _timer = _phase3 ? chaseDuration * 0.5f : (_phase2 ? chaseDuration * 0.7f : chaseDuration);
        }

        private void ChooseAttack()
        {
            _attackCounter++;
            _rb.linearVelocity = Vector2.zero;

            if (_isFinalBoss)
            {
                ChooseFinalAttack();
                return;
            }

            switch (_archetype)
            {
                case FloorBossVisual.Ogre:
                case FloorBossVisual.SewerTroll:
                    ChooseOgreAttack();
                    break;
                case FloorBossVisual.BigZombie:
                    ChooseZombieAttack();
                    break;
                case FloorBossVisual.RuinsGolem:
                    ChooseGolemAttack();
                    break;
                case FloorBossVisual.BigDemon:
                case FloorBossVisual.ObsidianKing:
                    ChooseDemonAttack();
                    break;
                default:
                    ChooseDemonAttack();
                    break;
            }
        }

        /// <summary>终焉黑翼·涅赫洛斯：只播放自带的 32 帧三翼裁决。</summary>
        private void ChooseFinalAttack()
        {
            StartTrinityStrike();
        }

        /// <summary>三翼裁决：三翼斩击、冰晶柱、深渊裂地三段结算。</summary>
        private void StartTrinityStrike()
        {
            Sprite[] frames = _visualDefinition != null ? _visualDefinition.attackFrames : null;
            float fps = _visualDefinition != null && _visualDefinition.attackFps > 0f
                ? _visualDefinition.attackFps
                : 15f;
            float duration = frames != null && frames.Length > 0
                ? frames.Length / fps
                : 1.6f;

            _state = BossState.TrinityStrike;
            _timer = duration;
            _firstStrikePending = true;
            _secondStrikePending = true;
            _thirdStrikePending = true;
            _firstStrikeTimer = duration * trinityFirstHitRatio;
            _secondStrikeTimer = duration * trinitySecondHitRatio;
            _thirdStrikeTimer = duration * trinityThirdHitRatio;
            _actionHitPending = false;
            _rb.linearVelocity = Vector2.zero;
            FlashColor(new Color(0.72f, 0.4f, 1f, 1f));

            if (_animator != null && frames != null && frames.Length > 0)
                _animator.PlayAction(frames, fps);
        }

        private void StartSpiralWindup()
        {
            _state = BossState.RadialWindup;
            _timer = _phase3 ? radialWindup * 0.55f : (_phase2 ? radialWindup * 0.7f : radialWindup);
            FlashColor(_isFinalBoss ? FinalBossTint : new Color(1f, 0.55f, 0.2f, 1f));
        }

        private void StartVolleyWindup()
        {
            _state = BossState.VolleyWindup;
            _timer = _phase3 ? 0.3f : (_phase2 ? 0.38f : 0.45f);
            FlashColor(_isFinalBoss ? new Color(0.82f, 0.55f, 1f, 1f) : new Color(0.65f, 1f, 0.6f, 1f));
        }

        private void StartHomingWindup()
        {
            _state = BossState.HomingWindup;
            _timer = _phase3 ? 0.34f : (_phase2 ? 0.42f : 0.5f);
            FlashColor(_isFinalBoss ? FinalBossTint : new Color(1f, 0.3f, 0.2f, 1f));
        }

        private void StartBlinkWindup()
        {
            _state = BossState.BlinkWindup;
            _timer = _phase3 ? 0.22f : 0.32f;
            FlashColor(_isFinalBoss || _archetype == FloorBossVisual.ObsidianKing
                ? FinalBossTint
                : new Color(1f, 0.55f, 0.2f, 1f));
        }

        private void StartSummonWindup()
        {
            if (!CanSummon())
            {
                StartVolleyWindup();
                return;
            }

            _state = BossState.SummonWindup;
            _timer = _phase3 ? summonWindup * 0.75f : summonWindup;
            FlashColor(FinalBossTint);
        }

        // ---------- 地牢莫尔甘：鞭刃横扫；下水道维瑟拉：冰晶爆发 ----------

        private void ChooseOgreAttack()
        {
            if (_archetype == FloorBossVisual.SewerTroll)
            {
                StartFrostBurst();
                return;
            }

            // 莫尔甘只使用自带的鞭刃横扫。
            StartWhipAttack();
        }

        /// <summary>播放莫尔甘自带的 29 帧鞭刃横扫；两次星爆帧各结算一次近身伤害。</summary>
        private void StartWhipAttack()
        {
            Sprite[] frames = _visualDefinition != null ? _visualDefinition.attackFrames : null;
            float fps = _visualDefinition != null && _visualDefinition.attackFps > 0f
                ? _visualDefinition.attackFps
                : 18f;
            float duration = frames != null && frames.Length > 0
                ? frames.Length / fps
                : 0.8f;

            _state = BossState.MeleeWindup;
            _timer = duration;
            _whipHitGroup = _nextHitGroup++;
            if (_nextHitGroup <= 0) _nextHitGroup = 1;
            _actionHitPending = true;
            _actionHitTimer = duration * whipFirstHitRatio;
            _secondStrikePending = true;
            _secondStrikeTimer = duration * whipHitRatio;
            _firstStrikePending = false;
            _rb.linearVelocity = Vector2.zero;
            FlashColor(new Color(1f, 0.6f, 0.2f, 1f));

            if (_animator != null && frames != null && frames.Length > 0)
                _animator.PlayAction(frames, fps);
        }

        /// <summary>播放维瑟拉自带的 21 帧冰晶爆发，两段寒霜分别结算。</summary>
        private void StartFrostBurst()
        {
            Sprite[] frames = _visualDefinition != null ? _visualDefinition.attackFrames : null;
            float fps = _visualDefinition != null && _visualDefinition.attackFps > 0f
                ? _visualDefinition.attackFps
                : 15f;
            float duration = frames != null && frames.Length > 0
                ? frames.Length / fps
                : 1.1f;

            _state = BossState.MeleeWindup;
            _timer = duration;
            _actionHitPending = true;
            _actionHitTimer = duration * frostFirstHitRatio;
            _secondStrikePending = true;
            _secondStrikeTimer = duration * frostSecondHitRatio;
            _firstStrikePending = false;
            _rb.linearVelocity = Vector2.zero;
            FlashColor(new Color(0.55f, 0.9f, 1f, 1f));

            if (_animator != null && frames != null && frames.Length > 0)
                _animator.PlayAction(frames, fps);
        }

        private void PerformWhipAttack()
        {
            if (_target == null) return;

            float radius = whipRadius + (_phase3 ? 0.8f : (_phase2 ? 0.4f : 0f));
            PlayerHealth health = _target.GetComponentInParent<PlayerHealth>();
            if (health != null && Vector2.Distance(_rb.position, _target.position) <= radius)
                health.TryDamageFromHitGroup(_attackDamage, _whipHitGroup);

            AudioService.Play("explosion", 0.65f);
            FlashColor(new Color(1f, 0.5f, 0.18f, 1f));
        }

        private void PerformMeleeBurst()
        {
            if (_archetype == FloorBossVisual.BigDemon)
                PerformGoldenStrike(goldenStrikeRadius);
            else if (_archetype == FloorBossVisual.SewerTroll)
                PerformFrostStrike(frostStrikeRadius);
            else if (_archetype == FloorBossVisual.RuinsGolem)
                PerformRuinStrike(ruinFirstRadius);
            else
                PerformWhipAttack();
        }

        private void PerformGoldenStrike(float radius)
        {
            if (_target == null) return;

            PlayerHealth health = _target.GetComponentInParent<PlayerHealth>();
            if (health != null && Vector2.Distance(_rb.position, _target.position) <= radius)
                health.TryDamage(_attackDamage);

            AudioService.Play("explosion", 0.7f);
            FlashColor(new Color(1f, 0.85f, 0.35f, 1f));
        }

        private void PerformSecondBurst()
        {
            if (_archetype == FloorBossVisual.BigDemon)
                PerformGoldenStrike(goldenCycloneRadius);
            else if (_archetype == FloorBossVisual.SewerTroll)
                PerformFrostStrike(frostBurstRadius);
            else if (_archetype == FloorBossVisual.RuinsGolem)
                PerformRuinStrike(ruinSecondRadius);
            else
                PerformWhipAttack();
        }

        private void PerformFrostStrike(float radius)
        {
            if (_target == null) return;

            PlayerHealth health = _target.GetComponentInParent<PlayerHealth>();
            if (health != null && Vector2.Distance(_rb.position, _target.position) <= radius)
                health.TryDamage(_attackDamage);

            AudioService.Play("explosion", 0.7f);
            FlashColor(new Color(0.55f, 0.9f, 1f, 1f));
        }

        private void PerformRuinStrike(float radius)
        {
            if (_target == null) return;

            PlayerHealth health = _target.GetComponentInParent<PlayerHealth>();
            if (health != null && Vector2.Distance(_rb.position, _target.position) <= radius)
                health.TryDamage(_attackDamage);

            AudioService.Play("explosion", 0.7f);
            FlashColor(new Color(0.55f, 0.9f, 0.8f, 1f));
        }

        private void PerformSlam()
        {
            float radius = slamRadius + (_phase3 ? 1f : (_phase2 ? 0.6f : 0f));
            AudioService.Play("explosion", 0.8f);
            ExplosionFlash.Spawn(_rb.position, slamSprite, radius, 0.35f);
            Color slamFlash = _archetype == FloorBossVisual.RuinsGolem
                ? new Color(0.72f, 0.8f, 1f, 1f)
                : new Color(1f, 0.3f, 0.2f, 1f);
            FlashColor(slamFlash);

            if (_target == null) return;

            PlayerHealth health = _target.GetComponentInParent<PlayerHealth>();
            if (health != null && Vector2.Distance(_rb.position, _target.position) <= radius)
                health.TryDamage(_attackDamage);

            // 每个 Boss 的震地都有不同后续：
            // 下水道巨魔喷毒液，遗迹守卫甩出石弹环；莫尔甘只保留 cast 动画的火焰爆发。
            if (_isFinalBoss)
            {
                FireRing(10 + FloorBulletBonus, 0f, FinalBossTint);
                AudioService.Play("bookFlip2", 0.55f);
            }
            else if (_archetype == FloorBossVisual.RuinsGolem)
            {
                FireRing(8 + FloorBulletBonus, 0f, GolemShockwaveTint);
                AudioService.Play("bookFlip2", 0.45f);
            }
        }

        // ---------- 刀狱机神·奥古斯：回旋双刃 ----------

        private void ChooseGolemAttack()
        {
            StartRuinCleave();
        }

        /// <summary>播放奥古斯自带的 40 帧回旋双刃，两段风暴分别结算。</summary>
        private void StartRuinCleave()
        {
            Sprite[] frames = _visualDefinition != null ? _visualDefinition.attackFrames : null;
            float fps = _visualDefinition != null && _visualDefinition.attackFps > 0f
                ? _visualDefinition.attackFps
                : 15f;
            float duration = frames != null && frames.Length > 0
                ? frames.Length / fps
                : 1.8f;

            _state = BossState.MeleeWindup;
            _timer = duration;
            _actionHitPending = true;
            _actionHitTimer = duration * ruinFirstHitRatio;
            _secondStrikePending = true;
            _secondStrikeTimer = duration * ruinSecondHitRatio;
            _firstStrikePending = false;
            _thirdStrikePending = false;
            _rb.linearVelocity = Vector2.zero;
            FlashColor(new Color(0.55f, 0.9f, 0.8f, 1f));

            if (_animator != null && frames != null && frames.Length > 0)
                _animator.PlayAction(frames, fps);
        }

        // ---------- 雷葬蜂皇·瓦兹兰：双段雷击 ----------

        private void ChooseZombieAttack()
        {
            // 只使用自带的 35 帧双段雷击；不再召唤亡者。
            if (_visualDefinition != null &&
                _visualDefinition.attackFrames != null &&
                _visualDefinition.attackFrames.Length > 0)
            {
                StartLightningCast();
                return;
            }

            // 兜底：未配置动作帧时仍使用近身雷暴，不发射弹幕。
            _state = BossState.LightningCast;
            _timer = 0.45f;
            _firstStrikePending = true;
            _firstStrikeTimer = 0.2f;
            _secondStrikePending = false;
            FlashColor(new Color(0.55f, 0.85f, 1f, 1f));
        }

        /// <summary>播放瓦兹兰自带的 35 帧雷击：两段近身雷暴，不发射弹幕。</summary>
        private void StartLightningCast()
        {
            Sprite[] frames = _visualDefinition != null ? _visualDefinition.attackFrames : null;
            float fps = _visualDefinition != null && _visualDefinition.attackFps > 0f
                ? _visualDefinition.attackFps
                : 15f;
            float duration = frames != null && frames.Length > 0
                ? frames.Length / fps
                : 1.4f;

            _state = BossState.LightningCast;
            _timer = duration;
            _firstStrikePending = true;
            _secondStrikePending = true;
            _firstStrikeTimer = duration * firstStrikeRatio;
            _secondStrikeTimer = duration * secondStrikeRatio;
            _rb.linearVelocity = Vector2.zero;
            FlashColor(new Color(0.55f, 0.85f, 1f, 1f));

            if (_animator != null && frames != null && frames.Length > 0)
                _animator.PlayAction(frames, fps);
        }

        private void UpdateLightningStrikes()
        {
            if (_firstStrikePending)
            {
                _firstStrikeTimer -= Time.fixedDeltaTime;
                if (_firstStrikeTimer <= 0f)
                {
                    _firstStrikePending = false;
                    PerformLightningBurst(lightningFirstRadius);
                }
            }

            if (!_secondStrikePending) return;

            _secondStrikeTimer -= Time.fixedDeltaTime;
            if (_secondStrikeTimer > 0f) return;

            _secondStrikePending = false;
            PerformLightningBurst(lightningSecondRadius);
        }

        /// <summary>以 Boss 为中心的近身雷暴，替代原来的扇形/环形弹幕。</summary>
        private void PerformLightningBurst(float radius)
        {
            if (_target != null)
            {
                PlayerHealth health = _target.GetComponentInParent<PlayerHealth>();
                if (health != null && Vector2.Distance(_rb.position, _target.position) <= radius)
                    health.TryDamage(_attackDamage);
            }

            AudioService.Play("explosion", 0.75f);
            FlashColor(new Color(0.55f, 0.85f, 1f, 1f));
        }

        private bool CanSummon()
        {
            if (minionPrefab == null) return false;

            CleanupSummons();
            return _summons.Count < maxSummons + PhaseExtraSummons;
        }

        private void CleanupSummons()
        {
            for (int i = _summons.Count - 1; i >= 0; i--)
                if (_summons[i] == null) _summons.RemoveAt(i);
        }

        private void PerformSummon()
        {
            if (minionPrefab == null) return;

            CleanupSummons();

            int cap = maxSummons + PhaseExtraSummons;
            int wanted = Mathf.Max(1, summonCount + PhaseExtraSummons);
            int count = Mathf.Min(wanted, Mathf.Max(0, cap - _summons.Count));
            if (count <= 0) return;

            float baseAngle = Random.Range(0f, 360f);
            float step = 360f / Mathf.Max(1, count);

            for (int i = 0; i < count; i++)
            {
                float angle = (baseAngle + i * step) * Mathf.Deg2Rad;
                Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 1.5f;
                Vector2 position = ClampToRoom(_rb.position + offset);

                Enemy minion = Instantiate(minionPrefab, position, Quaternion.identity, transform.parent);
                minion.name = "BossSummon";
                if (minion.Room == null) minion.SetRoom(Room);

                Color summonTint = new Color(0.7f, 1f, 0.7f, 1f);
                minion.Initialize(1f, 2.4f, 0.9f, summonTint, false, _flow);
                minion.ActivateCombat();

                if (_flow != null) _flow.RegisterEnemy(minion);
                _summons.Add(minion);
            }

            AudioService.Play("bookOpen", 0.7f);
            FlashColor(_isFinalBoss ? FinalBossTint : new Color(0.55f, 1f, 0.55f, 1f));
            FireRing(5 + FloorBulletBonus, 0f, _isFinalBoss
                ? FinalBossTint
                : new Color(0.55f, 1f, 0.55f, 1f));
        }

        private Vector2 ClampToRoom(Vector2 point)
        {
            RoomView room = Room;
            if (room == null) return point;

            Rect interior = room.InteriorRect;
            point.x = Mathf.Clamp(point.x, interior.xMin + 0.8f, interior.xMax - 0.8f);
            point.y = Mathf.Clamp(point.y, interior.yMin + 0.8f, interior.yMax - 0.8f);
            return point;
        }

        private void FireVolley()
        {
            if (projectilePrefab == null || _target == null) return;

            int count = Mathf.Max(1, volleyCount + FloorBulletBonus + PhaseBulletBonus);
            float spread = volleySpread + (_phase3 ? 25f : (_phase2 ? 15f : 0f));
            Vector2 aim = ((Vector2)_target.position - _rb.position).normalized;
            if (aim.sqrMagnitude < 0.0001f) aim = Vector2.right;

            float start = -spread * 0.5f;
            float step = count > 1 ? spread / (count - 1) : 0f;

            for (int i = 0; i < count; i++)
            {
                Vector2 direction = RotateDirection(aim, start + step * i);
                EnemyProjectile bullet = ProjectilePool.Spawn(
                    projectilePrefab,
                    (Vector3)(_rb.position + direction * 0.9f),
                    Quaternion.identity);

                bullet.Initialize(
                    direction,
                    volleySpeed * FloorProjectileSpeedScale,
                    _attackDamage,
                    projectileLifetime);

                Color volleyTint = _archetype == FloorBossVisual.RuinsGolem
                    ? new Color(0.72f, 0.78f, 0.9f, 1f)
                    : _archetype == FloorBossVisual.BigZombie
                        ? new Color(0.55f, 0.85f, 1f, 1f)
                        : zombieProjectileTint;
                bullet.ConfigureVisual(volleyTint, 1.15f);
            }

            AudioService.Play("bookFlip2", 0.4f);
        }

        // ---------- 金斧断魂·巴尔：黄金裂空斩；涅赫洛斯：旧弹幕（待新形象接入后替换） ----------

        private void ChooseDemonAttack()
        {
            if (_archetype == FloorBossVisual.BigDemon)
            {
                StartGoldenSlash();
                return;
            }

            if (_archetype == FloorBossVisual.ObsidianKing)
            {
                StartTrinityStrike();
                return;
            }

            // 兜底：未配置新形象的弹幕型 Boss。
            _state = BossState.RadialWindup;
            _timer = _phase3 ? radialWindup * 0.55f : (_phase2 ? radialWindup * 0.7f : radialWindup);
            FlashColor(new Color(0.72f, 0.4f, 1f, 1f));
        }

        /// <summary>播放巴尔自带的 28 帧黄金裂空斩，两段金焰分别结算。</summary>
        private void StartGoldenSlash()
        {
            Sprite[] frames = _visualDefinition != null ? _visualDefinition.attackFrames : null;
            float fps = _visualDefinition != null && _visualDefinition.attackFps > 0f
                ? _visualDefinition.attackFps
                : 15f;
            float duration = frames != null && frames.Length > 0
                ? frames.Length / fps
                : 1.2f;

            _state = BossState.MeleeWindup;
            _timer = duration;
            _actionHitPending = true;
            _actionHitTimer = duration * goldenFirstHitRatio;
            _secondStrikePending = true;
            _secondStrikeTimer = duration * goldenSecondHitRatio;
            _firstStrikePending = false;
            _rb.linearVelocity = Vector2.zero;
            FlashColor(new Color(1f, 0.85f, 0.35f, 1f));

            if (_animator != null && frames != null && frames.Length > 0)
                _animator.PlayAction(frames, fps);
        }

        private void UpdateTrinityStrikes()
        {
            float bonus = _phase3 ? 0.8f : (_phase2 ? 0.4f : 0f);

            if (_firstStrikePending)
            {
                _firstStrikeTimer -= Time.fixedDeltaTime;
                if (_firstStrikeTimer <= 0f)
                {
                    _firstStrikePending = false;
                    PerformTrinityStrike(trinityWingRadius + bonus);
                }
            }

            if (_secondStrikePending)
            {
                _secondStrikeTimer -= Time.fixedDeltaTime;
                if (_secondStrikeTimer <= 0f)
                {
                    _secondStrikePending = false;
                    PerformTrinityStrike(trinityColumnRadius + bonus);
                }
            }

            if (!_thirdStrikePending) return;

            _thirdStrikeTimer -= Time.fixedDeltaTime;
            if (_thirdStrikeTimer > 0f) return;

            _thirdStrikePending = false;
            PerformTrinityStrike(trinityEruptionRadius + bonus);
        }

        private void PerformTrinityStrike(float radius)
        {
            if (_target == null) return;

            PlayerHealth health = _target.GetComponentInParent<PlayerHealth>();
            if (health != null && Vector2.Distance(_rb.position, _target.position) <= radius)
                health.TryDamage(_attackDamage);

            AudioService.Play("explosion", 0.75f);
            FlashColor(new Color(0.72f, 0.4f, 1f, 1f));
        }

        private void BeginSpiral()
        {
            _spiralWavesLeft = Mathf.Max(1, spiralWaves + (_phase3 ? 2 : (_phase2 ? 1 : 0)));
            _spiralIndex = 0;
            _spiralTimer = 0f;
            _state = BossState.SpiralFiring;
        }

        private void UpdateSpiral()
        {
            if (_spiralWavesLeft <= 0)
            {
                EnterChase();
                return;
            }

            _spiralTimer -= Time.fixedDeltaTime;
            if (_spiralTimer > 0f) return;

            int count = Mathf.Max(1, spiralBullets + FloorBulletBonus + PhaseBulletBonus);
            FireRing(count, _spiralIndex * spiralStep);
            _spiralIndex++;
            _spiralWavesLeft--;
            _spiralTimer = Mathf.Max(0.05f, spiralWaveInterval);

            if (_spiralWavesLeft <= 0) EnterChase();
        }

        private void FireRing(int count, float offsetDegrees, Color? tintOverride = null)
        {
            if (projectilePrefab == null) return;

            int bullets = Mathf.Max(1, count);
            float step = 360f / bullets;

            for (int i = 0; i < bullets; i++)
            {
                float angle = (i * step + offsetDegrees) * Mathf.Deg2Rad;
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

                EnemyProjectile bullet = ProjectilePool.Spawn(
                    projectilePrefab,
                    (Vector3)(_rb.position + direction * 0.9f),
                    Quaternion.identity);

                bullet.Initialize(
                    direction,
                    projectileSpeed * FloorProjectileSpeedScale,
                    _attackDamage,
                    projectileLifetime);

                Color ringTint = tintOverride ?? (_archetype == FloorBossVisual.ObsidianKing
                    ? new Color(0.72f, 0.38f, 1f, 1f)
                    : demonProjectileTint);
                bullet.ConfigureVisual(ringTint, 1f);
            }
        }

        private void FireHomingOrbs()
        {
            if (projectilePrefab == null || _target == null) return;

            int archetypeBonus = _archetype == FloorBossVisual.ObsidianKing ? 1 : 0;
            int count = Mathf.Max(1, homingCount + archetypeBonus + PhaseBulletBonus);
            Vector2 aim = ((Vector2)_target.position - _rb.position).normalized;
            if (aim.sqrMagnitude < 0.0001f) aim = Vector2.right;

            float spread = 30f;
            float start = -spread * 0.5f;
            float step = count > 1 ? spread / (count - 1) : 0f;

            for (int i = 0; i < count; i++)
            {
                Vector2 direction = RotateDirection(aim, start + step * i);
                EnemyProjectile bullet = ProjectilePool.Spawn(
                    projectilePrefab,
                    (Vector3)(_rb.position + direction * 0.9f),
                    Quaternion.identity);

                bullet.Initialize(
                    direction,
                    homingSpeed * FloorProjectileSpeedScale,
                    _attackDamage,
                    homingLifetime);

                Color homingTint = _archetype == FloorBossVisual.ObsidianKing
                    ? new Color(0.72f, 0.38f, 1f, 1f)
                    : demonProjectileTint;
                bullet.ConfigureVisual(homingTint, 1.3f);
                bullet.SetHoming(_target, homingTurnSpeed + (_phase3 ? 70f : (_phase2 ? 40f : 0f)));
            }

            AudioService.Play("creak1", 0.6f);
        }

        private void PerformBlink()
        {
            if (_target == null || _rb == null) return;

            Vector2 origin = _rb.position;
            float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 2.8f;
            Vector2 destination = ClampToRoom((Vector2)_target.position + offset);

            ExplosionFlash.Spawn(origin, slamSprite, 1.6f, 0.25f);

            _rb.position = destination;
            transform.position = new Vector3(destination.x, destination.y, transform.position.z);

            ExplosionFlash.Spawn(destination, slamSprite, 1.9f, 0.3f);
            FlashColor(_isFinalBoss || _archetype == FloorBossVisual.ObsidianKing
                ? FinalBossTint
                : new Color(1f, 0.55f, 0.2f, 1f));
            AudioService.Play("teleport", 0.65f, 0f);

            // 最终 Boss 的瞬移落点会爆发一圈弹幕，逼玩家重新走位。
            if (_isFinalBoss)
                FireRing(8 + FloorBulletBonus, 0f, FinalBossTint);
        }

        private static Vector2 RotateDirection(Vector2 direction, float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(radians);
            float sin = Mathf.Sin(radians);

            return new Vector2(
                direction.x * cos - direction.y * sin,
                direction.x * sin + direction.y * cos);
        }

        private void EnterPhase2()
        {
            _phase2 = true;
            moveSpeed *= 1.25f;

            _state = BossState.Chase;
            _timer = 0.7f;
            ClearLightningStrikes();
            if (_rb != null) _rb.linearVelocity = Vector2.zero;

            FlashColor(_isFinalBoss ? FinalBossTint : new Color(1f, 0.35f, 0.35f, 1f));
            AudioService.Play("creak2", 0.8f);

            Debug.Log("[Boss] 进入二阶段：" + _archetype);
        }

        private void EnterPhase3()
        {
            _phase3 = true;
            moveSpeed *= 1.18f;

            _state = BossState.Chase;
            _timer = 0.6f;
            ClearLightningStrikes();
            if (_rb != null) _rb.linearVelocity = Vector2.zero;

            FlashColor(FinalBossTint);
            AudioService.Play("creak2", 0.95f);
            Debug.Log("[Boss] 进入最终阶段：终焉黑翼·涅赫洛斯");
        }

        protected override void Die()
        {
            // Boss 倒下时，残留的召唤物一起崩解，避免房间因小怪未清而锁住
            for (int i = 0; i < _summons.Count; i++)
                if (_summons[i] != null && !_summons[i].IsDead)
                    _summons[i].TakeDamage(9999f);

            _summons.Clear();
            base.Die();
        }

        private void FlashColor(Color color)
        {
            if (_body != null) _body.color = color;

            CancelInvoke(nameof(RestoreColor));
            Invoke(nameof(RestoreColor), 0.25f);
        }

        private void RestoreColor()
        {
            if (_body != null) _body.color = _baseColor;
        }
    }
}

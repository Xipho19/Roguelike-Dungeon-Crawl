using System.Collections.Generic;
using Roguelike.Audio;
using Roguelike.Characters;
using Roguelike.Core;
using Roguelike.Items;
using Roguelike.Player;
using Roguelike.Progression;
using Roguelike.UI;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Roguelike.UI
{
    /// <summary>
    /// 启动时的标题页。RunManager 初始状态为 MainMenu，时间冻结；
    /// 点击“开始游戏”或按 Enter 后才进入 Playing。
    /// 地牢会保留在背景中作为暗化场景，玩家角色在菜单期间隐藏。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MainMenuUI : MonoBehaviour
    {
        [SerializeField] private RunManager runManager;
        [SerializeField] private string title = "地牢回响";
        [SerializeField] private string subtitle = "ROGUELIKE DUNGEON CRAWL";
        [SerializeField] private string tagline = "向下，直到没有退路。";

        private bool _visible = true;
        private bool _showHelp;
        private bool _showSkillTree;
        private bool _showCharacterSelect;
        private int _characterIndex;
        private bool _started;
        private string _selectedUpgradeId = "life1";
        private GUIStyle _titleStyle;
        private GUIStyle _treeTitleStyle;
        private GUIStyle _nodeGlyphStyle;
        private GUIStyle _coreGlyphStyle;
        private GUIStyle _cardNameStyle;
        private GUIStyle _cardDescStyle;
        private GUIStyle _cardStatStyle;
        private SpriteRenderer[] _playerRenderers;

        private Texture2D _backgroundTexture;
        private Texture2D _frameTexture;
        private Texture2D _titleTexture;
        private Texture2D _crestTexture;
        private Texture2D _dividerTexture;
        private Texture2D _buttonFrameTexture;
        private Texture2D _menuPanelTexture;
        private Texture2D _menuButtonNormalTexture;
        private Texture2D _menuButtonPrimaryTexture;
        private Texture2D _menuButtonDangerTexture;
        private Texture2D _menuHintBarTexture;
        private bool _artLoaded;

        private void Awake()
        {
            LoadArt();
            if (runManager == null) runManager = FindFirstObjectByType<RunManager>();
            if (runManager == null)
            {
                Debug.LogError("[MainMenu] 找不到 RunManager，主菜单无法初始化。", this);
                enabled = false;
                return;
            }

            if (runManager.State != RunManager.RunState.MainMenu)
            {
                // 场景被直接以 Playing 状态启动时，不再显示主菜单。
                _visible = false;
                enabled = false;
            }
        }

        private void Start()
        {
            if (!_visible) return;

            Time.timeScale = 0f;
            CachePlayerRenderers();
            SetPlayerVisible(false);
        }

        private void Update()
        {
            if (!_visible) return;

            if (runManager == null || runManager.State != RunManager.RunState.MainMenu)
            {
                HideMenu();
                return;
            }

            if (_showSkillTree)
            {
                if (EscapePressed()) CloseSkillTree();
                return;
            }

            if (_showCharacterSelect)
            {
                HandleCharacterSelectKeyboard();
                return;
            }

            HandleKeyboard();
        }

        private void LateUpdate()
        {
            if (!_visible || _playerRenderers == null) return;

            // WeaponVisual 会在 LateUpdate 中重新启用手持 Sprite；
            // forceRenderingOff 不受 enabled 影响，可稳定隐藏玩家。
            for (int i = 0; i < _playerRenderers.Length; i++)
            {
                if (_playerRenderers[i] != null)
                    _playerRenderers[i].forceRenderingOff = true;
            }
        }

        private void OnGUI()
        {
            if (!_visible) return;

            EnsureStyles();
            DrawBackdrop(!_showSkillTree && !_showHelp && !_showCharacterSelect);

            if (_showSkillTree)
            {
                DrawSkillTreeScreen();
                return;
            }

            if (_showCharacterSelect)
            {
                DrawCharacterSelectScreen();
                return;
            }

            if (_showHelp)
            {
                DrawHelpScreen();
                return;
            }

            DrawStartScreen();
        }

        private void LoadArt()
        {
            if (_artLoaded) return;
            _artLoaded = true;

            _backgroundTexture = Resources.Load<Texture2D>("UI/MainMenu/main_menu_background");
            _titleTexture = Resources.Load<Texture2D>("UI/MainMenu/main_menu_title");
            _crestTexture = Resources.Load<Texture2D>("UI/MainMenu/main_menu_crest");
            _dividerTexture = Resources.Load<Texture2D>("UI/MainMenu/main_menu_divider");
            _buttonFrameTexture = Resources.Load<Texture2D>("UI/MainMenu/main_menu_button_frame");
            _menuPanelTexture = Resources.Load<Texture2D>("UI/MainMenu/menu_frame");
            _menuButtonNormalTexture = Resources.Load<Texture2D>("UI/MainMenu/menu_button_normal");
            _menuButtonPrimaryTexture = Resources.Load<Texture2D>("UI/MainMenu/menu_button_primary");
            _menuButtonDangerTexture = Resources.Load<Texture2D>("UI/MainMenu/menu_button_danger");
            _menuHintBarTexture = Resources.Load<Texture2D>("UI/MainMenu/menu_hint_bar");
        }

        private void DrawBackdrop(bool showFrame)
        {
            float width = Screen.width;
            float height = Screen.height;
            var full = new Rect(0f, 0f, width, height);

            if (showFrame && _menuPanelTexture != null)
            {
                // 背景铺满整个屏幕
                UiTheme.Fill(full, new Color(0.012f, 0.011f, 0.016f, 1f));
                if (_backgroundTexture != null)
                    GUI.DrawTexture(full, _backgroundTexture, ScaleMode.ScaleAndCrop, false);

                UiTheme.Fill(full, new Color(0.008f, 0.007f, 0.012f, 0.16f));

                // 石框按屏幕外围一圈包裹背景；按源图比例切角，保持边框粗细与角饰
                UiTheme.DrawNineSliceRatio(
                    full,
                    _menuPanelTexture,
                    new Color(1f, 1f, 1f, 0.96f),
                    0.0723f,
                    0.0996f);
            }
            else
            {
                if (_backgroundTexture != null)
                    GUI.DrawTexture(full, _backgroundTexture, ScaleMode.ScaleAndCrop, false);
                else
                {
                    UiTheme.DrawDim();
                    UiTheme.Fill(full, new Color(0.01f, 0.01f, 0.02f, 0.48f));
                }

                UiTheme.Fill(full, new Color(0.008f, 0.007f, 0.012f, showFrame ? 0.16f : 0.58f));
            }

            // 缓慢上升的金色余烬，让标题页保持生气；使用 unscaledTime 以在暂停时继续移动。
            float time = Time.unscaledTime;
            for (int i = 0; i < 26; i++)
            {
                float seed = i * 13.37f;
                float x = Mathf.Repeat(seed * 97f, width);
                float y = height - Mathf.Repeat(time * 12f + seed * 41f, height + 70f);
                float alpha = 0.035f + 0.045f * (0.5f + 0.5f * Mathf.Sin(time * 0.9f + seed));
                UiTheme.Fill(new Rect(x, y, 2f, 2f), new Color(0.98f, 0.82f, 0.42f, alpha));
            }
        }

        private void DrawStartScreen()
        {
            float width = Screen.width;
            float height = Screen.height;
            float centerX = width * 0.5f;

            DrawStartBackdrop(width, height);
            DrawStartTitle(width, height, centerX);
            DrawStartCurrency(width, height);
            DrawStartMenu(width, height, centerX);
            DrawVersionInfo(width, height);
        }

        private static void DrawStartBackdrop(float width, float height)
        {
            float scale = Mathf.Min(width, height);
            var center = new Vector2(width * 0.5f, height * 0.30f);
            Color gold = UiTheme.Gold;

            UiTheme.DrawDiamond(center, scale * 0.78f, new Color(gold.r, gold.g, gold.b, 0.010f));
            UiTheme.DrawCircle(center, scale * 0.29f, new Color(gold.r, gold.g, gold.b, 0.040f), 1f, 72);
            UiTheme.DrawDashedCircle(center, scale * 0.35f, new Color(gold.r, gold.g, gold.b, 0.028f), 1f, 72, 3);

            float time = Time.unscaledTime;
            for (int i = 0; i < 2; i++)
            {
                float flicker = 0.72f + 0.28f * Mathf.Sin(time * 4.2f + i * 2.7f);
                var torch = new Vector2(width * (i == 0 ? 0.25f : 0.75f), height * 0.43f);
                float radius = scale * 0.14f;
                UiTheme.DrawCircle(
                    torch,
                    radius,
                    new Color(1f, 0.42f, 0.12f, 0.022f * flicker),
                    1f,
                    36);
                UiTheme.DrawCircle(
                    torch,
                    radius * 0.55f,
                    new Color(1f, 0.62f, 0.22f, 0.035f * flicker),
                    1f,
                    36);
            }
        }

        private void DrawStartTitle(float width, float height, float centerX)
        {
            float innerTop = height * 0.0996f;
            float titleY = innerTop + Mathf.Clamp(height * 0.010f, 2f, 8f);
            float titleWidth = Mathf.Clamp(width * 0.44f, 360f, 470f);
            _titleStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(height * 0.075f), 30, 50);
            float titleHeight = _titleTexture != null
                ? titleWidth * _titleTexture.height / _titleTexture.width
                : _titleStyle.fontSize + 24f;

            UiTheme.DrawDiamond(
                new Vector2(centerX, titleY + titleHeight * 0.5f),
                titleWidth * 1.18f,
                new Color(0.98f, 0.82f, 0.42f, 0.018f));
            UiTheme.DrawCircle(
                new Vector2(centerX, titleY + titleHeight * 0.5f),
                titleWidth * 0.52f,
                new Color(0.98f, 0.82f, 0.42f, 0.055f),
                1f,
                72);

            if (_crestTexture != null)
            {
                float crestSize = Mathf.Min(titleHeight * 1.35f, height * 0.28f);
                var crestRect = new Rect(
                    centerX - crestSize * 0.5f,
                    titleY + titleHeight * 0.5f - crestSize * 0.5f,
                    crestSize,
                    crestSize);
                Color previous = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, 0.16f);
                GUI.DrawTexture(crestRect, _crestTexture, ScaleMode.ScaleToFit, true);
                GUI.color = previous;
            }

            var titleRect = new Rect(centerX - titleWidth * 0.5f, titleY, titleWidth, titleHeight);
            if (_titleTexture != null)
            {
                GUI.DrawTexture(titleRect, _titleTexture, ScaleMode.ScaleToFit, true);
            }
            else
            {
                float glow = 0.82f + 0.18f * Mathf.Sin(Time.unscaledTime * 1.6f);
                Color titleColor = new Color(
                    UiTheme.GoldBright.r,
                    UiTheme.GoldBright.g,
                    UiTheme.GoldBright.b,
                    glow);
                UiTheme.DrawLabelShadow(titleRect, title, _titleStyle, titleColor);
            }

            float subtitleY = titleY + titleHeight - 2f;
            UiTheme.DrawLabelShadow(
                new Rect(0f, subtitleY, width, 16f),
                subtitle,
                UiTheme.Tiny,
                UiTheme.Muted);

            float taglineY = subtitleY + 26f;
            UiTheme.DrawLabelShadow(
                new Rect(0f, taglineY, width, 24f),
                tagline,
                UiTheme.Center,
                UiTheme.Muted);

            float dividerY = titleY + titleHeight + 52f;
            if (_dividerTexture != null)
            {
                float dividerWidth = Mathf.Min(width * 0.68f, 560f);
                float dividerHeight = dividerWidth * _dividerTexture.height / _dividerTexture.width;
                GUI.DrawTexture(
                    new Rect(centerX - dividerWidth * 0.5f, dividerY, dividerWidth, dividerHeight),
                    _dividerTexture,
                    ScaleMode.ScaleToFit,
                    true);
            }
            else
            {
                float dividerMargin = Mathf.Clamp(width * 0.16f, 60f, 280f);
                UiTheme.DrawLine(
                    new Vector2(dividerMargin, dividerY),
                    new Vector2(width - dividerMargin, dividerY),
                    new Color(UiTheme.Gold.r, UiTheme.Gold.g, UiTheme.Gold.b, 0.32f),
                    1f);
                UiTheme.DrawDiamond(new Vector2(centerX, dividerY), 7f, UiTheme.GoldBright);
            }
        }

        private void DrawStartMenu(float width, float height, float centerX)
        {
            bool canResume = runManager != null && runManager.HasResumableRun;

            float innerWidth = width * (0.9277f - 0.0723f);

            float primaryWidth = Mathf.Clamp(
                width * 0.46f,
                340f,
                Mathf.Min(420f, innerWidth * 0.78f));
            float primaryHeight = Mathf.Clamp(height * 0.085f, 42f, 58f);
            float startY = height * 0.47f;

            if (DrawKitButton(
                    new Rect(centerX - primaryWidth * 0.5f, startY, primaryWidth, primaryHeight),
                    canResume ? "继续游戏   ENTER" : "开始游戏   ENTER",
                    MenuButtonSkin.Primary,
                    20))
            {
                StartGame();
            }

            int secondaryCount = canResume ? 4 : 3;
            float rowWidth = Mathf.Min(720f, innerWidth * 0.94f);
            float gap = 14f;
            float rowX = centerX - rowWidth * 0.5f;
            float rowY = startY + primaryHeight + 16f;
            float rowHeight = Mathf.Clamp(height * 0.06f, 36f, 44f);
            float secondaryWidth = (rowWidth - gap * (secondaryCount - 1)) / secondaryCount;
            int column = 0;

            if (canResume)
            {
                if (DrawKitButton(
                        new Rect(rowX, rowY, secondaryWidth, rowHeight),
                        "新游戏",
                        MenuButtonSkin.Normal,
                        15))
                {
                    OpenCharacterSelect();
                }

                column++;
            }

            if (DrawKitButton(
                    new Rect(rowX + (secondaryWidth + gap) * column, rowY, secondaryWidth, rowHeight),
                    "局外成长",
                    MenuButtonSkin.Normal,
                    15))
            {
                OpenSkillTree();
            }

            column++;

            if (DrawKitButton(
                    new Rect(rowX + (secondaryWidth + gap) * column, rowY, secondaryWidth, rowHeight),
                    "操作说明",
                    MenuButtonSkin.Normal,
                    15))
            {
                _showHelp = true;
                AudioService.Play("bookFlip1", 0.55f);
            }

            column++;

            if (DrawKitButton(
                    new Rect(rowX + (secondaryWidth + gap) * column, rowY, secondaryWidth, rowHeight),
                    "退出游戏",
                    MenuButtonSkin.Danger,
                    15))
            {
                QuitGame();
            }

            float hintWidth = Mathf.Min(460f, innerWidth * 0.62f);
            float hintHeight = Mathf.Clamp(height * 0.05f, 24f, 34f);
            var hintRect = new Rect(
                centerX - hintWidth * 0.5f,
                rowY + rowHeight + 12f,
                hintWidth,
                hintHeight);

            if (_menuHintBarTexture != null)
                UiTheme.DrawNineSlice(hintRect, _menuHintBarTexture, Color.white, 8f);

            UiTheme.DrawLabelShadow(
                hintRect,
                canResume ? "鼠标点击，或按 Enter 继续上次进度" : "鼠标点击，或按 Enter 开始",
                UiTheme.Center,
                new Color(0.9f, 0.82f, 0.65f, 1f));

            CharacterDefinition current = CharacterCatalog.Resolve(MetaProgression.SelectedCharacterId);
            if (current != null)
            {
                UiTheme.DrawLabelShadow(
                    new Rect(centerX - hintWidth * 0.5f, hintRect.yMax + 6f, hintWidth, 18f),
                    $"当前角色：{current.displayName}",
                    UiTheme.Center,
                    new Color(current.accentColor.r, current.accentColor.g, current.accentColor.b, 0.95f));
            }
        }

        private enum MenuButtonSkin
        {
            Normal,
            Primary,
            Danger,
        }

        private bool DrawKitButton(Rect rect, string text, MenuButtonSkin skin, int fontSize)
        {
            Texture2D texture = skin == MenuButtonSkin.Primary
                ? _menuButtonPrimaryTexture
                : skin == MenuButtonSkin.Danger
                    ? _menuButtonDangerTexture
                    : _menuButtonNormalTexture;

            if (texture == null)
            {
                UiTheme.DrawButton(rect, text, skin == MenuButtonSkin.Primary, false, fontSize);
                return GUI.Button(rect, GUIContent.none, GUIStyle.none);
            }

            float press;
            Rect draw = UiTheme.AnimateButton(rect, text, out press, true);
            bool hovered = rect.Contains(Event.current.mousePosition);

            Color tint = hovered ? Color.white : new Color(0.9f, 0.9f, 0.92f, 1f);
            if (press > 0f)
                tint = Color.Lerp(tint, new Color(0.66f, 0.66f, 0.70f, 1f), press * 0.32f);

            float borderX = skin == MenuButtonSkin.Primary ? 0.13f : skin == MenuButtonSkin.Danger ? 0.07f : 0.06f;
            float borderY = skin == MenuButtonSkin.Primary ? 0.32f : skin == MenuButtonSkin.Danger ? 0.22f : 0.18f;
            UiTheme.DrawNineSliceRatio(draw, texture, tint, borderX, borderY);

            if (hovered)
            {
                Color outline = skin == MenuButtonSkin.Danger
                    ? new Color(1f, 0.5f, 0.4f, 0.55f)
                    : skin == MenuButtonSkin.Primary
                        ? new Color(0.55f, 0.85f, 1f, 0.55f)
                        : UiTheme.GoldBright;
                UiTheme.DrawOutline(draw, outline, 1f);
            }

            Color textColor = skin == MenuButtonSkin.Primary
                ? new Color(0.94f, 0.97f, 1f, 1f)
                : skin == MenuButtonSkin.Danger
                    ? new Color(1f, 0.9f, 0.8f, 1f)
                    : UiTheme.Text;
            if (press > 0f)
                textColor = Color.Lerp(textColor, new Color(0.62f, 0.58f, 0.52f, 1f), press * 0.3f);
            GUIStyle style = fontSize >= 18 ? UiTheme.ButtonLargeText : UiTheme.ButtonText;
            UiTheme.DrawLabelShadow(
                new Rect(draw.x + 4f, draw.y, draw.width - 8f, draw.height),
                text,
                style,
                textColor);

            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        private static Texture2D _coinIconTexture;
        private static bool _coinIconSearched;

        /// <summary>局外金币固定在画面右上角，避让边框包角。</summary>
        private static void DrawStartCurrency(float width, float height)
        {
            const string text = "局外金币";
            float y = Mathf.Max(38f, height * 0.062f);
            GUIStyle small = UiTheme.Small;
            Vector2 textSize = small.CalcSize(new GUIContent($"{text} {MetaProgression.Coins}"));
            float iconSize = 20f;
            float totalWidth = iconSize + 8f + textSize.x;
            float startX = width - totalWidth - 132f;
            var iconRect = new Rect(startX, y + 1f, iconSize, iconSize);

            if (!_coinIconSearched)
            {
                _coinIconSearched = true;
                _coinIconTexture = Resources.Load<Texture2D>("UI/HUD/icons/icon_coin");
            }

            if (_coinIconTexture != null)
                GUI.DrawTexture(iconRect, _coinIconTexture, ScaleMode.ScaleToFit, true);
            else
                UiTheme.DrawCoinIcon(iconRect);

            UiTheme.DrawLabelShadow(
                new Rect(startX + iconSize + 8f, y, textSize.x + 8f, 22f),
                $"{text} {MetaProgression.Coins}",
                small,
                UiTheme.GoldBright);
        }

        /// <summary>右下角版本信息，不再占用独立的底部状态栏。</summary>
        private static void DrawVersionInfo(float width, float height)
        {
            var style = new GUIStyle(UiTheme.Tiny)
            {
                alignment = TextAnchor.MiddleRight,
            };
            UiTheme.DrawLabelShadow(
                new Rect(width - 330f, height - 26f, 300f, 18f),
                "原型版本 · 6 层地牢 · 8 件武器",
                style,
                new Color(UiTheme.GoldDim.r, UiTheme.GoldDim.g, UiTheme.GoldDim.b, 0.9f));
        }

        private void DrawHelpScreen()
        {
            float panelWidth = Mathf.Min(760f, Screen.width - 60f);
            float panelHeight = Mathf.Min(430f, Screen.height - 40f);
            var panel = new Rect(
                (Screen.width - panelWidth) * 0.5f,
                (Screen.height - panelHeight) * 0.5f,
                panelWidth,
                panelHeight);

            UiTheme.DrawPanel(panel, UiTheme.Gold, false);

            UiTheme.DrawLabelShadow(
                new Rect(panel.x + 30f, panel.y + 16f, panel.width - 60f, 36f),
                "操作说明",
                _treeTitleStyle,
                UiTheme.GoldBright);
            UiTheme.DrawLabelShadow(
                new Rect(panel.x + 30f, panel.y + 48f, panel.width - 60f, 18f),
                "移动、战斗与交互",
                UiTheme.Small,
                new Color(0.78f, 0.75f, 0.68f, 1f));
            UiTheme.DrawDivider(new Rect(panel.x + 34f, panel.y + 76f, panel.width - 68f, 1f));

            DrawHelpContent(panel);

            if (UiTheme.DrawButton(
                    new Rect(panel.center.x - 130f, panel.yMax - 56f, 260f, 36f),
                    "返回   ESC",
                    false,
                    false,
                    16))
            {
                _showHelp = false;
                AudioService.Play("bookFlip1", 0.5f);
            }
        }

        /// <summary>开局角色选择：三张卡片横向排列，Enter / 点击确认。</summary>
        private void DrawCharacterSelectScreen()
        {
            IReadOnlyList<CharacterDefinition> characters = CharacterCatalog.All;
            if (characters.Count == 0) return;

            float panelWidth = Mathf.Min(980f, Screen.width - 24f);
            float panelHeight = Mathf.Min(500f, Screen.height - 20f);
            var panel = new Rect(
                (Screen.width - panelWidth) * 0.5f,
                (Screen.height - panelHeight) * 0.5f,
                panelWidth,
                panelHeight);

            UiTheme.Fill(
                new Rect(panel.x - 18f, panel.y - 18f, panel.width + 36f, panel.height + 36f),
                new Color(0.98f, 0.82f, 0.42f, 0.035f));
            UiTheme.DrawPanel(panel, UiTheme.Gold, false);

            UiTheme.DrawLabelShadow(
                new Rect(panel.x + 34f, panel.y + 12f, panel.width - 68f, 34f),
                "选择角色",
                _treeTitleStyle,
                UiTheme.GoldBright);
            UiTheme.DrawLabelShadow(
                new Rect(panel.x + 36f, panel.y + 45f, panel.width - 72f, 16f),
                "向下之前，先决定由谁出发 · A/D 或 ←/→ 切换，Enter 确认",
                UiTheme.Tiny,
                UiTheme.Muted);
            UiTheme.DrawDivider(new Rect(panel.x + 36f, panel.y + 66f, panel.width - 72f, 1f));

            const float gap = 18f;
            const float sidePadding = 34f;
            float cardsTop = panel.y + 84f;
            float cardsBottom = panel.yMax - 66f;
            float cardsHeight = Mathf.Max(160f, cardsBottom - cardsTop);
            float cardWidth =
                (panel.width - sidePadding * 2f - gap * (characters.Count - 1)) /
                characters.Count;

            for (int i = 0; i < characters.Count; i++)
            {
                var card = new Rect(
                    panel.x + sidePadding + (cardWidth + gap) * i,
                    cardsTop,
                    cardWidth,
                    cardsHeight);
                DrawCharacterCard(card, characters[i], i == _characterIndex, i);
            }

            if (UiTheme.DrawButton(
                    new Rect(panel.x + 34f, panel.yMax - 52f, 142f, 34f),
                    "返回   ESC",
                    false,
                    false,
                    15))
            {
                _showCharacterSelect = false;
                AudioService.Play("bookFlip1", 0.5f);
            }

            CharacterDefinition choice = CurrentChoice;
            string confirmText = choice != null
                ? $"以{choice.displayName}出发   ENTER"
                : "开始冒险   ENTER";
            if (UiTheme.DrawButton(
                    new Rect(panel.xMax - 254f, panel.yMax - 54f, 220f, 38f),
                    confirmText,
                    true,
                    false,
                    16))
            {
                ConfirmCharacterSelection();
            }
        }

        private void DrawCharacterCard(
            Rect rect,
            CharacterDefinition character,
            bool selected,
            int index)
        {
            if (character == null) return;

            Color accent = character.accentColor;
            float lift = selected ? 5f : 0f;
            var card = new Rect(rect.x, rect.y - lift, rect.width, rect.height + lift);

            if (selected)
            {
                UiTheme.Fill(
                    new Rect(card.x - 6f, card.y - 6f, card.width + 12f, card.height + 12f),
                    new Color(accent.r, accent.g, accent.b, 0.10f));
            }

            UiTheme.DrawPanel(
                card,
                selected ? accent : new Color(accent.r, accent.g, accent.b, 0.35f),
                false);

            float padding = 14f;
            var preview = new Rect(
                card.x + padding,
                card.y + padding,
                card.width - padding * 2f,
                card.height * 0.42f);
            UiTheme.Fill(preview, new Color(0.04f, 0.035f, 0.055f, 0.85f));

            Sprite sprite = character.PreviewSprite;
            if (sprite != null && sprite.texture != null)
            {
                float maxWidth = preview.width * 0.7f;
                float maxHeight = preview.height - 16f;
                float unit = Mathf.Min(
                    maxWidth / Mathf.Max(1f, sprite.rect.width),
                    maxHeight / Mathf.Max(1f, sprite.rect.height));
                float drawWidth = sprite.rect.width * unit;
                float drawHeight = sprite.rect.height * unit;
                var spriteRect = new Rect(
                    preview.center.x - drawWidth * 0.5f,
                    preview.center.y - drawHeight * 0.5f,
                    drawWidth,
                    drawHeight);
                GUI.DrawTexture(spriteRect, sprite.texture, ScaleMode.ScaleToFit, true);
            }

            float nameY = preview.yMax + 10f;
            UiTheme.DrawLabelShadow(
                new Rect(card.x + padding, nameY, card.width - padding * 2f, 26f),
                character.displayName,
                _cardNameStyle,
                selected ? accent : UiTheme.GoldBright);

            UiTheme.DrawLabelShadow(
                new Rect(card.x + padding, nameY + 28f, card.width - padding * 2f, 42f),
                character.description,
                _cardDescStyle,
                selected ? UiTheme.Text : new Color(0.76f, 0.74f, 0.70f, 1f));

            string stats = DescribeModifiers(character);
            UiTheme.DrawLabelShadow(
                new Rect(card.x + padding, card.yMax - 34f, card.width - padding * 2f, 20f),
                stats,
                _cardStatStyle,
                selected ? new Color(accent.r, accent.g, accent.b, 1f) : UiTheme.Muted);

            if (GUI.Button(card, GUIContent.none, GUIStyle.none))
            {
                if (_characterIndex != index)
                {
                    _characterIndex = index;
                    AudioService.Play("bookFlip1", 0.4f);
                }
            }
        }

        private static string DescribeModifiers(CharacterDefinition character)
        {
            if (character.modifiers == null || character.modifiers.Count == 0)
                return "均衡 · 无属性偏移";

            var parts = new List<string>();
            for (int i = 0; i < character.modifiers.Count; i++)
            {
                StatModifier modifier = character.modifiers[i];
                string name = StatName(modifier.stat);
                if (string.IsNullOrEmpty(name)) continue;

                if (modifier.op == StatOp.Add)
                {
                    string sign = modifier.value >= 0f ? "+" : "";
                    parts.Add($"{name} {sign}{modifier.value:0.##}");
                }
                else
                {
                    float percent = (modifier.value - 1f) * 100f;
                    string sign = percent >= 0f ? "+" : "";
                    parts.Add($"{name} {sign}{percent:0.#}%");
                }
            }

            return parts.Count > 0 ? string.Join("   ", parts) : "均衡 · 无属性偏移";
        }

        private static string StatName(StatType stat)
        {
            switch (stat)
            {
                case StatType.MaxHealth: return "生命";
                case StatType.Damage: return "伤害";
                case StatType.FireInterval: return "射速";
                case StatType.MoveSpeed: return "移速";
                case StatType.TearSpeed: return "弹速";
                case StatType.TearLifetime: return "射程";
                case StatType.Pierce: return "穿透";
                case StatType.ShotCount: return "发数";
                case StatType.CoinBonus: return "金币";
                default: return null;
            }
        }

        private void OpenSkillTree()
        {
            _showSkillTree = true;
            _showHelp = false;

            if (string.IsNullOrEmpty(_selectedUpgradeId) || MetaUpgrades.Find(_selectedUpgradeId) == null)
                _selectedUpgradeId = MetaUpgrades.Nodes.Length > 0 ? MetaUpgrades.Nodes[0].id : MetaUpgrades.CoreId;

            AudioService.Play("bookFlip1", 0.55f);
        }

        private void CloseSkillTree()
        {
            _showSkillTree = false;
            AudioService.Play("bookFlip1", 0.5f);
        }

        /// <summary>打开开局角色选择；目录为空时直接按默认角色开局。</summary>
        private void OpenCharacterSelect()
        {
            if (CharacterCatalog.All.Count == 0)
            {
                StartNewGame();
                return;
            }

            _showCharacterSelect = true;
            _showHelp = false;
            _showSkillTree = false;
            _characterIndex = Mathf.Max(0, IndexOfCharacter(MetaProgression.SelectedCharacterId));
            AudioService.Play("bookFlip1", 0.55f);
        }

        private int IndexOfCharacter(string id)
        {
            for (int i = 0; i < CharacterCatalog.All.Count; i++)
            {
                CharacterDefinition character = CharacterCatalog.All[i];
                if (character != null && character.id == id) return i;
            }

            return 0;
        }

        private CharacterDefinition CurrentChoice =>
            _characterIndex >= 0 && _characterIndex < CharacterCatalog.All.Count
                ? CharacterCatalog.All[_characterIndex]
                : null;

        private void HandleCharacterSelectKeyboard()
        {
            if (EscapePressed())
            {
                _showCharacterSelect = false;
                AudioService.Play("bookFlip1", 0.5f);
                return;
            }

            int count = CharacterCatalog.All.Count;
            if (count > 0)
            {
                if (LeftPressed()) _characterIndex = (_characterIndex - 1 + count) % count;
                if (RightPressed()) _characterIndex = (_characterIndex + 1) % count;
            }

            if (ConfirmPressed())
                ConfirmCharacterSelection();
        }

        private void ConfirmCharacterSelection()
        {
            CharacterDefinition choice = CurrentChoice;
            if (choice == null) return;

            MetaProgression.SetSelectedCharacterId(choice.id);
            _showCharacterSelect = false;
            AudioService.Play("bookOpen", 0.85f);
            StartNewGame();
        }

        private void DrawSkillTreeScreen()
        {
            float panelWidth = Mathf.Min(940f, Screen.width - 24f);
            float panelHeight = Mathf.Min(420f, Screen.height - 20f);
            var panel = new Rect(
                (Screen.width - panelWidth) * 0.5f,
                (Screen.height - panelHeight) * 0.5f,
                panelWidth,
                panelHeight);

            UiTheme.Fill(
                new Rect(panel.x - 18f, panel.y - 18f, panel.width + 36f, panel.height + 36f),
                new Color(0.98f, 0.82f, 0.42f, 0.035f));
            UiTheme.DrawPanel(panel, UiTheme.Gold, false);

            UiTheme.DrawLabelShadow(
                new Rect(panel.x + 34f, panel.y + 12f, panel.width - 370f, 34f),
                "局外成长 · 技能树",
                _treeTitleStyle,
                UiTheme.GoldBright);

            UiTheme.DrawLabelShadow(
                new Rect(panel.x + 36f, panel.y + 45f, panel.width - 370f, 16f),
                "六条分支从冒险者核心向外延伸 · 永久生效",
                UiTheme.Tiny,
                UiTheme.Muted);

            UiTheme.DrawDivider(new Rect(panel.x + 36f, panel.y + 66f, panel.width - 382f, 1f));
            DrawSkillCoinPill(new Rect(panel.xMax - 316f, panel.y + 16f, 286f, 30f));
            DrawSkillLegend(panel);

            var details = new Rect(
                panel.xMax - 310f,
                panel.y + 92f,
                280f,
                panel.height - 115f);

            DrawSkillTree(panel, details);
            DrawSkillDetails(details);

            if (UiTheme.DrawButton(
                    new Rect(panel.x + 34f, panel.yMax - 52f, 142f, 34f),
                    "返回   ESC",
                    false,
                    false,
                    15))
            {
                CloseSkillTree();
            }
        }

        private static void DrawSkillCoinPill(Rect rect)
        {
            UiTheme.Fill(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), UiTheme.Shadow);
            UiTheme.Fill(rect, UiTheme.GoldDim);
            UiTheme.Fill(
                new Rect(rect.x + 1f, rect.y + 1f, rect.width - 2f, rect.height - 2f),
                new Color(0.045f, 0.040f, 0.055f, 0.98f));
            UiTheme.DrawCoinIcon(new Rect(rect.x + 9f, rect.y + 7f, 16f, 16f));
            UiTheme.DrawLabelShadow(
                new Rect(rect.x + 32f, rect.y, rect.width - 42f, rect.height),
                $"{MetaProgression.Coins}  局外金币",
                UiTheme.Small,
                UiTheme.GoldBright);
        }

        private static void DrawSkillLegend(Rect panel)
        {
            float x = panel.x + 38f;
            float y = panel.y + 74f;

            for (int i = 0; i < MetaUpgrades.Nodes.Length; i++)
            {
                MetaUpgradeDefinition inner = MetaUpgrades.Nodes[i];
                if (inner.ring != 1) continue;

                Color color = BranchColor(inner.effect);
                MetaUpgradeDefinition outer = MetaUpgrades.FindByPrerequisite(inner.id);
                bool innerPurchased = MetaProgression.GetUpgradeLevel(inner.id) >= inner.maxLevel;
                bool outerPurchased = outer != null &&
                                      MetaProgression.GetUpgradeLevel(outer.id) >= outer.maxLevel;

                UiTheme.DrawDiamond(new Vector2(x + 6f, y + 8f), 8f, color);
                UiTheme.DrawLabelShadow(
                    new Rect(x + 15f, y, 40f, 16f),
                    BranchName(inner),
                    UiTheme.Tiny,
                    UiTheme.Muted);

                UiTheme.DrawDiamond(
                    new Vector2(x + 57f, y + 8f),
                    6f,
                    innerPurchased ? color : new Color(color.r, color.g, color.b, 0.16f));
                UiTheme.DrawDiamond(
                    new Vector2(x + 68f, y + 8f),
                    6f,
                    outerPurchased ? color : new Color(color.r, color.g, color.b, 0.16f));

                x += 78f;
            }
        }

        private void DrawSkillTree(Rect panel, Rect details)
        {
            Vector2 center = new Vector2(
                panel.x + (panel.width - 330f) * 0.5f,
                panel.y + panel.height * 0.57f);

            UiTheme.DrawDiamond(center, 340f, new Color(0.98f, 0.82f, 0.42f, 0.014f));
            UiTheme.DrawDashedCircle(center, 66f, new Color(0.76f, 0.60f, 0.28f, 0.16f), 1f, 64, 2);
            UiTheme.DrawDashedCircle(center, 118f, new Color(0.76f, 0.60f, 0.28f, 0.11f), 1f, 64, 2);
            DrawTreeDust(center);

            var positions = new Dictionary<string, Vector2>
            {
                { MetaUpgrades.CoreId, center }
            };

            for (int i = 0; i < MetaUpgrades.Nodes.Length; i++)
            {
                MetaUpgradeDefinition definition = MetaUpgrades.Nodes[i];
                positions[definition.id] = NodePosition(center, definition);
            }

            for (int i = 0; i < MetaUpgrades.Nodes.Length; i++)
            {
                MetaUpgradeDefinition definition = MetaUpgrades.Nodes[i];
                Vector2 from = center;
                if (!string.IsNullOrEmpty(definition.prerequisiteId) &&
                    positions.TryGetValue(definition.prerequisiteId, out Vector2 parentPosition))
                {
                    from = parentPosition;
                }

                bool purchased = MetaProgression.GetUpgradeLevel(definition.id) >= definition.maxLevel;
                bool parentPurchased = string.IsNullOrEmpty(definition.prerequisiteId) ||
                                       MetaProgression.GetUpgradeLevel(definition.prerequisiteId) > 0;
                Color color = BranchColor(definition.effect);
                DrawBranchConnection(from, positions[definition.id], color, purchased, parentPurchased);
            }

            DrawCoreNode(center);

            for (int i = 0; i < MetaUpgrades.Nodes.Length; i++)
            {
                MetaUpgradeDefinition definition = MetaUpgrades.Nodes[i];
                Vector2 position = positions[definition.id];

                bool purchased = MetaProgression.GetUpgradeLevel(definition.id) >= definition.maxLevel;
                bool available = string.IsNullOrEmpty(definition.prerequisiteId) ||
                                 MetaProgression.GetUpgradeLevel(definition.prerequisiteId) > 0;

                if (DrawSkillNode(position, definition, purchased, available))
                    _selectedUpgradeId = definition.id;
            }
        }

        private static void DrawBranchConnection(
            Vector2 from,
            Vector2 to,
            Color color,
            bool purchased,
            bool available)
        {
            float pulse = 0.78f + 0.22f * Mathf.Sin(Time.unscaledTime * 2.2f + from.x * 0.013f);
            float baseAlpha = purchased ? 0.9f : available ? 0.48f : 0.15f;

            UiTheme.DrawLine(from, to, new Color(color.r, color.g, color.b, purchased ? 0.10f : 0.035f), 10f);
            UiTheme.DrawLine(from, to, new Color(color.r, color.g, color.b, purchased ? 0.24f : 0.10f), 5f);
            UiTheme.DrawLine(
                from,
                to,
                new Color(color.r, color.g, color.b, baseAlpha * pulse),
                purchased ? 2.2f : 1.4f);

            if (!purchased) return;

            float travel = Mathf.Repeat(Time.unscaledTime * 0.26f + from.x * 0.011f, 1f);
            Vector2 mote = Vector2.Lerp(from, to, travel);
            UiTheme.DrawDiamond(mote, 5f, new Color(color.r, color.g, color.b, 0.72f));
        }

        private static void DrawTreeDust(Vector2 center)
        {
            for (int i = 0; i < 26; i++)
            {
                float angle = i * 2.39996f;
                float radius = 28f + (i * 37 % 94);
                var point = new Vector2(
                    center.x + Mathf.Cos(angle) * radius,
                    center.y + Mathf.Sin(angle) * radius);
                float alpha = 0.035f + 0.035f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 0.8f + i));
                UiTheme.Fill(new Rect(point.x, point.y, 1.5f, 1.5f), new Color(0.98f, 0.82f, 0.42f, alpha));
            }
        }

        private void DrawCoreNode(Vector2 center)
        {
            float pulse = 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 2.4f);
            Color gold = UiTheme.GoldBright;

            UiTheme.DrawDiamond(center, 104f, new Color(gold.r, gold.g, gold.b, 0.035f));
            UiTheme.DrawDiamond(center, 82f, new Color(gold.r, gold.g, gold.b, 0.065f));
            UiTheme.DrawDashedCircle(center, 48f, new Color(gold.r, gold.g, gold.b, 0.28f), 1f, 48, 2);

            for (int i = 0; i < 6; i++)
            {
                float angle = Time.unscaledTime * 18f + i * 60f;
                float radians = angle * Mathf.Deg2Rad;
                var mote = center + new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * 38f;
                UiTheme.DrawDiamond(mote, 5f, new Color(gold.r, gold.g, gold.b, 0.62f));
            }

            UiTheme.DrawDiamond(center, 68f, UiTheme.GoldDim);
            UiTheme.DrawDiamond(center, 60f, new Color(0.06f, 0.052f, 0.038f, 1f));
            UiTheme.DrawDiamondOutline(center, 73f, new Color(gold.r, gold.g, gold.b, pulse), 2f);

            UiTheme.DrawLabelShadow(
                new Rect(center.x - 30f, center.y - 30f, 60f, 60f),
                "核",
                _coreGlyphStyle,
                gold);

            if (GUI.Button(new Rect(center.x - 36f, center.y - 36f, 72f, 72f), GUIContent.none, GUIStyle.none))
                _selectedUpgradeId = MetaUpgrades.CoreId;
        }

        private bool DrawSkillNode(
            Vector2 center,
            MetaUpgradeDefinition definition,
            bool purchased,
            bool available)
        {
            float size = definition.ring == 1 ? 40f : 44f;
            Color branch = BranchColor(definition.effect);
            bool selected = _selectedUpgradeId == definition.id;
            var hitRect = new Rect(center.x - 30f, center.y - 30f, 60f, 60f);
            bool hovered = hitRect.Contains(Event.current.mousePosition);

            if (hovered && Event.current.type == EventType.Repaint)
                _selectedUpgradeId = definition.id;

            Color border = purchased
                ? UiTheme.GoldBright
                : available
                    ? branch
                    : UiTheme.PanelEdge;
            Color fill = purchased
                ? new Color(branch.r * 0.30f + 0.03f, branch.g * 0.30f + 0.025f, branch.b * 0.30f + 0.02f, 1f)
                : available
                    ? new Color(branch.r * 0.10f + 0.03f, branch.g * 0.10f + 0.03f, branch.b * 0.10f + 0.035f, 1f)
                    : new Color(0.045f, 0.042f, 0.052f, 1f);

            float glow = purchased ? 0.14f : available ? 0.075f : 0.015f;
            if (hovered || selected) glow += 0.09f;

            UiTheme.DrawDiamond(center, size + 28f, new Color(branch.r, branch.g, branch.b, glow * 0.45f));
            UiTheme.DrawDiamond(center, size + 14f, new Color(branch.r, branch.g, branch.b, glow));
            UiTheme.DrawDiamond(center, size, border);
            UiTheme.DrawDiamond(center, size - 5f, fill);
            UiTheme.DrawDiamondOutline(
                center,
                size - 9f,
                new Color(branch.r, branch.g, branch.b, purchased ? 0.65f : available ? 0.38f : 0.12f),
                1f);

            Color glyphColor = purchased
                ? UiTheme.GoldBright
                : available
                    ? branch
                    : UiTheme.Muted;
            UiTheme.DrawLabelShadow(
                new Rect(center.x - size * 0.5f, center.y - size * 0.5f, size, size),
                definition.glyph,
                _nodeGlyphStyle,
                glyphColor);

            if (purchased)
            {
                UiTheme.DrawDiamond(center + new Vector2(0f, size * 0.5f + 8f), 6f, UiTheme.GoldBright);
            }
            else if (!available)
            {
                UiTheme.Fill(
                    new Rect(center.x - 3f, center.y + size * 0.5f + 5f, 6f, 5f),
                    new Color(0.36f, 0.34f, 0.40f, 0.9f));
            }

            if (selected)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3f);
                UiTheme.DrawDiamondOutline(
                    center,
                    size + 13f,
                    new Color(UiTheme.GoldBright.r, UiTheme.GoldBright.g, UiTheme.GoldBright.b, 0.45f + 0.35f * pulse),
                    2f);
            }

            return GUI.Button(hitRect, GUIContent.none, GUIStyle.none);
        }

        private void DrawSkillDetails(Rect details)
        {
            MetaUpgradeDefinition definition = MetaUpgrades.Find(_selectedUpgradeId);
            bool core = definition == null;
            int level = core ? 1 : MetaProgression.GetUpgradeLevel(definition.id);
            int maxLevel = core ? 1 : definition.maxLevel;

            string name = core ? MetaUpgrades.CoreName : definition.displayName;
            string branch = core ? "核心" : BranchName(definition);
            string description = core ? MetaUpgrades.CoreDescription : definition.description;
            Color accent = core ? UiTheme.Gold : BranchColor(definition.effect);

            UiTheme.DrawPanel(details, accent, false);

            Vector2 previewCenter = new Vector2(details.x + 50f, details.y + 46f);
            UiTheme.DrawDiamond(previewCenter, 64f, new Color(accent.r, accent.g, accent.b, 0.10f));
            UiTheme.DrawDiamond(previewCenter, 44f, accent);
            UiTheme.DrawDiamond(previewCenter, 37f, new Color(0.05f, 0.045f, 0.055f, 1f));
            UiTheme.DrawLabelShadow(
                new Rect(previewCenter.x - 22f, previewCenter.y - 22f, 44f, 44f),
                core ? "核" : definition.glyph,
                _nodeGlyphStyle,
                core ? UiTheme.GoldBright : accent);

            UiTheme.DrawLabelShadow(
                new Rect(details.x + 84f, details.y + 18f, details.width - 100f, 28f),
                name,
                UiTheme.TooltipTitle,
                UiTheme.GoldBright);
            UiTheme.DrawLabelShadow(
                new Rect(details.x + 84f, details.y + 46f, details.width - 100f, 16f),
                core ? "所有分支的起点" : $"{branch}分支 · 永久生效",
                UiTheme.Tiny,
                accent);
            UiTheme.DrawLabelShadow(
                new Rect(details.x + details.width - 68f, details.y + 20f, 52f, 18f),
                core ? "" : $"{level}/{maxLevel}",
                UiTheme.Small,
                level > 0 ? UiTheme.GoldBright : UiTheme.Muted);

            UiTheme.DrawDivider(new Rect(details.x + 16f, details.y + 76f, details.width - 32f, 1f));

            var descriptionRect = new Rect(details.x + 16f, details.y + 84f, details.width - 32f, 56f);
            UiTheme.DrawInset(descriptionRect, new Color(0.028f, 0.025f, 0.036f, 0.98f));
            UiTheme.DrawLabelShadow(
                new Rect(descriptionRect.x + 10f, descriptionRect.y + 8f, descriptionRect.width - 20f, descriptionRect.height - 16f),
                description,
                UiTheme.TooltipBody,
                UiTheme.Text);

            if (core)
            {
                UiTheme.DrawLabelShadow(
                    new Rect(details.x + 18f, details.y + 160f, details.width - 36f, 20f),
                    "核心节点已激活",
                    UiTheme.Small,
                    UiTheme.GoldBright);
                UiTheme.DrawButton(
                    new Rect(details.x + 16f, details.yMax - 44f, details.width - 32f, 34f),
                    "所有分支的起点",
                    false,
                    true,
                    14);
                return;
            }

            UiTheme.DrawLabelShadow(
                new Rect(details.x + 18f, details.y + 148f, 72f, 18f),
                "等级",
                UiTheme.Small,
                UiTheme.Muted);
            UiTheme.DrawLabelShadow(
                new Rect(details.x + 86f, details.y + 148f, details.width - 104f, 18f),
                level > 0 ? "已激活" : "未激活",
                UiTheme.Small,
                level > 0 ? accent : UiTheme.Muted);

            UiTheme.DrawLabelShadow(
                new Rect(details.x + 18f, details.y + 172f, 72f, 18f),
                "花费",
                UiTheme.Small,
                UiTheme.Muted);
            UiTheme.DrawCoinIcon(new Rect(details.x + 88f, details.y + 174f, 12f, 12f));
            UiTheme.DrawLabelShadow(
                new Rect(details.x + 105f, details.y + 172f, details.width - 123f, 18f),
                $"{MetaProgression.GetUpgradeCost(definition)} 局外金币",
                UiTheme.Small,
                UiTheme.GoldBright);

            string prerequisite = string.IsNullOrEmpty(definition.prerequisiteId)
                ? "无"
                : PrerequisiteName(definition.prerequisiteId);
            bool prerequisiteMet = string.IsNullOrEmpty(definition.prerequisiteId) ||
                                   MetaProgression.GetUpgradeLevel(definition.prerequisiteId) > 0;
            UiTheme.DrawLabelShadow(
                new Rect(details.x + 18f, details.y + 196f, 72f, 18f),
                "前置",
                UiTheme.Small,
                UiTheme.Muted);
            UiTheme.DrawLabelShadow(
                new Rect(details.x + 86f, details.y + 196f, details.width - 104f, 18f),
                prerequisite,
                UiTheme.Small,
                prerequisiteMet ? UiTheme.Muted : UiTheme.Danger);

            var purchaseRect = new Rect(details.x + 16f, details.yMax - 44f, details.width - 32f, 34f);
            if (level >= maxLevel)
            {
                UiTheme.DrawButton(purchaseRect, "已激活", false, true, 14);
                return;
            }

            bool canPurchase = MetaProgression.CanPurchaseUpgrade(definition, out string reason);
            string label = canPurchase ? $"激活 · {MetaProgression.GetUpgradeCost(definition)} 金币" : reason;
            if (UiTheme.DrawButton(purchaseRect, label, canPurchase, !canPurchase, 14))
            {
                if (MetaProgression.TryPurchaseUpgrade(definition, out _))
                    AudioService.Play("bookOpen", 0.85f);
            }
        }

        private static Vector2 NodePosition(Vector2 center, MetaUpgradeDefinition definition)
        {
            float radius = definition.ring <= 1 ? 64f : 116f;
            float radians = definition.angleDegrees * Mathf.Deg2Rad;
            return center + new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * radius;
        }

        private static Color BranchColor(MetaUpgradeEffect effect)
        {
            switch (effect)
            {
                case MetaUpgradeEffect.MaxHealth:
                    return new Color(0.96f, 0.36f, 0.40f, 1f);
                case MetaUpgradeEffect.MaxShield:
                    return new Color(0.36f, 0.66f, 1f, 1f);
                case MetaUpgradeEffect.MoveSpeed:
                    return new Color(0.42f, 0.92f, 0.62f, 1f);
                case MetaUpgradeEffect.Damage:
                    return new Color(1f, 0.56f, 0.25f, 1f);
                case MetaUpgradeEffect.CoinBonus:
                    return new Color(1f, 0.82f, 0.34f, 1f);
                case MetaUpgradeEffect.FireInterval:
                    return new Color(0.70f, 0.55f, 1f, 1f);
                default:
                    return UiTheme.Gold;
            }
        }

        private static string BranchName(MetaUpgradeDefinition definition)
        {
            switch (Mathf.RoundToInt(definition.angleDegrees))
            {
                case -90: return "生命";
                case -30: return "护盾";
                case 30: return "移动";
                case 90: return "伤害";
                case 150: return "金币";
                case 210: return "射速";
                default: return "强化";
            }
        }

        private static string PrerequisiteName(string id)
        {
            MetaUpgradeDefinition prerequisite = MetaUpgrades.Find(id);
            return prerequisite != null ? prerequisite.displayName : id;
        }

        private static void DrawHelpContent(Rect panel)
        {
            float leftX = panel.x + 38f;
            float rightX = panel.x + panel.width * 0.5f + 6f;
            float rowY = panel.y + 104f;
            const float rowGap = 26f;
            float colWidth = panel.width * 0.5f - 48f;

            DrawControl(leftX, rowY, colWidth, "移动", "WASD / 方向键");
            DrawControl(leftX, rowY + rowGap, colWidth, "瞄准 / 射击", "鼠标");
            DrawControl(leftX, rowY + rowGap * 2f, colWidth, "切换武器", "Q · 1 · 2");
            DrawControl(leftX, rowY + rowGap * 3f, colWidth, "装填", "R");

            DrawControl(rightX, rowY, colWidth, "拾取 / 购买", "E");
            DrawControl(rightX, rowY + rowGap, colWidth, "地图", "Tab");
            DrawControl(rightX, rowY + rowGap * 2f, colWidth, "背包", "B");
            DrawControl(rightX, rowY + rowGap * 3f, colWidth, "暂停", "Esc");

            UiTheme.DrawLabelShadow(
                new Rect(panel.x + 24f, panel.y + 226f, panel.width - 48f, 20f),
                "战斗房会锁门；清空敌人后房门重新开启。",
                UiTheme.Small,
                new Color(0.80f, 0.77f, 0.70f, 1f));
        }

        private static void DrawControl(float x, float y, float width, string label, string value)
        {
            UiTheme.DrawLabelShadow(
                new Rect(x, y, 104f, 24f),
                label,
                UiTheme.Body,
                new Color(0.93f, 0.76f, 0.42f, 1f));
            UiTheme.DrawLabelShadow(
                new Rect(x + 108f, y, width - 108f, 24f),
                value,
                UiTheme.Body,
                new Color(0.94f, 0.92f, 0.87f, 1f));
        }

        private void HandleKeyboard()
        {
            if (_showHelp)
            {
                if (EscapePressed())
                {
                    _showHelp = false;
                    AudioService.Play("bookFlip1", 0.5f);
                }
                else if (ConfirmPressed())
                {
                    _showHelp = false;
                    AudioService.Play("bookFlip1", 0.5f);
                }

                return;
            }

            if (ConfirmPressed())
                StartGame();
        }

        private void StartGame()
        {
            if (runManager != null && runManager.HasResumableRun)
                ContinueGame();
            else
                OpenCharacterSelect();
        }

        private void StartNewGame()
        {
            if (_started || runManager == null) return;
            if (runManager.State != RunManager.RunState.MainMenu) return;

            _started = true;
            AudioService.Play("bookOpen", 0.85f);
            SetPlayerVisible(true);

            if (!runManager.StartNewRun())
            {
                _started = false;
                SetPlayerVisible(false);
                return;
            }

            HideMenu();
        }

        private void ContinueGame()
        {
            if (_started || runManager == null) return;
            if (runManager.State != RunManager.RunState.MainMenu) return;

            if (!runManager.HasResumableRun)
            {
                StartNewGame();
                return;
            }

            _started = true;
            AudioService.Play("bookOpen", 0.85f);
            SetPlayerVisible(true);

            if (!runManager.ResumeRun())
            {
                _started = false;
                SetPlayerVisible(false);
                return;
            }

            HideMenu();
        }

        /// <summary>从暂停菜单保存并返回主页时重新启用标题界面。</summary>
        public void ShowMenu()
        {
            _visible = true;
            _started = false;
            _showHelp = false;
            _showSkillTree = false;
            enabled = true;
            Time.timeScale = 0f;

            _playerRenderers = null;
            CachePlayerRenderers();
            SetPlayerVisible(false);
        }

        private void HideMenu()
        {
            _visible = false;
            SetPlayerVisible(true);
            enabled = false;
        }

        private void CachePlayerRenderers()
        {
            if (_playerRenderers != null && _playerRenderers.Length > 0) return;

            PlayerRoomTracker tracker = FindFirstObjectByType<PlayerRoomTracker>();
            if (tracker == null) return;

            _playerRenderers = tracker.GetComponentsInChildren<SpriteRenderer>(true);
        }

        private void SetPlayerVisible(bool visible)
        {
            if (_playerRenderers == null) return;

            for (int i = 0; i < _playerRenderers.Length; i++)
            {
                if (_playerRenderers[i] != null)
                    _playerRenderers[i].forceRenderingOff = !visible;
            }
        }

        private void EnsureStyles()
        {
            if (_titleStyle != null) return;

            _titleStyle = new GUIStyle(UiTheme.TitleCenter)
            {
                fontSize = 36,
            };
            _treeTitleStyle = new GUIStyle(UiTheme.TitleCenter)
            {
                fontSize = 24,
            };
            _nodeGlyphStyle = new GUIStyle(UiTheme.TitleCenter)
            {
                fontSize = 17,
            };
            _coreGlyphStyle = new GUIStyle(UiTheme.TitleCenter)
            {
                fontSize = 22,
            };
            _cardNameStyle = new GUIStyle(UiTheme.Center)
            {
                fontSize = 20,
                fontStyle = FontStyle.Bold,
            };
            _cardDescStyle = new GUIStyle(UiTheme.Center)
            {
                fontSize = 12,
                wordWrap = true,
            };
            _cardStatStyle = new GUIStyle(UiTheme.Center)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
            };
        }

        private void QuitGame()
        {
            AudioService.Play("bookClose", 0.8f);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private static bool ConfirmPressed()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            return keyboard != null &&
                   (keyboard.enterKey.wasPressedThisFrame ||
                    keyboard.numpadEnterKey.wasPressedThisFrame ||
                    keyboard.spaceKey.wasPressedThisFrame);
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Return) ||
                   Input.GetKeyDown(KeyCode.KeypadEnter) ||
                   Input.GetKeyDown(KeyCode.Space);
#else
            return false;
#endif
        }

        private static bool EscapePressed()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            return keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Escape);
#else
            return false;
#endif
        }

        private static bool LeftPressed()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            return keyboard != null &&
                   (keyboard.leftArrowKey.wasPressedThisFrame ||
                    keyboard.aKey.wasPressedThisFrame);
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A);
#else
            return false;
#endif
        }

        private static bool RightPressed()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            return keyboard != null &&
                   (keyboard.rightArrowKey.wasPressedThisFrame ||
                    keyboard.dKey.wasPressedThisFrame);
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D);
#else
            return false;
#endif
        }

        /// <summary>
        /// 即使场景里忘记挂主菜单组件，也保证启动后能进入 MainMenu，而不是无 UI 冻结。
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureInstance()
        {
            if (FindFirstObjectByType<MainMenuUI>() != null) return;
            if (FindFirstObjectByType<RunManager>() == null) return;

            var menu = new GameObject("MainMenu");
            menu.AddComponent<MainMenuUI>();
        }
    }
}

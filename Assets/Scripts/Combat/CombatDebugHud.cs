using System.Collections.Generic;
using Roguelike.Core;
using Roguelike.Dungeon;
using Roguelike.Items;
using Roguelike.Player;
using Roguelike.UI;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Roguelike.Combat
{
    /// <summary>
    /// 战斗 HUD：顶部状态栏、楼层横幅、拾取提示、Boss 血条和背包面板。
    /// 视觉统一使用 UiTheme 的像素地牢面板。
    /// </summary>
    public sealed class CombatDebugHud : MonoBehaviour
    {
        [SerializeField] private PlayerHealth health;
        [SerializeField] private PlayerWallet wallet;
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private RunManager runManager;
        [SerializeField] private DungeonFlowController flow;

        [Header("状态栏图标")]
        [SerializeField] private Sprite floorIcon;
        [SerializeField] private Sprite heartIcon;
        [SerializeField] private Sprite shieldIcon;
        [SerializeField] private Sprite coinIcon;
        [SerializeField] private Sprite backpackIcon;
        [SerializeField] private Sprite mapIcon;

        private const float BarHeight = 58f;
        private const float BackpackButtonSize = 40f;
        private const float CoinBlockWidth = 134f;
        private const float TopBarCapUv = 500f / 5066f;
        private const float TopBarCapAspect = 500f / 415f;

        private static Texture2D _topBarTexture;
        private static bool _topBarTextureSearched;

        private static Texture2D TopBarTexture
        {
            get
            {
                if (!_topBarTextureSearched)
                {
                    _topBarTextureSearched = true;
                    _topBarTexture = Resources.Load<Texture2D>("UI/HUD/top_bar");
                }
                return _topBarTexture;
            }
        }
        private const int InventoryColumns = 7;
        private const int InventoryRows = 5;
        private const int InventoryPageSize = InventoryColumns * InventoryRows;

        private const float InventoryGridLeft = 0.0696f;
        private const float InventoryGridRight = 0.9298f;
        private const float InventoryGridTop = 0.1861f;
        private const float InventoryGridBottom = 0.9058f;
        private const float InventoryTitleLeft = 0.327f;
        private const float InventoryTitleRight = 0.671f;
        private const float InventoryTitleTop = 0.047f;
        private const float InventoryTitleBottom = 0.095f;
        private const float InventoryCloseLeft = 0.905f;
        private const float InventoryCloseRight = 0.992f;
        private const float InventoryCloseTop = 0f;
        private const float InventoryCloseBottom = 0.112f;

        private static Texture2D _inventoryPanelTexture;
        private static bool _inventoryPanelTextureSearched;

        private static Texture2D InventoryPanelTexture
        {
            get
            {
                if (!_inventoryPanelTextureSearched)
                {
                    _inventoryPanelTextureSearched = true;
                    _inventoryPanelTexture = Resources.Load<Texture2D>("UI/HUD/inventory_panel");
                }
                return _inventoryPanelTexture;
            }
        }

        private string _toastText;
        private float _toastUntil;

        private string _floorToastText;
        private float _floorToastUntil;
        private int _lastShownFloor = -1;
        private string _lastShownTheme;

        private bool _inventoryOpen;
        private bool _pausedByInventory;
        private int _inventoryPage;
        private ItemDefinition _hoveredInventoryItem;
        private static bool _anyInventoryOpen;

        public static bool IsInventoryOpen => _anyInventoryOpen;
        public bool IsOpen => _inventoryOpen;

        private void Awake()
        {
            if (health == null) health = FindFirstObjectByType<PlayerHealth>();
            if (wallet == null) wallet = FindFirstObjectByType<PlayerWallet>();
            if (inventory == null) inventory = FindFirstObjectByType<PlayerInventory>();
            if (runManager == null) runManager = FindFirstObjectByType<RunManager>();
            if (flow == null) flow = FindFirstObjectByType<DungeonFlowController>();

            if (inventory != null) inventory.ItemAdded += HandleItemAdded;
            if (flow != null)
            {
                flow.ChallengeWaveStarted += HandleChallengeWaveStarted;
                flow.ChallengeCompleted += HandleChallengeCompleted;
            }
        }

        private void OnDestroy()
        {
            if (inventory != null) inventory.ItemAdded -= HandleItemAdded;
            if (flow != null)
            {
                flow.ChallengeWaveStarted -= HandleChallengeWaveStarted;
                flow.ChallengeCompleted -= HandleChallengeCompleted;
            }
            if (_anyInventoryOpen) _anyInventoryOpen = false;
        }

        private void OnDisable()
        {
            if (_inventoryOpen) CloseInventory();
        }

        private void HandleItemAdded(ItemDefinition item)
        {
            if (item == null) return;
            ShowToast($"获得道具：{item.itemName}\n{item.description}", 3f);
        }

        private void HandleChallengeWaveStarted(int wave, int total)
        {
            ShowToast($"挑战房：第 {wave}/{total} 波", 2f);
        }

        private void HandleChallengeCompleted()
        {
            ShowToast("挑战完成！奖励已出现", 2.5f);
        }

        public void ShowToast(string text, float duration = 3f)
        {
            _toastText = text;
            _toastUntil = Time.time + Mathf.Max(0.1f, duration);
        }

        public void ShowFloorIntro(int floor, string themeName, float duration = 2.5f)
        {
            _floorToastText = string.IsNullOrEmpty(themeName)
                ? $"第 {floor} 层"
                : $"第 {floor} 层 · {themeName}";
            _floorToastUntil = Time.time + Mathf.Max(0.5f, duration);
        }

        private void Update()
        {
            TrackFloorAndTheme();

            if (_inventoryOpen)
            {
                if (runManager != null && runManager.State != RunManager.RunState.Playing)
                {
                    CloseInventory();
                    return;
                }

                if (Time.timeScale > 0.001f)
                {
                    CloseInventory();
                    return;
                }
            }

            if (WasBackpackPressed()) ToggleInventory();
        }

        private void TrackFloorAndTheme()
        {
            if (runManager == null || runManager.State != RunManager.RunState.Playing) return;

            int floor = runManager.CurrentFloor;
            string theme = runManager.CurrentThemeName;

            if (floor == _lastShownFloor && theme == _lastShownTheme) return;

            _lastShownFloor = floor;
            _lastShownTheme = theme;
            ShowFloorIntro(floor, theme);
        }

        public void ToggleInventory()
        {
            if (_inventoryOpen)
            {
                CloseInventory();
                return;
            }

            if (runManager != null && runManager.State != RunManager.RunState.Playing) return;
            if (Time.timeScale <= 0.001f) return;

            OpenInventory();
        }

        private void OpenInventory()
        {
            _inventoryOpen = true;
            _anyInventoryOpen = true;
            _inventoryPage = 0;

            _pausedByInventory = Time.timeScale > 0f;
            if (_pausedByInventory) Time.timeScale = 0f;
        }

        public void CloseInventory()
        {
            if (!_inventoryOpen) return;

            _inventoryOpen = false;
            _anyInventoryOpen = false;

            if (_pausedByInventory) Time.timeScale = 1f;
            _pausedByInventory = false;
        }

        private void OnGUI()
        {
            if (health == null) return;
            if (runManager != null && runManager.State == RunManager.RunState.MainMenu) return;

            DrawStatusBar();
            DrawFloorIntro();
            DrawToast();
            DrawBossBar();
            DrawBackpackButton();

            if (_inventoryOpen) DrawInventoryPanel();
        }

        private void DrawStatusBar()
        {
            var bar = new Rect(0f, 0f, Screen.width, BarHeight);
            UiTheme.DrawTopBar(bar);
            DrawTopBarArt(bar);

            const float slot = 34f;
            float y = (BarHeight - slot) * 0.5f;
            float x = BarHeight * TopBarCapAspect + 14f;

            int floor = runManager != null ? runManager.CurrentFloor : 1;
            string floorText = runManager != null && runManager.MaxFloor > 0
                ? $"{floor}/{runManager.MaxFloor}"
                : floor.ToString();
            string themeText = runManager != null ? runManager.CurrentThemeName : "地牢";

            UiTheme.DrawIconSlot(new Rect(x, y, slot, slot), floorIcon, UiTheme.Gold);
            x += slot + 8f;
            UiTheme.DrawLabelShadow(new Rect(x, 6f, 110f, 24f), floorText, UiTheme.Value, UiTheme.GoldBright);
            UiTheme.DrawLabelShadow(new Rect(x, 31f, 150f, 18f), themeText, UiTheme.Small, UiTheme.Muted);
            x += Mathf.Max(58f, UiTheme.Small.CalcSize(new GUIContent(themeText)).x + 6f);
            x += 12f;

            UiTheme.DrawDivider(new Rect(x, y + 3f, 1f, slot - 6f), UiTheme.GoldDim);
            x += 14f;

            float healthRatio = health.MaxHealth > 0 ? health.Health / (float)health.MaxHealth : 0f;
            float shieldRatio = health.MaxShield > 0 ? health.Shield / (float)health.MaxShield : 0f;

            x = DrawVital(x, y, slot, heartIcon, "生命", $"{health.Health}/{health.MaxHealth}", healthRatio, UiTheme.Health, 100f);
            x = DrawVital(x, y, slot, shieldIcon, "护盾", $"{health.Shield}/{health.MaxShield}", shieldRatio, UiTheme.Shield, 92f);

            // 金币放在最右上角，背包与地图整体左移让位
            float coinX = Screen.width - BarHeight * TopBarCapAspect - 14f - CoinBlockWidth;

            UiTheme.DrawIconSlot(new Rect(coinX, y, slot, slot), coinIcon, UiTheme.Coin);
            int coins = wallet != null ? wallet.Coins : 0;
            UiTheme.DrawLabelShadow(new Rect(coinX + slot + 8f, 7f, 92f, 24f), coins.ToString(), UiTheme.Value, UiTheme.Coin);
            UiTheme.DrawLabelShadow(new Rect(coinX + slot + 8f, 32f, 92f, 16f), "金币", UiTheme.Small, UiTheme.Muted);
        }

        /// <summary>用 3 段九宫格绘制顶栏贴图：左右骷髅端头保持比例，中间石墙横向拉伸。</summary>
        private static void DrawTopBarArt(Rect bar)
        {
            Texture2D texture = TopBarTexture;
            if (texture == null) return;

            float capWidth = bar.height * TopBarCapAspect;
            if (bar.width <= capWidth * 2f)
            {
                GUI.DrawTexture(bar, texture, ScaleMode.StretchToFill, true);
                return;
            }

            Color previous = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTextureWithTexCoords(
                new Rect(bar.x, bar.y, capWidth, bar.height),
                texture,
                new Rect(0f, 0f, TopBarCapUv, 1f));
            GUI.DrawTextureWithTexCoords(
                new Rect(bar.xMax - capWidth, bar.y, capWidth, bar.height),
                texture,
                new Rect(1f - TopBarCapUv, 0f, TopBarCapUv, 1f));
            GUI.DrawTextureWithTexCoords(
                new Rect(bar.x + capWidth, bar.y, bar.width - capWidth * 2f, bar.height),
                texture,
                new Rect(TopBarCapUv, 0f, 1f - TopBarCapUv * 2f, 1f));
            GUI.color = previous;
        }

        private static float DrawVital(
            float x,
            float y,
            float slot,
            Sprite icon,
            string label,
            string value,
            float ratio,
            Color color,
            float width)
        {
            UiTheme.DrawIconSlot(new Rect(x, y, slot, slot), icon, color);
            float textX = x + slot + 8f;

            UiTheme.DrawLabelShadow(new Rect(textX, 3f, width, 15f), label, UiTheme.Small, UiTheme.Muted);
            UiTheme.DrawLabelShadow(new Rect(textX, 17f, width, 20f), value, UiTheme.Value, UiTheme.Text);
            UiTheme.DrawBar(new Rect(textX, 39f, width, 7f), ratio, color);

            return textX + width + 18f;
        }

        private bool FloorIntroVisible =>
            !_inventoryOpen &&
            !MapUI.IsOpen &&
            Time.timeScale > 0.001f &&
            !string.IsNullOrEmpty(_floorToastText) &&
            Time.time < _floorToastUntil;

        private void DrawFloorIntro()
        {
            if (!FloorIntroVisible) return;

            var panel = new Rect(Screen.width * 0.5f - 210f, BarHeight + 12f, 420f, 56f);
            UiTheme.DrawPanel(panel, UiTheme.Gold, false);
            UiTheme.DrawLabelShadow(
                new Rect(panel.x + 10f, panel.y + 8f, panel.width - 20f, 24f),
                _floorToastText,
                UiTheme.FloorTitle,
                UiTheme.GoldBright);
            UiTheme.DrawLabelShadow(
                new Rect(panel.x + 10f, panel.y + 33f, panel.width - 20f, 14f),
                "DUNGEON",
                UiTheme.Tiny,
                UiTheme.Muted);
        }

        private void DrawToast()
        {
            if (_inventoryOpen || MapUI.IsOpen || Time.timeScale <= 0.001f) return;
            if (string.IsNullOrEmpty(_toastText) || Time.time >= _toastUntil) return;

            float top = BarHeight + 14f + (FloorIntroVisible ? 66f : 0f);
            var panel = new Rect(Screen.width * 0.5f - 225f, top, 450f, 66f);
            UiTheme.DrawPanel(panel, UiTheme.GoldDim, false);
            UiTheme.DrawLabelShadow(
                new Rect(panel.x + 14f, panel.y + 8f, panel.width - 28f, panel.height - 16f),
                _toastText,
                UiTheme.Toast,
                UiTheme.Text);
        }

        private void DrawBossBar()
        {
            if (MapUI.IsOpen) return;
            if (Time.timeScale <= 0.001f) return;
            if (runManager != null && runManager.State != RunManager.RunState.Playing) return;

            BossEnemy boss = BossEnemy.Active;
            if (boss == null || boss.IsDead || !boss.CombatActive) return;

            float ratio = boss.MaxHealth > 0f ? Mathf.Clamp01(boss.Health / boss.MaxHealth) : 0f;
            Color accent = boss.IsFinalBoss
                ? new Color(0.62f, 0.34f, 0.92f, 1f)
                : UiTheme.Danger;
            var panel = new Rect(Screen.width * 0.5f - 310f, Screen.height - 68f, 620f, 50f);
            UiTheme.DrawPanel(panel, accent, false);

            var bar = new Rect(panel.x + 14f, panel.y + 16f, panel.width - 28f, 20f);
            Color barColor = boss.IsPhase3
                ? new Color(0.86f, 0.32f, 1f, 1f)
                : boss.IsPhase2
                    ? new Color(0.92f, 0.34f, 0.3f, 1f)
                    : UiTheme.Health;
            UiTheme.DrawBar(bar, ratio, barColor);

            UiTheme.DrawLabelShadow(
                new Rect(panel.x, panel.y - 25f, panel.width, 20f),
                boss.HudTitle,
                UiTheme.Boss,
                boss.IsFinalBoss ? new Color(0.84f, 0.64f, 1f, 1f) : UiTheme.GoldBright);

            string healthText = $"{Mathf.CeilToInt(boss.Health)} / {Mathf.CeilToInt(boss.MaxHealth)}";
            var healthRect = new Rect(panel.x + panel.width - 154f, panel.y - 27f, 140f, 22f);
            UiTheme.DrawInset(healthRect, new Color(0.045f, 0.035f, 0.05f, 0.96f));
            UiTheme.DrawLabelShadow(healthRect, healthText, UiTheme.Boss, UiTheme.GoldBright);
        }

        private Rect GetBackpackButtonRect()
        {
            return new Rect(
                Screen.width - BackpackButtonSize - 14f - BarHeight * TopBarCapAspect - CoinBlockWidth - 10f,
                (BarHeight - BackpackButtonSize) * 0.5f,
                BackpackButtonSize,
                BackpackButtonSize);
        }

        private void DrawBackpackButton()
        {
            if (runManager != null && runManager.State != RunManager.RunState.Playing) return;

            Rect buttonRect = GetBackpackButtonRect();
            if (UiTheme.DrawIconButton(buttonRect, backpackIcon, _inventoryOpen))
                ToggleInventory();

            UiTheme.DrawKeyBadge(new Rect(buttonRect.x - 29f, buttonRect.y + 11f, 22f, 18f), "B");

            if (Screen.width > 760)
            {
                UiTheme.DrawIcon(
                    new Rect(buttonRect.x - 148f, buttonRect.y + 10f, 22f, 20f),
                    mapIcon);
                UiTheme.DrawLabelShadow(
                    new Rect(buttonRect.x - 122f, buttonRect.y + 9f, 88f, 20f),
                    "TAB 地图",
                    UiTheme.Small,
                    UiTheme.Muted);
            }
        }

        private void DrawInventoryPanel()
        {
            UiTheme.DrawDim();

            Texture2D art = InventoryPanelTexture;
            float aspect = art != null ? art.width / (float)art.height : 4f / 3f;
            float maxWidth = Mathf.Min(820f, Screen.width - 40f);
            float maxHeight = Screen.height - 24f;
            float width = Mathf.Min(maxWidth, maxHeight * aspect);
            float height = width / aspect;
            var panel = new Rect(
                (Screen.width - width) * 0.5f,
                (Screen.height - height) * 0.5f,
                width,
                height);

            if (art != null)
                GUI.DrawTexture(panel, art, ScaleMode.StretchToFill, true);
            else
                UiTheme.DrawPanel(panel, UiTheme.Gold, false);

            int count = inventory != null ? inventory.Items.Count : 0;
            int pageCount = Mathf.Max(1, Mathf.CeilToInt(count / (float)InventoryPageSize));
            _inventoryPage = Mathf.Clamp(_inventoryPage, 0, pageCount - 1);

            UiTheme.DrawLabelShadow(
                new Rect(
                    panel.x + panel.width * InventoryTitleLeft,
                    panel.y + panel.height * InventoryTitleTop,
                    panel.width * (InventoryTitleRight - InventoryTitleLeft),
                    panel.height * (InventoryTitleBottom - InventoryTitleTop)),
                $"背 包 · {count} 件",
                UiTheme.Center,
                UiTheme.GoldBright);

            var gridRect = new Rect(
                panel.x + panel.width * InventoryGridLeft,
                panel.y + panel.height * InventoryGridTop,
                panel.width * (InventoryGridRight - InventoryGridLeft),
                panel.height * (InventoryGridBottom - InventoryGridTop));

            if (Event.current.type == EventType.ScrollWheel &&
                gridRect.Contains(Event.current.mousePosition) &&
                pageCount > 1)
            {
                _inventoryPage = Mathf.Clamp(
                    _inventoryPage + (Event.current.delta.y > 0f ? 1 : -1),
                    0,
                    pageCount - 1);
                Event.current.Use();
            }

            _hoveredInventoryItem = null;

            if (count == 0)
            {
                var emptyRect = new Rect(
                    gridRect.x + gridRect.width * 0.2f,
                    gridRect.y + gridRect.height * 0.36f,
                    gridRect.width * 0.6f,
                    gridRect.height * 0.28f);
                UiTheme.Fill(emptyRect, new Color(0.02f, 0.018f, 0.03f, 0.88f));
                UiTheme.DrawOutline(emptyRect, UiTheme.GoldDim, 1f);
                UiTheme.DrawLabelShadow(
                    emptyRect,
                    "背包是空的。\n去宝箱房开箱，或在商店购买道具吧。",
                    UiTheme.Center,
                    UiTheme.Muted);
            }
            else
            {
                IReadOnlyList<ItemDefinition> items = inventory.Items;
                int start = _inventoryPage * InventoryPageSize;
                int end = Mathf.Min(count, start + InventoryPageSize);

                float cellWidth = gridRect.width / InventoryColumns;
                float cellHeight = gridRect.height / InventoryRows;
                float slotWidth = cellWidth * 0.72f;
                float slotHeight = cellHeight * 0.8f;

                for (int i = start; i < end; i++)
                {
                    int local = i - start;
                    int column = local % InventoryColumns;
                    int row = local / InventoryColumns;
                    float centerX = gridRect.x + column * cellWidth + cellWidth * 0.5f;
                    float centerY = gridRect.y + row * cellHeight + cellHeight * 0.5f;
                    var slot = new Rect(
                        centerX - slotWidth * 0.5f,
                        centerY - slotHeight * 0.5f,
                        slotWidth,
                        slotHeight);
                    DrawInventoryCell(items[i], slot);
                }

                if (_hoveredInventoryItem != null)
                    DrawInventoryTooltip(_hoveredInventoryItem);
            }

            float footerTop = panel.y + panel.height * 0.91f;
            float footerHeight = Mathf.Max(14f, panel.height * 0.038f);

            if (pageCount > 1)
            {
                float navHeight = Mathf.Clamp(panel.height * 0.032f, 14f, 22f);
                var pageRect = new Rect(
                    panel.x + panel.width * 0.68f,
                    footerTop,
                    panel.width * 0.24f,
                    footerHeight);

                if (UiTheme.DrawButton(
                        new Rect(pageRect.x, pageRect.y, 24f, navHeight),
                        "<",
                        false,
                        false,
                        14))
                {
                    _inventoryPage = Mathf.Max(0, _inventoryPage - 1);
                }

                if (UiTheme.DrawButton(
                        new Rect(pageRect.xMax - 24f, pageRect.y, 24f, navHeight),
                        ">",
                        false,
                        false,
                        14))
                {
                    _inventoryPage = Mathf.Min(pageCount - 1, _inventoryPage + 1);
                }

                UiTheme.DrawLabelShadow(
                    new Rect(pageRect.x + 28f, pageRect.y, pageRect.width - 56f, navHeight),
                    $"{_inventoryPage + 1} / {pageCount}",
                    UiTheme.Tiny,
                    UiTheme.GoldBright);
            }

            var closeRect = new Rect(
                panel.x + panel.width * InventoryCloseLeft,
                panel.y + panel.height * InventoryCloseTop,
                panel.width * (InventoryCloseRight - InventoryCloseLeft),
                panel.height * (InventoryCloseBottom - InventoryCloseTop));

            float closePress;
            Rect closeDraw = UiTheme.AnimateButton(closeRect, "inventory_close", out closePress, true);
            if (closeRect.Contains(Event.current.mousePosition) || closePress > 0.02f)
            {
                Color outline = Color.Lerp(
                    UiTheme.GoldBright,
                    new Color(0.55f, 0.45f, 0.25f, 1f),
                    Mathf.Max(0f, closePress) * 0.4f);
                UiTheme.DrawOutline(closeDraw, outline, 1f);
            }

            if (closePress > 0f)
                UiTheme.Fill(closeDraw, new Color(0f, 0f, 0f, closePress * 0.18f));

            if (GUI.Button(closeRect, GUIContent.none, GUIStyle.none))
            {
                CloseInventory();
            }
        }

        private void DrawInventoryCell(ItemDefinition item, Rect slot)
        {
            bool hovered = Event.current.type == EventType.Repaint && slot.Contains(Event.current.mousePosition);
            if (hovered) _hoveredInventoryItem = item;
            if (hovered) UiTheme.DrawOutline(slot, UiTheme.GoldBright, 1f);

            UiTheme.Fill(new Rect(slot.x + 4f, slot.y + 4f, 4f, 4f), UiTheme.RarityColor(item.rarity));

            bool compact = slot.height < 60f;
            float iconSize = compact
                ? Mathf.Clamp(slot.height * 0.5f, 18f, 28f)
                : Mathf.Clamp(Mathf.Min(slot.width, slot.height) * 0.62f, 28f, 46f);
            float nameHeight = compact ? 13f : 16f;
            float gap = compact ? 1f : 2f;
            float groupHeight = iconSize + gap + nameHeight;
            float groupTop = slot.y + Mathf.Max(0f, (slot.height - groupHeight) * 0.5f);

            var iconRect = new Rect(
                slot.x + (slot.width - iconSize) * 0.5f,
                groupTop,
                iconSize,
                iconSize);

            if (item.icon != null && item.icon.texture != null)
            {
                UiTheme.DrawIcon(iconRect, item.icon);
            }
            else
            {
                UiTheme.Fill(iconRect, item.color);
                UiTheme.DrawOutline(iconRect, new Color(0f, 0f, 0f, 0.45f), 1f);
            }

            UiTheme.DrawLabelShadow(
                new Rect(
                    slot.x + 1f,
                    groupTop + iconSize + gap,
                    slot.width - 2f,
                    nameHeight),
                item.itemName,
                compact ? UiTheme.Tiny : UiTheme.CellName,
                UiTheme.Text);
        }

        private void DrawInventoryTooltip(ItemDefinition item)
        {
            if (Event.current.type != EventType.Repaint) return;

            const float width = 350f;
            const float height = 156f;

            Vector2 mouse = Event.current.mousePosition;
            float x = mouse.x + 18f;
            float y = mouse.y + 18f;

            if (x + width > Screen.width - 8f) x = Screen.width - width - 8f;
            if (y + height > Screen.height - 8f) y = mouse.y - height - 18f;
            x = Mathf.Max(8f, x);
            y = Mathf.Max(8f, y);

            var rect = new Rect(x, y, width, height);
            UiTheme.DrawPanel(rect, UiTheme.RarityColor(item.rarity), false);

            if (item.icon != null && item.icon.texture != null)
            {
                UiTheme.DrawIconSlot(new Rect(rect.x + 14f, rect.y + 16f, 44f, 44f), item.icon, UiTheme.RarityColor(item.rarity));
            }

            UiTheme.DrawLabelShadow(
                new Rect(rect.x + 68f, rect.y + 12f, rect.width - 82f, 26f),
                item.itemName,
                UiTheme.TooltipTitle,
                UiTheme.Text);

            UiTheme.DrawRarityChip(
                new Rect(rect.x + 68f, rect.y + 40f, 62f, 17f),
                item.rarity);

            string description = string.IsNullOrWhiteSpace(item.description)
                ? "没有详细说明。"
                : item.description;
            UiTheme.DrawLabelShadow(
                new Rect(rect.x + 14f, rect.y + 70f, rect.width - 28f, rect.height - 82f),
                description,
                UiTheme.TooltipBody,
                UiTheme.Text);
        }

        private static bool WasBackpackPressed()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null) return keyboard.bKey.wasPressedThisFrame;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.B);
#else
            return false;
#endif
        }
    }
}

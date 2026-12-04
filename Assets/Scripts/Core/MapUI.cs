using Roguelike.Combat;
using Roguelike.Dungeon;
using Roguelike.Player;
using Roguelike.UI;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Roguelike.Core
{
    /// <summary>
    /// Tab 地图：显示已探索房间、相邻未探索房间、房间类型、邻接关系与当前位置。
    /// 按住 Tab 显示，松开隐藏；视觉使用统一的像素地牢面板。
    /// </summary>
    public sealed class MapUI : MonoBehaviour
    {
        [SerializeField] private DungeonBuilder builder;
        [SerializeField] private PlayerRoomTracker tracker;
        [SerializeField] private RunManager runManager;

        private Texture2D _panelTexture;
        private Texture2D _mapTileBase;
        private Texture2D _mapTileCurrent;
        private Texture2D _mapUnknownOverlay;
        private Texture2D _iconShop;
        private Texture2D _iconTreasure;
        private Texture2D _iconBoss;
        private Texture2D _iconStart;
        private Texture2D _iconUnknown;
        private Texture2D _iconCurrent;

        [Tooltip("调试用：强制显示地图（Tab 之外）")]
        public bool ForceVisible;

        private const float BaseCellSize = 34f;
        private const float BaseCellGap = 8f;
        private float _cellSize = BaseCellSize;
        private float _cellGap = BaseCellGap;
        private const float HeaderHeight = 52f;
        private const float LegendHeight = 30f;
        private const float ContentPadding = 14f;

        // 石框面板内开口（相对整张面板的比例）
        private const float PanelInnerLeft = 0.0988f;
        private const float PanelInnerRight = 0.9012f;
        private const float PanelInnerTop = 0.1525f;
        private const float PanelInnerBottom = 0.8475f;
        private const float PanelAspect = 1843f / 1200f;
        private const float OpeningAspect = (PanelInnerRight - PanelInnerLeft) * PanelAspect /
                                             (PanelInnerBottom - PanelInnerTop);

        public static bool IsOpen { get; private set; }

        private void Awake()
        {
            if (builder == null) builder = FindFirstObjectByType<DungeonBuilder>();
            if (tracker == null) tracker = FindFirstObjectByType<PlayerRoomTracker>();
            if (runManager == null) runManager = FindFirstObjectByType<RunManager>();

            _panelTexture = Resources.Load<Texture2D>("UI/Map/map_panel");
            _mapTileBase = Resources.Load<Texture2D>("UI/Map/map_tile_base");
            _mapTileCurrent = Resources.Load<Texture2D>("UI/Map/map_tile_current");
            _mapUnknownOverlay = Resources.Load<Texture2D>("UI/Map/map_unknown_overlay");
            _iconShop = Resources.Load<Texture2D>("UI/Map/icons/icon_shop");
            _iconTreasure = Resources.Load<Texture2D>("UI/Map/icons/icon_treasure");
            _iconBoss = Resources.Load<Texture2D>("UI/Map/icons/icon_boss");
            _iconStart = Resources.Load<Texture2D>("UI/Map/icons/icon_start");
            _iconUnknown = Resources.Load<Texture2D>("UI/Map/icons/icon_unknown");
            _iconCurrent = Resources.Load<Texture2D>("UI/Map/icons/icon_current");
        }

        private void Update()
        {
            IsOpen = ShouldShow();
        }

        private void OnDisable()
        {
            IsOpen = false;
        }

        private void OnGUI()
        {
            if (!ShouldShow()) return;
            IsOpen = true;
            DrawMap();
        }

        private bool ShouldShow()
        {
            if (CombatDebugHud.IsInventoryOpen) return false;
            if (builder == null || builder.Data == null) return false;
            if (runManager != null && runManager.State != RunManager.RunState.Playing) return false;
            return ForceVisible || IsTabHeld();
        }

        private void DrawMap()
        {
            var rooms = builder.Rooms;

            int minX = int.MaxValue, minY = int.MaxValue;
            int maxX = int.MinValue, maxY = int.MinValue;
            bool any = false;

            for (int i = 0; i < rooms.Count; i++)
            {
                RoomView room = rooms[i];
                if (!IsVisible(room)) continue;

                any = true;
                minX = Mathf.Min(minX, room.GridPosition.x);
                minY = Mathf.Min(minY, room.GridPosition.y);
                maxX = Mathf.Max(maxX, room.GridPosition.x);
                maxY = Mathf.Max(maxY, room.GridPosition.y);
            }

            if (!any) return;

            int columns = maxX - minX + 1;
            int rows = maxY - minY + 1;

            // 屏幕允许的最大内开口
            float maxWidth = Screen.width - 48f;
            float maxHeight = Screen.height - 48f;
            float maxOpeningWidth = maxWidth * (PanelInnerRight - PanelInnerLeft);
            float maxOpeningHeight = maxHeight * (PanelInnerBottom - PanelInnerTop);

            // 格子按可用空间收缩，避免小窗口下溢出内框
            float availableW = maxOpeningWidth - ContentPadding * 2f;
            float availableH = maxOpeningHeight - HeaderHeight - LegendHeight - 4f;
            float scale = Mathf.Min(
                1f,
                Mathf.Min(
                    availableW / (columns * (BaseCellSize + BaseCellGap)),
                    availableH / (rows * (BaseCellSize + BaseCellGap))));

            _cellSize = Mathf.Max(18f, BaseCellSize * scale);
            _cellGap = Mathf.Max(4f, BaseCellGap * scale);

            float contentWidth = columns * (_cellSize + _cellGap) - _cellGap;
            float contentHeight = rows * (_cellSize + _cellGap) - _cellGap;

            float openingWidth = Mathf.Max(contentWidth + ContentPadding * 2f, 330f);
            float openingHeight = HeaderHeight + contentHeight + LegendHeight + 4f;
            if (openingWidth / openingHeight < OpeningAspect)
                openingWidth = openingHeight * OpeningAspect;
            else
                openingHeight = openingWidth / OpeningAspect;

            float width = openingWidth / (PanelInnerRight - PanelInnerLeft);
            float height = width / PanelAspect;

            float fit = Mathf.Min(1f, Mathf.Min(maxWidth / width, maxHeight / height));
            width *= fit;
            height *= fit;

            var panel = new Rect(
                (Screen.width - width) * 0.5f,
                (Screen.height - height) * 0.5f,
                width,
                height);

            var opening = new Rect(
                panel.x + panel.width * PanelInnerLeft,
                panel.y + panel.height * PanelInnerTop,
                panel.width * (PanelInnerRight - PanelInnerLeft),
                panel.height * (PanelInnerBottom - PanelInnerTop));

            float contentTop = opening.y + HeaderHeight;
            float contentBottom = opening.yMax - LegendHeight - 4f;
            var contentRect = new Rect(
                opening.center.x - contentWidth * 0.5f,
                contentTop + Mathf.Max(0f, (contentBottom - contentTop - contentHeight) * 0.5f),
                contentWidth,
                contentHeight);

            UiTheme.DrawDim();
            if (_panelTexture != null)
                GUI.DrawTexture(panel, _panelTexture, ScaleMode.StretchToFill, true);
            else
                UiTheme.DrawPanel(panel, UiTheme.Gold, false);

            UiTheme.DrawLabelShadow(
                new Rect(opening.x + 4f, opening.y + 4f, opening.width - 8f, 24f),
                "地 牢 地 图",
                UiTheme.TitleCenter,
                new Color(0.93f, 0.79f, 0.47f, 1f));

            string subtitle = runManager != null
                ? $"第 {runManager.CurrentFloor} 层 · {runManager.CurrentThemeName}"
                : "未知楼层";
            UiTheme.DrawLabelShadow(
                new Rect(opening.x + 6f, opening.y + 27f, opening.width - 12f, 16f),
                subtitle,
                UiTheme.Center,
                new Color(0.68f, 0.66f, 0.62f, 1f));

            UiTheme.DrawDivider(new Rect(
                opening.x + 8f,
                opening.y + HeaderHeight - 6f,
                opening.width - 16f,
                1f));

            DrawConnections(contentRect, minX, maxY);

            for (int i = 0; i < rooms.Count; i++)
            {
                RoomView room = rooms[i];
                if (!IsVisible(room)) continue;

                Rect cell = CellRect(room, contentRect, minX, maxY);
                bool visited = room.IsVisited;
                bool current = tracker != null && tracker.CurrentRoom == room;

                Color accent = RoomTypePalette.Accent(room.RoomType);
                Color fill = visited
                    ? Color.Lerp(accent, UiTheme.Inset, 0.72f)
                    : new Color(0.055f, 0.05f, 0.07f, 1f);

                if (_mapTileBase != null)
                {
                    UiTheme.Fill(cell, new Color(0.025f, 0.03f, 0.06f, 0.6f));
                    GUI.DrawTexture(cell, _mapTileBase, ScaleMode.ScaleToFit, true);

                    if (current)
                    {
                        if (_iconCurrent != null)
                            GUI.DrawTexture(cell, _iconCurrent, ScaleMode.ScaleToFit, true);
                        else if (_mapTileCurrent != null)
                            GUI.DrawTexture(cell, _mapTileCurrent, ScaleMode.ScaleToFit, true);
                    }
                    else if (!visited)
                    {
                        UiTheme.Fill(cell, new Color(0.015f, 0.012f, 0.03f, 0.45f));

                        // Boss 房一旦出现在地图上（与已探索房间相邻）就直接暴露骷髅图标，
                        // 让玩家知道该往哪走，其余特殊房仍保持未知。
                        if (room.RoomType == RoomType.Boss && _iconBoss != null)
                            DrawPaintedIcon(cell, _iconBoss, 0.66f, Color.white);
                        else if (_iconUnknown != null)
                            DrawPaintedIcon(cell, _iconUnknown, 0.62f, Color.white);
                        else if (_mapUnknownOverlay != null)
                            GUI.DrawTexture(cell, _mapUnknownOverlay, ScaleMode.ScaleToFit, true);
                    }

                    if (current)
                    {
                        UiTheme.DrawOutline(
                            new Rect(cell.x - 2f, cell.y - 2f, cell.width + 4f, cell.height + 4f),
                            new Color(UiTheme.GoldBright.r, UiTheme.GoldBright.g, UiTheme.GoldBright.b, 0.55f),
                            1f);
                    }
                    else if (visited)
                    {
                        UiTheme.DrawOutline(
                            cell,
                            new Color(0.62f, 0.50f, 0.30f, 0.35f),
                            1f);
                    }
                }
                else
                {
                    UiTheme.DrawInset(cell, fill);
                    UiTheme.DrawOutline(
                        cell,
                        current ? UiTheme.GoldBright : visited ? new Color(accent.r, accent.g, accent.b, 0.55f) : UiTheme.GoldDim,
                        current ? 2f : 1f);
                }

                DrawRoomIcon(room, cell, visited);
            }

            DrawLegend(opening);
        }

        private void DrawLegend(Rect opening)
        {
            float y = opening.yMax - LegendHeight + 4f;
            float totalWidth = Mathf.Min(6f * 62f, opening.width - 16f);
            float step = totalWidth / 6f;
            float x = opening.center.x - totalWidth * 0.5f;
            UiTheme.DrawDivider(new Rect(opening.x + 8f, y - 4f, opening.width - 16f, 1f));

            x = DrawLegendItem(x, y, step, _iconShop, "商店");
            x = DrawLegendItem(x, y, step, _iconTreasure, "宝箱");
            x = DrawLegendItem(x, y, step, _iconBoss, "Boss");
            x = DrawLegendItem(x, y, step, _iconStart, "起点");
            x = DrawLegendItem(x, y, step, _iconCurrent, "当前");
            DrawLegendItem(x, y, step, _iconUnknown, "未知");
        }

        private static float DrawLegendItem(float x, float y, float step, Texture2D icon, string label)
        {
            const float size = 18f;
            if (icon != null)
                GUI.DrawTexture(new Rect(x, y - 2f, size, size), icon, ScaleMode.ScaleToFit, true);

            UiTheme.DrawLabelShadow(
                new Rect(x + size + 3f, y - 2f, Mathf.Max(20f, step - size - 4f), 18f),
                label,
                UiTheme.Small,
                new Color(0.76f, 0.70f, 0.60f, 1f));
            return x + step;
        }

        private static void DrawPaintedIcon(Rect cell, Texture2D icon, float scale, Color tint)
        {
            if (icon == null) return;
            float size = cell.width * scale;
            Color previous = GUI.color;
            GUI.color = tint;
            GUI.DrawTexture(
                new Rect(cell.center.x - size * 0.5f, cell.center.y - size * 0.5f, size, size),
                icon,
                ScaleMode.ScaleToFit,
                true);
            GUI.color = previous;
        }

        private void DrawConnections(Rect contentRect, int minX, int maxY)
        {
            var rooms = builder.Rooms;

            for (int i = 0; i < rooms.Count; i++)
            {
                RoomView room = rooms[i];
                if (!IsVisible(room)) continue;

                RoomNode node = builder.Data.GetRoom(room.GridPosition);
                if (node == null) continue;

                Rect a = CellRect(room, contentRect, minX, maxY);

                for (int n = 0; n < node.Neighbors.Count; n++)
                {
                    Vector2Int neighborGrid = node.Neighbors[n].Grid;

                    if (neighborGrid.x < room.GridPosition.x) continue;
                    if (neighborGrid.x == room.GridPosition.x && neighborGrid.y < room.GridPosition.y) continue;

                    RoomView other = builder.GetRoom(neighborGrid);
                    if (other == null || !IsVisible(other)) continue;

                    Rect b = CellRect(other, contentRect, minX, maxY);
                    Color link = room.IsVisited && other.IsVisited
                        ? new Color(0.82f, 0.66f, 0.34f, 0.95f)
                        : new Color(0.40f, 0.36f, 0.32f, 0.55f);

                    if (neighborGrid.x > room.GridPosition.x)
                    {
                        UiTheme.Fill(new Rect(a.xMax, a.center.y - 1f, _cellGap, 3f), link);
                    }
                    else
                    {
                        UiTheme.Fill(new Rect(a.center.x - 1f, b.yMax, 3f, _cellGap), link);
                    }
                }
            }
        }

        private bool IsVisible(RoomView room)
        {
            if (room == null) return false;
            if (room.IsVisited) return true;
            if (builder == null || builder.Data == null) return false;

            RoomNode node = builder.Data.GetRoom(room.GridPosition);
            if (node == null) return false;

            for (int i = 0; i < node.Neighbors.Count; i++)
            {
                RoomView neighbor = builder.GetRoom(node.Neighbors[i].Grid);
                if (neighbor != null && neighbor.IsVisited) return true;
            }

            return false;
        }

        private void DrawRoomIcon(RoomView room, Rect cell, bool visited)
        {
            if (!visited) return; // 未探索房间已绘制问号云

            DrawPaintedIcon(cell, GetRoomIcon(room), 0.66f, Color.white);
        }

        private Texture2D GetRoomIcon(RoomView room)
        {
            switch (room.RoomType)
            {
                case RoomType.Start:
                    return _iconStart;
                case RoomType.Shop:
                    return _iconShop;
                case RoomType.Treasure:
                    return _iconTreasure;
                case RoomType.Boss:
                    return _iconBoss;
                default:
                    return null;
            }
        }

        private Rect CellRect(RoomView room, Rect contentRect, int minX, int maxY)
        {
            float x = contentRect.x + (room.GridPosition.x - minX) * (_cellSize + _cellGap);
            float y = contentRect.y + (maxY - room.GridPosition.y) * (_cellSize + _cellGap);
            return new Rect(x, y, _cellSize, _cellSize);
        }

        private static bool IsTabHeld()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null) return keyboard.tabKey.isPressed;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKey(KeyCode.Tab);
#else
            return false;
#endif
        }
    }
}

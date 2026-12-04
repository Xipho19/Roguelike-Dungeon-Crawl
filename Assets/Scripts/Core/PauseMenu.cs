using Roguelike.Audio;
using Roguelike.Combat;
using Roguelike.UI;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Roguelike.Core
{
    /// <summary>
    /// Esc 暂停：冻结时间并显示像素地牢风格的暂停面板。
    /// 结算界面（失败 / 通关）打开时自动退出暂停。
    /// </summary>
    public sealed class PauseMenu : MonoBehaviour
    {
        [SerializeField] private RunManager runManager;

        private const float PausePlateLeft = 0.158f;
        private const float PausePlateRight = 0.846f;
        private const float PausePlate1Top = 0.148f;
        private const float PausePlate1Bottom = 0.313f;
        private const float PausePlate2Top = 0.374f;
        private const float PausePlate2Bottom = 0.557f;
        private const float PausePlate3Top = 0.617f;
        private const float PausePlate3Bottom = 0.800f;

        private static Texture2D _panelTexture;
        private static bool _panelTextureSearched;

        private static Texture2D PausePanelTexture
        {
            get
            {
                if (!_panelTextureSearched)
                {
                    _panelTextureSearched = true;
                    _panelTexture = Resources.Load<Texture2D>("UI/HUD/pause_panel");
                }
                return _panelTexture;
            }
        }

        private bool _paused;
        private bool _musicDragging;
        private bool _sfxDragging;

        public bool IsPaused => _paused;

        private void Awake()
        {
            if (runManager == null) runManager = FindFirstObjectByType<RunManager>();
        }

        private void Update()
        {
            if (runManager != null && runManager.State != RunManager.RunState.Playing)
            {
                if (_paused) SetPaused(false);
                return;
            }

            if (CombatDebugHud.IsInventoryOpen) return;
            if (WasPausePressed()) SetPaused(!_paused);
        }

        public void SetPaused(bool paused)
        {
            if (_paused && !paused)
                AudioService.SaveAudioSettings();

            _paused = paused;
            Time.timeScale = paused ? 0f : 1f;
        }

        private void OnDisable()
        {
            AudioService.SaveAudioSettings();
            if (!_paused) return;

            _paused = false;
            Time.timeScale = 1f;
        }

        private void OnGUI()
        {
            if (!_paused) return;

            UiTheme.DrawDim();

            Texture2D art = PausePanelTexture;
            float aspect = art != null ? art.width / (float)art.height : 0.87f;
            const float topBarHeight = 58f;
            float maxWidth = Mathf.Min(680f, Screen.width - 60f);
            float maxHeight = Screen.height - topBarHeight - 24f;
            float height = Mathf.Min(maxHeight, maxWidth / aspect);
            float width = height * aspect;
            var panel = new Rect(
                (Screen.width - width) * 0.5f,
                Mathf.Max(topBarHeight + 8f, (Screen.height - height) * 0.5f),
                width,
                height);

            if (art != null)
                GUI.DrawTexture(panel, art, ScaleMode.StretchToFill, true);
            else
                UiTheme.DrawPanel(panel, UiTheme.Gold, false);

            UiTheme.DrawLabelShadow(
                new Rect(panel.x + panel.width * 0.12f, panel.y + panel.height * 0.075f,
                    panel.width * 0.76f, panel.height * 0.065f),
                "暂 停",
                UiTheme.FloorTitle,
                UiTheme.GoldBright);

            Rect plate1 = GetPlateRect(panel, PausePlate1Top, PausePlate1Bottom);
            Rect plate2 = GetPlateRect(panel, PausePlate2Top, PausePlate2Bottom);
            Rect plate3 = GetPlateRect(panel, PausePlate3Top, PausePlate3Bottom);

            if (DrawPlateButton(plate1, "继续游戏  Esc", true))
                SetPaused(false);

            DrawAudioRow(plate2, 0.24f, "音乐音量", AudioService.MusicVolume, UiTheme.Gold,
                ref _musicDragging, AudioService.SetMusicVolume);
            DrawAudioRow(plate2, 0.62f, "音效音量", AudioService.SfxVolume, UiTheme.Shield,
                ref _sfxDragging, AudioService.SetSfxVolume);

            if (DrawPlateButton(plate3, "保存并返回主页", false, plate3.height * 0.045f))
            {
                SetPaused(false);
                if (runManager != null && !runManager.SuspendRunToMainMenu())
                    SetPaused(true);
            }

        }

        private static Rect GetPlateRect(Rect panel, float top, float bottom)
        {
            return new Rect(
                panel.x + panel.width * PausePlateLeft,
                panel.y + panel.height * top,
                panel.width * (PausePlateRight - PausePlateLeft),
                panel.height * (bottom - top));
        }

        private static bool DrawPlateButton(Rect plate, string label, bool primary, float labelOffsetY = 0f)
        {
            float press;
            Rect draw = UiTheme.AnimateButton(plate, label, out press, true);
            float inset = Mathf.Clamp(draw.height * 0.1f, 4f, 10f);
            var inner = new Rect(
                draw.x + inset,
                draw.y + inset,
                draw.width - inset * 2f,
                draw.height - inset * 2f);

            bool hovered = plate.Contains(Event.current.mousePosition);
            if (hovered || press > 0.02f)
            {
                UiTheme.Fill(inner, new Color(1f, 0.82f, 0.35f, 0.08f + press * 0.08f));
                UiTheme.DrawOutline(inner, primary ? UiTheme.GoldBright : UiTheme.Gold, 1f);
            }

            if (press > 0f)
                UiTheme.Fill(inner, new Color(0f, 0f, 0f, press * 0.22f));

            var labelRect = new Rect(draw.x, draw.y + labelOffsetY, draw.width, draw.height);
            UiTheme.DrawLabelShadow(
                labelRect,
                label,
                primary ? UiTheme.TitleCenter : UiTheme.FloorTitle,
                primary ? UiTheme.GoldBright : UiTheme.Text);

            return GUI.Button(plate, GUIContent.none, GUIStyle.none);
        }

        private static void DrawAudioRow(
            Rect plate,
            float yRatio,
            string label,
            float value,
            Color fill,
            ref bool dragging,
            System.Action<float> apply)
        {
            float rowY = plate.y + plate.height * yRatio;
            float rowH = plate.height * 0.26f;
            float labelW = plate.width * 0.26f;
            float sliderX = plate.x + plate.width * 0.35f;
            float sliderW = plate.width * 0.40f;
            float percentW = plate.width * 0.14f;

            UiTheme.DrawLabelShadow(
                new Rect(plate.x + plate.width * 0.07f, rowY, labelW, rowH),
                label,
                UiTheme.Small,
                UiTheme.Text);

            var slider = new Rect(
                sliderX,
                rowY + rowH * 0.25f,
                sliderW,
                Mathf.Clamp(rowH * 0.5f, 10f, 18f));
            float next = DrawVolumeSlider(slider, value, ref dragging, fill);
            if (!Mathf.Approximately(next, value)) apply(next);

            UiTheme.DrawLabelShadow(
                new Rect(plate.xMax - plate.width * 0.09f - percentW, rowY, percentW, rowH),
                $"{Mathf.RoundToInt(next * 100f)}%",
                UiTheme.Tiny,
                UiTheme.GoldBright);
        }

        private static float DrawVolumeSlider(Rect rect, float value, ref bool dragging, Color fill)
        {
            UiTheme.DrawInset(rect, new Color(0.035f, 0.03f, 0.045f, 1f));

            float fillWidth = Mathf.Max(0f, (rect.width - 4f) * Mathf.Clamp01(value));
            if (fillWidth > 0f)
            {
                UiTheme.Fill(new Rect(rect.x + 2f, rect.y + 2f, fillWidth, rect.height - 4f), fill);
                UiTheme.Fill(new Rect(rect.x + 2f, rect.y + 2f, fillWidth, 1f), new Color(1f, 1f, 1f, 0.18f));
            }

            float handleX = rect.x + 2f + (rect.width - 4f) * Mathf.Clamp01(value);
            var handle = new Rect(handleX - 5f, rect.y - 3f, 10f, rect.height + 6f);
            UiTheme.Fill(handle, UiTheme.GoldBright);
            UiTheme.DrawOutline(handle, new Color(0.18f, 0.13f, 0.05f, 1f), 1f);

            Event e = Event.current;
            if (e.type == EventType.MouseDown && rect.Contains(e.mousePosition))
            {
                dragging = true;
                e.Use();
            }

            if (dragging)
            {
                if (e.type == EventType.MouseDrag || e.type == EventType.MouseDown)
                {
                    value = Mathf.Clamp01((e.mousePosition.x - rect.x) / Mathf.Max(1f, rect.width));
                    e.Use();
                }
                else if (e.type == EventType.MouseUp)
                {
                    value = Mathf.Clamp01((e.mousePosition.x - rect.x) / Mathf.Max(1f, rect.width));
                    dragging = false;
                    e.Use();
                }
            }

            return value;
        }

        private static bool WasPausePressed()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null) return keyboard.escapeKey.wasPressedThisFrame;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Escape);
#else
            return false;
#endif
        }
    }
}

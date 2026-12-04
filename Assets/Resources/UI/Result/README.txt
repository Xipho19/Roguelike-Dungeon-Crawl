结算界面素材（项目方提供，已做透明背景与紧裁）

文件：
- victory_panel.png：通关面板（1861×1188，金冠月桂 + 金色帷幔，内部藏青皮革）
- defeat_panel.png：失败面板（1895×1185，双角骷髅 + 暗红帷幔，内部近黑皮革）
- result_button.png：金色石质按钮皮肤（512×192，暗石板 + 金框）

导入设置（全部）：
- Texture Type: Sprite / Single
- Max Size: 面板 2048，按钮 256
- Compression: Uncompressed
- Filter Mode: Bilinear
- Wrap Mode: Clamp
- Mip Maps: Off
- Alpha Is Transparency: On

接入说明：
- `RunManager` 在 OnGUI 结算界面按纹理比例缩放面板（最大宽 660、四周留 64px），
  面板四边透明，直接 StretchToFill 绘制。
- 标题、副标题、分隔线、正文、金币行、按钮均按面板高度的比例定位，
  避开顶部王冠/骷髅装饰（约 0.27H 处开始标题）。
- `UiTheme.DrawArtButton` 用 result_button 皮肤绘制按钮（保持 2.67:1 比例，
  StretchToFill + 悬停金色描边），缺失时回退 `UiTheme.DrawButton`。
- 传送门确认框的「否 / 是」按钮也复用同一皮肤。
- 金币行图标改为 `UI/HUD/icons/icon_coin` 纹理，缺失时回退 `UiTheme.DrawCoinIcon`。

处理脚本：`Tools/process_result_ui.py`
原图：`Docs/ResultUI_Source/*_source.png`

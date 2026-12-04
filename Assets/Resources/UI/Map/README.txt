地图 UI 素材（项目方提供，已做透明背景与紧裁）

文件：
- map_panel.png：石框地图面板（1843×1200，中心为藏青皮革内开口，外圈石板+金饰+骷髅角饰）
- map_tile_base.png：已探索房间底砖（128×128，深蓝圆角）
- map_tile_current.png：旧版当前房间底砖（保留作回退）
- map_unknown_overlay.png：旧版未探索覆盖层（保留作回退）
- icons/icon_shop.png：金币（商店）
- icons/icon_treasure.png：宝箱（宝箱房）
- icons/icon_boss.png：双角骷髅（Boss 房）
- icons/icon_start.png：石阶+符文碑（起点房）
- icons/icon_unknown.png：墨雾问号（未探索）
- icons/icon_current.png：青色法阵（当前房间整块覆盖）

来源：
- 项目方提供原图：Docs/MapUI_Source/map_panel_source.png、map_icons_source.png
- 处理脚本：Tools/process_map_panel.py（uv run --with pillow --with scipy --with numpy python Tools/process_map_panel.py）

导入设置：
- 全部：Texture Type Sprite / Single，Compression Uncompressed，Filter Mode Bilinear，Wrap Mode Clamp，Mip Maps Off，Alpha Is Transparency
- map_panel：Max Size 2048
- icons：Max Size 256

接入说明（MapUI.cs）：
- Awake 通过 Resources.Load<Texture2D> 读取面板与图标。
- 面板按原始宽高比适配屏幕（留 48px 边距），内开口比例常量：
  Left 0.0988 / Right 0.9012 / Top 0.1525 / Bottom 0.8475。
- 标题、副标题、分隔线、地图网格、图例全部绘制在内开口内。
- 房间格子在 34px 基础上按可用空间自动缩小（最小 18px），保证不溢出石框。
- 房间绘制：
  - 所有可见房间先铺暗底 + map_tile_base；
  - 当前房间再叠 icon_current（青色法阵）并加金色外描边；
  - 未探索房间叠 45% 暗色：Boss 房直接显示 icon_boss（骷髅），其余显示 icon_unknown（问号云）；
  - 已访问的普通房间只显示底砖 + 弱金描边；
  - 起点/商店/宝箱/Boss 房叠对应图标。
- 图例：商店 / 宝箱 / Boss / 起点 / 当前 / 未知。
- 面板缺失时回退到旧的 UiTheme.DrawPanel 绘制。

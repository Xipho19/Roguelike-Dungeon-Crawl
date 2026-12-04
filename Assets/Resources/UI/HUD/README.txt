HUD 美术资源（项目方提供，已做透明背景处理）

文件：
- top_bar.png：顶部状态栏，5066×415；左右各 500px 为骷髅端头，中间石墙可横向拉伸
- icons/icon_heart.png：生命
- icons/icon_shield.png：护盾
- icons/icon_coin.png：金币
- icons/icon_map.png：TAB 地图前的卷轴图标
- icons/icon_backpack.png：背包按钮
- icons/icon_swords.png：楼层 / 主题图标
- weapon_slot.png：右下角双武器槽的方形槽位底图（128×128，透明背景）
- inventory_panel.png：背包面板（1024×768，透明背景；7×5 凹槽、顶部标题牌、右上关闭 X）
- pause_panel.png：暂停面板（860×988，透明背景；三块空白按钮板、四角骷髅）

导入设置：
- top_bar.png：Texture Type Default，Max Size 4096，Uncompressed，
  Filter Mode Bilinear，Wrap Mode Clamp，Mip Maps Off
- icons / weapon_slot：Texture Type Sprite (Single)，Max Size 128–256，Uncompressed，
  Filter Mode Point，Wrap Mode Clamp，Mip Maps Off

接入说明：
- CombatDebugHud 通过 Resources.Load<Texture2D>("UI/HUD/top_bar") 读取顶栏；
  DrawTopBarArt 用 TopBarCapUv = 500/5066 做三段九宫格。
- 图标通过 CombatDebugHud 的 floorIcon / heartIcon / shieldIcon /
  coinIcon / backpackIcon / mapIcon 字段引用。
- 图标源图是 2×3 图标组合集，处理时已剔除棋盘格背景，并只保留每个图标的主体连通区域。
- WeaponHud 通过 Resources.Load<Texture2D>("UI/HUD/weapon_slot") 读取武器槽底图；
  DrawWeaponSlot 在 42×42 的槽位内绘制底图，武器图标内缩 7px，选中时叠加金色描边。
- CombatDebugHud 通过 Resources.Load<Texture2D>("UI/HUD/inventory_panel") 读取背包面板；
  网格为 7 列 × 5 行、每页 35 件，滚轮或底部 < > 翻页；标题牌显示「背 包 · N 件」；
  右上角 X 是可点击关闭区，B/Esc 仍可关闭；空背包会显示空状态提示。
- 背包网格归一化坐标：Left 0.0696 / Right 0.9298 / Top 0.1861 / Bottom 0.9058；
  图标与名称按槽位大小自适应（小窗口用 10px 名称，大窗口用 12px）。
- PauseMenu 通过 Resources.Load<Texture2D>("UI/HUD/pause_panel") 读取暂停面板；
  三块按钮板的归一化 Y 区间：0.148–0.313 / 0.374–0.557 / 0.617–0.800，X 0.158–0.846；
  上板为「继续游戏 Esc」，中板为音乐/音效滑条，下板为「保存并返回主页」；
  标题放在顶部骷髅之间的暗区，中板两行文字与滑条全部收在按钮板内，底部不再叠加提示文字；
  面板整体避让顶部 58px 状态栏，按屏幕高度等比缩放。

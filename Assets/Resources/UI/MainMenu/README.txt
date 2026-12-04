主菜单美术资源（项目自制）

文件：
- main_menu_background.png：2848×1600 暗黑地牢入口背景（AI 插画；石拱、旗帜、锁链、火把、台阶、雾气）
- main_menu_title.png：600×120 金色像素标题“地牢回响”
- main_menu_frame.png：全屏金色边框与角饰
- main_menu_crest.png：标题后方的冒险者纹章
- main_menu_divider.png：标题下方分隔线
- main_menu_button_frame.png：按钮九宫格边框（旧按钮素材，保留）
- menu_frame.png：开始界面背景边框（1024×542，中心透明，用来框住背景插画）
- menu_button_normal.png / menu_button_primary.png / menu_button_danger.png：开始界面按钮皮肤（472×162 / 478×185 / 492×163；普通 / 主操作青色 / 退出红色），从项目方 UI kit 第 2 行直接裁出并抠掉背景
- menu_hint_bar.png：开始界面底部提示条（508×64，已裁掉顶部残线与底部碎片）
- 按钮原图：`Docs/MainMenu_Source/ui_kit_source.png`；重新生成：`uv run --with pillow --with numpy python Tools/process_main_menu_buttons.py`

导入设置：
- 背景：Texture Type Default，Filter Mode Bilinear，max Texture Size 4096，Uncompressed，Mip Maps Off，Wrap Mode Clamp
- menu_frame / menu_button_* / menu_hint_bar：Default，Bilinear，Uncompressed，Mip Maps Off，Clamp
- 其余像素 UI：Filter Mode Point，Compression Uncompressed，Mip Maps Off

开始界面接入说明：
- MainMenuUI 不再加载旧 main_menu_frame.png，改为在 DrawBackdrop 中把 menu_frame.png 作为背景边框：
  按 1.889 宽高比适配屏幕（避让底部栏），背景图裁切绘制到框内开口
  （左右 7.23%–92.77%，上下 9.96%–90.04%）。
- 标题、主按钮、次级按钮行和提示条都绘制在框内；标题字号按屏幕高度缩放。
- DrawKitButton 使用按源图比例的 9-slice（`UiTheme.DrawNineSliceRatio`）绘制三种按钮皮肤：主操作=青色 primary、次级=normal、退出=danger；悬停时提亮并描边，按下时下沉/缩小/压暗并弹簧回弹。
- 菜单结构：主按钮（开始/继续）→ 次级按钮行（新游戏/局外成长/操作说明/退出游戏）→ 底部提示条 menu_hint_bar。

注意：
- main_menu_background.png 已替换为项目方提供的 2848×1600 插画，不再由旧脚本生成。
- Tools/generate_main_menu_art.py 与 Tools/enhance_main_menu_background.py 只用于重建其余像素 UI；运行前请先备份该背景图。

字体：Assets/Resources/UI/ArkPixel12.ttf（SIL OFL 1.1）

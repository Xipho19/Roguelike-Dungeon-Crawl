"""提取第 5 层（遗迹）用的 FBU「Green Sewer」32×32 地板、墙体与场景道具。

素材来源（全部来自 FBU 的免费图块包，授权见 Docs/FBU_Source/CREDITS.txt）：
- FBU's Tileset Package / Green Sewer / tilea5snake.png → 苔绿石板地板（32×32，取上方图块）
- FBU's Tileset Package / Green Sewer / tilea4snake.png → 苔绿砖墙（32×32）
- FBU's Tileset Package / Green Sewer / tileesnake.png → 绿光神龛、苔柱、木箱、树桩、
  骸骨堆、碎石、兜帽幽灵、双角石像
- FBU's Tileset Package / Green Sewer / other2snake.png → 绿色水面涟漪（静帧）

与第 1–4 层一致的约定：
- 地板取 32×32 单元，PPU 32 → 1×1 世界单位，矩形平铺
- 墙体横竖各一张 32×32；竖墙使用横墙贴图旋转 90°，保证接缝一致
- 道具只从"完整物件"裁切（坐标由连通域分析与高倍放大确认）
"""

from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
FBU = Path(r"C:/Users/houboxuan/Downloads/FBU 图块包 Tileset Package/FBU 图块包 Tileset Package")
GS = FBU / "FBU's Tileset Package/Green Sewer"

FLOOR_SHEET = GS / "tilea5snake.png"
WALL_SHEET = GS / "tilea4snake.png"
E_SHEET = GS / "tileesnake.png"
O_SHEET = GS / "other2snake.png"

OUT = ROOT / "Assets/Art/FBU/GreenSewer"
PROPS = OUT / "props"
SRC = ROOT / "Docs/FBU_Source"

# 地板：A5 上方图块（苔绿石板），32×32 一格 = 1 世界单位
FLOOR_CROP = (0, 0, 32, 32)

# 墙体：A4 明亮苔绿砖块；横墙直接用，竖墙旋转 90° 保证纵向接缝
WALL_CROP = (0, 0, 32, 32)

# tileesnake：完整物件
E_PROPS = {
    "prop_green_shrine": (176, 192, 247, 256),       # 绿光骷髅神龛
    "prop_green_pillar": (160, 0, 192, 64),           # 苔藓石柱（2 格高，立柱位）
    "prop_green_crate": (192, 64, 224, 96),           # 带面孔的木箱（可破坏）
    "prop_green_stump": (160, 64, 192, 96),           # 苔藓树桩（可破坏/瓮位）
    "prop_green_log": (160, 96, 192, 128),            # 苔藓原木
    "prop_green_skull_pile": (192, 96, 224, 128),     # 骸骨堆（实心）
    "prop_green_rocks": (224, 96, 256, 128),          # 碎石
    "prop_green_hood": (192, 448, 224, 512),          # 红眼兜帽幽灵
    "prop_green_horn_statue": (224, 320, 256, 384),   # 双角石像（实心）
}

# other2snake：水面涟漪第一帧
O_PROPS = {
    "prop_green_splash": (96, 448, 128, 480),
}


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    PROPS.mkdir(parents=True, exist_ok=True)
    SRC.mkdir(parents=True, exist_ok=True)

    for src, name in [
        (GS / "tilea5snake.png", "GreenSewer_tilea5snake.png"),
        (WALL_SHEET, "GreenSewer_tilea4snake.png"),
        (E_SHEET, "GreenSewer_tileesnake.png"),
        (O_SHEET, "GreenSewer_other2snake.png"),
    ]:
        target = SRC / name
        if not target.exists():
            target.write_bytes(src.read_bytes())

    floor = Image.open(FLOOR_SHEET).convert("RGBA")
    wall = Image.open(WALL_SHEET).convert("RGBA")
    e_sheet = Image.open(E_SHEET).convert("RGBA")
    o_sheet = Image.open(O_SHEET).convert("RGBA")

    floor.crop(FLOOR_CROP).save(OUT / "floor_base.png", optimize=True)
    wall_h = wall.crop(WALL_CROP)
    wall_h.save(OUT / "wall_h.png", optimize=True)
    wall_h.transpose(Image.ROTATE_90).save(OUT / "wall_v.png", optimize=True)

    for name, box in E_PROPS.items():
        e_sheet.crop(box).save(PROPS / f"{name}.png", optimize=True)
    for name, box in O_PROPS.items():
        o_sheet.crop(box).save(PROPS / f"{name}.png", optimize=True)

    print(f"FBU Green Sewer tiles -> {OUT}")
    print(f"  floor {FLOOR_CROP}, wall {WALL_CROP} (+90° for vertical)")
    for name, box in list(E_PROPS.items()) + list(O_PROPS.items()):
        print(f"  {name} <- {box}")


if __name__ == "__main__":
    main()

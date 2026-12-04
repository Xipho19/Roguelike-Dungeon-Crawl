"""提取第 6 层「黑曜」用的 FBU 地板、墙体与神殿废墟道具。

素材来源（全部来自 FBU 的免费图块包，授权见 Docs/FBU_Source/CREDITS.txt）：
- FBU's Tileset Package / Mountain Set / outsidea51.png        → 灰蓝石板地板（32×32）
- FBU's Tileset Package / Dungeon Bonus / 23207155.png         → 灰石砖墙（64×64）
- FBU's Tileset Package / Ancient Forest / outsidebforest2.png → 石拱门、石箱
- FBU's Tileset Package / Ancient Forest / tilecn.png          → 天使石像、石尖塔、枯树
- FBU's Tileset Package / Mountain Set / outsidec.png          → 紫/蓝/红黑曜水晶

约定：
- 地板 32×32，PPU 32 → 1×1 世界单位
- 墙体 64×64，PPU 64 → 1×1 世界单位；竖墙旋转 90°
- 道具只从完整物件裁切（坐标由连通域分析与放大预览确认）
"""

from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
FBU = Path(r"C:/Users/houboxuan/Downloads/FBU 图块包 Tileset Package/FBU 图块包 Tileset Package")
MS = FBU / "FBU's Tileset Package/Mountain Set"
DB = FBU / "FBU's Tileset Package/Dungeon Bonus"
AF = FBU / "FBU's Tileset Package/Ancient Forest"

FLOOR_SHEET = MS / "outsidea51.png"
WALL_SHEET = DB / "23207155.png"
AF2_SHEET = AF / "outsidebforest2.png"
CN_SHEET = AF / "tilecn.png"
OC_SHEET = MS / "outsidec.png"

OUT = ROOT / "Assets/Art/FBU/Obsidian"
PROPS = OUT / "props"
SRC = ROOT / "Docs/FBU_Source"

# 地板：灰蓝鹅卵石，32×32 一格 = 1 世界单位
FLOOR_CROP = (0, 192, 32, 224)

# 墙体：灰石砖墙，64×64 一格 = 1 世界单位
WALL_CROP = (64, 0, 128, 64)

# Ancient Forest：石造废墟
AF2_PROPS = {
    "prop_obsidian_arch": (3, 160, 96, 256),        # 石拱门（神龛位）
    "prop_obsidian_chest": (170, 275, 202, 307),    # 石箱（宝箱）
}

CN_PROPS = {
    "prop_obsidian_guardian": (133, 424, 190, 512), # 天使石像（立柱）
    "prop_obsidian_spire": (320, 128, 352, 192),    # 石尖塔/断柱
}

# Mountain Set：黑曜水晶
OC_PROPS = {
    "prop_obsidian_crystal_purple": (32, 192, 64, 256),
    "prop_obsidian_crystal_blue": (64, 192, 96, 256),
    "prop_obsidian_shard_purple": (32, 224, 64, 256),
    "prop_obsidian_shard_blue": (64, 224, 96, 256),
}

# 灰白石造道具统一预染成黑曜石色，避免在紫黑场景里出现白 marble / 灰石头
STONE_FACTOR = (0.35, 0.26, 0.50)


def tint_stone(im):
    r, g, b, a = im.split()
    r = r.point(lambda v: int(v * STONE_FACTOR[0]))
    g = g.point(lambda v: int(v * STONE_FACTOR[1]))
    b = b.point(lambda v: int(v * STONE_FACTOR[2]))
    return Image.merge("RGBA", (r, g, b, a))


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    PROPS.mkdir(parents=True, exist_ok=True)
    SRC.mkdir(parents=True, exist_ok=True)

    for src, name in [
        (FLOOR_SHEET, "MountainSet_outsidea51.png"),
        (WALL_SHEET, "DungeonBonus_23207155.png"),
        (AF2_SHEET, "AncientForest_outsidebforest2.png"),
        (CN_SHEET, "AncientForest_tilecn.png"),
        (OC_SHEET, "MountainSet_outsidec.png"),
    ]:
        target = SRC / name
        if not target.exists():
            target.write_bytes(src.read_bytes())

    floor = Image.open(FLOOR_SHEET).convert("RGBA")
    wall = Image.open(WALL_SHEET).convert("RGBA")
    af2 = Image.open(AF2_SHEET).convert("RGBA")
    cn = Image.open(CN_SHEET).convert("RGBA")
    oc = Image.open(OC_SHEET).convert("RGBA")

    floor.crop(FLOOR_CROP).save(OUT / "floor_base.png", optimize=True)
    wall_h = wall.crop(WALL_CROP)
    wall_h.save(OUT / "wall_h.png", optimize=True)
    wall_h.transpose(Image.ROTATE_90).save(OUT / "wall_v.png", optimize=True)

    for name, box in AF2_PROPS.items():
        tint_stone(af2.crop(box)).save(PROPS / f"{name}.png", optimize=True)
    for name, box in CN_PROPS.items():
        tint_stone(cn.crop(box)).save(PROPS / f"{name}.png", optimize=True)
    for name, box in OC_PROPS.items():
        oc.crop(box).save(PROPS / f"{name}.png", optimize=True)

    # 共享碎石也预染成黑曜石色，作为地面碎块
    rubble = Image.open(ROOT / "Assets/Art/FBU/Dungeon/props/prop_rubble.png").convert("RGBA")
    tint_stone(rubble).save(PROPS / "prop_obsidian_rubble.png", optimize=True)

    print(f"FBU Obsidian tiles -> {OUT}")
    print(f"  floor {FLOOR_CROP} (32px, PPU32), wall {WALL_CROP} (64px, PPU64, +90° vertical)")
    for name, box in list(AF2_PROPS.items()) + list(CN_PROPS.items()) + list(OC_PROPS.items()):

        print(f"  {name} <- {box}")


if __name__ == "__main__":
    main()

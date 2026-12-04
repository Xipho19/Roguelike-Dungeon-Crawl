"""提取 sampler_free_sampler 第 5 层 Boss（f2_tier2general）的 idle/run/attack/cast 帧。

源文件是 134×134 的水平动画条；所有动画统一裁到同一块内容区域。
身体位于裁切框左侧，导入时使用自定义 X 轴心让身体对准 Boss 根节点，
同时保留右侧的大范围双刃风暴。
"""

from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
SRC = Path(r"D:/BaiduNetdiskDownload/sampler_free_sampler/sampler_free_sampler/units/f2_tier2general")
OUT = ROOT / "Assets/Art/Bosses/Tier2General"
SOURCE_COPY = ROOT / "Docs/BossArtSource/Tier2General"
FRAME = 134

# 覆盖 breathing / run / attack / cast 的主体与双刃风暴；底边 124 保留脚底约 6px 余量。
CROP = (31, 32, 134, 124)
# 身体中心在裁切图中的归一化 X（(69-31)/103）。
PIVOT_X = 0.369


def extract(name, prefix):
    sheet = Image.open(SRC / f"f2_tier2general_{name}.png").convert("RGBA")
    count = sheet.width // FRAME
    for i in range(count):
        frame = sheet.crop((i * FRAME, 0, (i + 1) * FRAME, FRAME))
        frame.crop(CROP).save(OUT / f"{prefix}_{i:02d}.png", optimize=True)
    return count


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    SOURCE_COPY.mkdir(parents=True, exist_ok=True)

    for name in ("breathing", "run", "attack", "cast"):
        src = SRC / f"f2_tier2general_{name}.png"
        target = SOURCE_COPY / src.name
        if not target.exists():
            target.write_bytes(src.read_bytes())

    idle = extract("breathing", "idle")
    run = extract("run", "run")
    attack = extract("attack", "attack")
    cast = extract("cast", "cast")
    print(f"Tier2General -> {OUT}")
    print(f"  idle (breathing): {idle} frames, crop {CROP}, pivotX {PIVOT_X}")
    print(f"  run: {run} frames")
    print(f"  attack: {attack} frames")
    print(f"  cast: {cast} frames")


if __name__ == "__main__":
    main()

"""提取 sampler_free_sampler 第 4 层 Boss（f6_greatwhitenorth）的 idle/run/attack 帧。

源文件是 120×120 的水平动画条；三段动画统一裁到同一块内容区域。
身体位于裁切框左侧，导入时使用自定义 X 轴心让身体对准 Boss 根节点，
同时保留右侧的大范围冰晶爆发。
"""

from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
SRC = Path(r"D:/BaiduNetdiskDownload/sampler_free_sampler/sampler_free_sampler/units/f6_greatwhitenorth")
OUT = ROOT / "Assets/Art/Bosses/GreatWhiteNorth"
SOURCE_COPY = ROOT / "Docs/BossArtSource/GreatWhiteNorth"
FRAME = 120

# 覆盖 breathing / run / attack 的主体与冰晶；底边 110 保留脚底约 5px 余量。
CROP = (2, 4, 119, 110)
# 身体中心在裁切图中的归一化 X（(49.5-2)/117）。
PIVOT_X = 0.406


def extract(name, prefix):
    sheet = Image.open(SRC / f"f6_greatwhitenorth_{name}.png").convert("RGBA")
    count = sheet.width // FRAME
    for i in range(count):
        frame = sheet.crop((i * FRAME, 0, (i + 1) * FRAME, FRAME))
        frame.crop(CROP).save(OUT / f"{prefix}_{i:02d}.png", optimize=True)
    return count


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    SOURCE_COPY.mkdir(parents=True, exist_ok=True)

    for name in ("breathing", "run", "attack"):
        src = SRC / f"f6_greatwhitenorth_{name}.png"
        target = SOURCE_COPY / src.name
        if not target.exists():
            target.write_bytes(src.read_bytes())

    idle = extract("breathing", "idle")
    run = extract("run", "run")
    attack = extract("attack", "attack")
    print(f"GreatWhiteNorth -> {OUT}")
    print(f"  idle (breathing): {idle} frames, crop {CROP}, pivotX {PIVOT_X}")
    print(f"  run: {run} frames")
    print(f"  attack: {attack} frames")


if __name__ == "__main__":
    main()

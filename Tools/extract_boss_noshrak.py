"""提取 sampler_free_sampler 第 2 层 Boss（f3_grandmasternoshrak）的 idle/run/attack 帧。

源文件是 130×130 的水平动画条；三段动画统一裁到同一块内容区域，
运行时配合 BottomCenter 轴心，保证待机、移动、攻击切换不跳脚。
没有 cast 动画，墓穴 Boss 的攻击就是这套 35 帧的双段雷击。
"""

from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
SRC = Path(r"D:/BaiduNetdiskDownload/sampler_free_sampler/sampler_free_sampler/units/f3_grandmasternoshrak")
OUT = ROOT / "Assets/Art/Bosses/Noshrak"
SOURCE_COPY = ROOT / "Docs/BossArtSource/Noshrak"
FRAME = 130

# 覆盖 breathing / run / attack 的主体与雷光；
# 底边 118 保留脚底约 6px 余量，火焰/雷光贴地的少量像素被裁掉。
CROP = (13, 20, 130, 118)


def extract(name, prefix):
    sheet = Image.open(SRC / f"f3_grandmasternoshrak_{name}.png").convert("RGBA")
    count = sheet.width // FRAME
    for i in range(count):
        frame = sheet.crop((i * FRAME, 0, (i + 1) * FRAME, FRAME))
        frame.crop(CROP).save(OUT / f"{prefix}_{i:02d}.png", optimize=True)
    return count


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    SOURCE_COPY.mkdir(parents=True, exist_ok=True)

    for name in ("breathing", "run", "attack"):
        src = SRC / f"f3_grandmasternoshrak_{name}.png"
        target = SOURCE_COPY / src.name
        if not target.exists():
            target.write_bytes(src.read_bytes())

    idle = extract("breathing", "idle")
    run = extract("run", "run")
    attack = extract("attack", "attack")
    print(f"Noshrak -> {OUT}")
    print(f"  idle (breathing): {idle} frames, crop {CROP}")
    print(f"  run: {run} frames")
    print(f"  attack: {attack} frames")


if __name__ == "__main__":
    main()

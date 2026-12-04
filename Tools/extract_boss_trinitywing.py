"""提取 sampler_free_sampler 第 6 层 Boss（neutral_trinitywing）的 idle/run/attack 帧。

源文件是 100×100 的水平动画条；三段动画统一裁到同一块内容区域。
三翼裁决的攻击带大范围地面冰晶/暗焰，底边裁到脚底附近，
贴地的少量特效被裁掉，运行时配合 clamp 尺寸使用。
"""

from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
SRC = Path(r"D:/BaiduNetdiskDownload/sampler_free_sampler/sampler_free_sampler/units/neutral_trinitywing")
OUT = ROOT / "Assets/Art/Bosses/TrinityWing"
SOURCE_COPY = ROOT / "Docs/BossArtSource/TrinityWing"
FRAME = 100

# 覆盖 breathing / run / attack 的主体与三翼斩击；底边 90 保留脚底约 6px 余量。
CROP = (7, 0, 100, 90)


def extract(name, prefix):
    sheet = Image.open(SRC / f"neutral_trinitywing_{name}.png").convert("RGBA")
    count = sheet.width // FRAME
    for i in range(count):
        frame = sheet.crop((i * FRAME, 0, (i + 1) * FRAME, FRAME))
        frame.crop(CROP).save(OUT / f"{prefix}_{i:02d}.png", optimize=True)
    return count


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    SOURCE_COPY.mkdir(parents=True, exist_ok=True)

    for name in ("breathing", "run", "attack"):
        src = SRC / f"neutral_trinitywing_{name}.png"
        target = SOURCE_COPY / src.name
        if not target.exists():
            target.write_bytes(src.read_bytes())

    idle = extract("breathing", "idle")
    run = extract("run", "run")
    attack = extract("attack", "attack")
    print(f"TrinityWing -> {OUT}")
    print(f"  idle (breathing): {idle} frames, crop {CROP}")
    print(f"  run: {run} frames")
    print(f"  attack: {attack} frames")


if __name__ == "__main__":
    main()

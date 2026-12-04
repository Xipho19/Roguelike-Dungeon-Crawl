"""提取 sampler_free_sampler 第 3 层 Boss（f1_bromemk2）的 idle/run/attack/cast 帧。

源文件是 130×130 的水平动画条；所有动画统一裁到同一块内容区域。
攻击带很大的金色斩击特效，底边裁到脚底附近，贴地的少量金色像素被裁掉，
运行时配合 BottomCenter 轴心与 BossVisualDefinition 的 clamp 尺寸使用。
"""

from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
SRC = Path(r"D:/BaiduNetdiskDownload/sampler_free_sampler/sampler_free_sampler/units/f1_bromemk2")
OUT = ROOT / "Assets/Art/Bosses/BromeMk2"
SOURCE_COPY = ROOT / "Docs/BossArtSource/BromeMk2"
FRAME = 130

# 覆盖 breathing / run / attack / cast 的主体与金色斩击；
# 底边 118 保留脚底约 3px 余量，地面以下的少量特效被裁掉。
CROP = (0, 16, 130, 118)


def extract(name, prefix):
    sheet = Image.open(SRC / f"f1_bromemk2_{name}.png").convert("RGBA")
    count = sheet.width // FRAME
    for i in range(count):
        frame = sheet.crop((i * FRAME, 0, (i + 1) * FRAME, FRAME))
        frame.crop(CROP).save(OUT / f"{prefix}_{i:02d}.png", optimize=True)
    return count


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    SOURCE_COPY.mkdir(parents=True, exist_ok=True)

    for name in ("breathing", "run", "attack", "cast"):
        src = SRC / f"f1_bromemk2_{name}.png"
        target = SOURCE_COPY / src.name
        if not target.exists():
            target.write_bytes(src.read_bytes())

    idle = extract("breathing", "idle")
    run = extract("run", "run")
    attack = extract("attack", "attack")
    cast = extract("cast", "cast")
    print(f"BromeMk2 -> {OUT}")
    print(f"  idle (breathing): {idle} frames, crop {CROP}")
    print(f"  run: {run} frames")
    print(f"  attack: {attack} frames")
    print(f"  cast: {cast} frames")


if __name__ == "__main__":
    main()

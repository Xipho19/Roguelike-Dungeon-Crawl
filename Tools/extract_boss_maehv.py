"""提取 sampler_free_sampler 第 1 层 Boss（f4_maehvmk2）的 idle/run/attack/cast 帧。

源文件是 130×130 的水平动画条；所有动画统一裁到同一块内容区域，
运行时配合 BottomCenter 轴心，保证待机、移动、攻击、施法切换不跳脚。
"""

from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
SRC = Path(r"D:/BaiduNetdiskDownload/sampler_free_sampler/sampler_free_sampler/units/f4_maehvmk2")
OUT = ROOT / "Assets/Art/Bosses/MaehvMk2"
SOURCE_COPY = ROOT / "Docs/BossArtSource/MaehvMk2"
FRAME = 130

# 覆盖全部动画（含 attack 的火环与 cast 的火焰）的并集；
# 底边 120 保留脚底约 6px 余量，避免运动帧的火焰被硬切。
CROP = (3, 22, 130, 120)


def extract(name, prefix):
    sheet = Image.open(SRC / f"f4_maehvmk2_{name}.png").convert("RGBA")
    count = sheet.width // FRAME
    for i in range(count):
        frame = sheet.crop((i * FRAME, 0, (i + 1) * FRAME, FRAME))
        frame.crop(CROP).save(OUT / f"{prefix}_{i:02d}.png", optimize=True)
    return count


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    SOURCE_COPY.mkdir(parents=True, exist_ok=True)

    for name in ("breathing", "run", "attack", "cast"):
        src = SRC / f"f4_maehvmk2_{name}.png"
        target = SOURCE_COPY / src.name
        if not target.exists():
            target.write_bytes(src.read_bytes())

    idle = extract("breathing", "idle")
    run = extract("run", "run")
    attack = extract("attack", "attack")
    cast = extract("cast", "cast")
    print(f"MaehvMk2 -> {OUT}")
    print(f"  idle (breathing): {idle} frames, crop {CROP}")
    print(f"  run: {run} frames")
    print(f"  attack: {attack} frames")
    print(f"  cast: {cast} frames")


if __name__ == "__main__":
    main()

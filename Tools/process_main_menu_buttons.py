"""从项目方 UI kit 中裁出第 2 行三个按钮，清理背景与残留线条。

- 按钮外框用圆角矩形蒙版保留完整石框与内部石板；
- 主操作按钮额外保留上下中央的金色菱形与柔光（软 alpha）；
- 其余背景全部透明。
"""
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parent.parent
SRC = ROOT / "Docs" / "MainMenu_Source" / "ui_kit_source.png"
OUT = ROOT / "Assets" / "Resources" / "UI" / "MainMenu"
DOCS = ROOT / "Docs"

CROPS = {
    "menu_button_normal.png": (125, 1130, 622, 1345),
    "menu_button_primary.png": (745, 1110, 1268, 1360),
    "menu_button_danger.png": (1400, 1130, 1918, 1345),
}


def first_dark(seq, start, step, threshold=32):
    i = start
    while 0 <= i < len(seq) and seq[i] >= threshold:
        i += step
    return i


sheet = Image.open(SRC).convert("RGBA")
for name, box in CROPS.items():
    im = sheet.crop(box)
    rgb = np.asarray(im.convert("RGB")).astype(np.float32)
    border = np.concatenate([
        rgb[0:24].reshape(-1, 3), rgb[-24:].reshape(-1, 3),
        rgb[:, 0:24].reshape(-1, 3), rgb[:, -24:].reshape(-1, 3),
    ])
    bg = np.median(border, axis=0)
    dist = np.sqrt(((rgb - bg) ** 2).sum(axis=2))

    gray = rgb.mean(axis=2)
    h, w = gray.shape
    y0 = min(first_dark(gray[:, int(w * 0.2)], 0, 1),
             first_dark(gray[:, int(w * 0.8)], 0, 1))
    y1 = max(first_dark(gray[:, int(w * 0.2)], h - 1, -1),
             first_dark(gray[:, int(w * 0.8)], h - 1, -1))
    x0 = first_dark(gray[int(h * 0.5), :], 0, 1)
    x1 = first_dark(gray[int(h * 0.5), :], w - 1, -1)

    # 只保留石框本体（含四角金饰），裁掉柔光与凸出菱形，
    # 让 9-slice 从框边缘切片，避免金饰被拉成横线。
    frame = Image.new("L", im.size, 0)
    ImageDraw.Draw(frame).rounded_rectangle((x0, y0, x1, y1), radius=14, fill=255)
    alpha = np.asarray(frame).astype(np.float32) / 255

    out = im.copy()
    out.putalpha(Image.fromarray((np.clip(alpha, 0, 1) * 255).astype(np.uint8)))
    out = out.crop((x0 - 1, y0 - 1, x1 + 2, y1 + 2))

    pad = 2
    canvas = Image.new("RGBA", (out.width + pad * 2, out.height + pad * 2), (0, 0, 0, 0))
    canvas.paste(out, (pad, pad))
    canvas.save(OUT / name)

    preview = Image.new("RGBA", canvas.size, (22, 22, 28, 255))
    preview.alpha_composite(canvas)
    preview.save(DOCS / ("clean_" + name))
    print(name, canvas.size)

"""处理地图面板与房间图标组：抠白底、切图标、测量内开口。"""
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage

ROOT = Path(__file__).resolve().parent.parent
SRC = ROOT / "Docs" / "MapUI_Source"
OUT_UI = ROOT / "Assets" / "Resources" / "UI" / "Map"
OUT_ICONS = OUT_UI / "icons"
OUT_UI.mkdir(parents=True, exist_ok=True)
OUT_ICONS.mkdir(parents=True, exist_ok=True)


def key_white(im: Image.Image) -> Image.Image:
    """去掉与边缘连通的亮中性色背景，保留内部白色细节。"""
    rgb = np.asarray(im.convert("RGB")).astype(np.int16)
    arr = np.asarray(im.convert("RGBA")).copy()

    mx = rgb.max(axis=2)
    mn = rgb.min(axis=2)
    candidate = (mn >= 205) & ((mx - mn) <= 26)

    labels, _ = ndimage.label(candidate)
    border_labels = set(labels[0, :]) | set(labels[-1, :]) | set(labels[:, 0]) | set(labels[:, -1])
    border_labels.discard(0)
    bg = np.isin(labels, list(border_labels))

    # 与背景相邻的浅色像素按亮度羽化，消除白边
    grown = ndimage.binary_dilation(bg, iterations=2) & ~bg
    soft = grown & (mn >= 185) & ((mx - mn) <= 40)
    feather = np.clip((245 - mn[soft]) / 60.0, 0.0, 1.0)

    arr[bg, 3] = 0
    arr[soft, 3] = (feather * 255).astype(np.uint8)
    return Image.fromarray(arr, "RGBA")


def trim(im: Image.Image, pad_ratio: float = 0.03) -> Image.Image:
    bbox = im.getchannel("A").getbbox()
    if bbox is None:
        return im
    im = im.crop(bbox)
    pad = int(max(im.size) * pad_ratio)
    canvas = Image.new("RGBA", (im.width + pad * 2, im.height + pad * 2), (0, 0, 0, 0))
    canvas.paste(im, (pad, pad))
    return canvas


def fit_square(im: Image.Image, size: int) -> Image.Image:
    im = trim(im, 0.04)
    side = max(im.size)
    canvas = Image.new("RGBA", (side, side), (0, 0, 0, 0))
    canvas.paste(im, ((side - im.width) // 2, (side - im.height) // 2), im)
    return canvas.resize((size, size), Image.LANCZOS)


# ---------- 面板 ----------
panel = Image.open(SRC / "map_panel_source.png").convert("RGBA")
panel = key_white(panel)
panel = trim(panel, 0.0)
panel.save(OUT_UI / "map_panel.png")
print("panel:", panel.size)

# 测内开口：从几何中心沿横/纵扫描深蓝区域
rgb = np.asarray(panel.convert("RGB")).astype(np.int16)
brightness = rgb.mean(axis=2)
cx, cy = panel.width // 2, panel.height // 2
threshold = 105

x0 = cx
while x0 > 0 and brightness[cy, x0 - 1] < threshold:
    x0 -= 1
x1 = cx
while x1 < panel.width - 1 and brightness[cy, x1 + 1] < threshold:
    x1 += 1
y0 = cy
while y0 > 0 and brightness[y0 - 1, cx] < threshold:
    y0 -= 1
y1 = cy
while y1 < panel.height - 1 and brightness[y1 + 1, cx] < threshold:
    y1 += 1

print(
    "inner normalized: left=%.4f right=%.4f top=%.4f bottom=%.4f"
    % (x0 / panel.width, (x1 + 1) / panel.width, y0 / panel.height, (y1 + 1) / panel.height)
)

# ---------- 图标 ----------
sheet = Image.open(SRC / "map_icons_source.png").convert("RGBA")
cell_w = sheet.width // 6
names = ["icon_shop", "icon_treasure", "icon_boss", "icon_start", "icon_unknown", "icon_current"]
for i, name in enumerate(names):
    cell = sheet.crop((i * cell_w, 0, (i + 1) * cell_w, sheet.height))
    cell = key_white(cell)
    icon = fit_square(cell, 128)
    icon.save(OUT_ICONS / (name + ".png"))
    print(name, icon.size)

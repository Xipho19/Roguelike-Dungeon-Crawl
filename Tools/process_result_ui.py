"""处理结算界面素材：抠白底、紧裁、测量内开口。"""
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

ROOT = Path(__file__).resolve().parent.parent
SRC = ROOT / "Docs" / "ResultUI_Source"
OUT = ROOT / "Assets" / "Resources" / "UI" / "Result"
DOCS = ROOT / "Docs"
OUT.mkdir(parents=True, exist_ok=True)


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

    grown = ndimage.binary_dilation(bg, iterations=2) & ~bg
    soft = grown & (mn >= 185) & ((mx - mn) <= 40)
    feather = np.clip((245 - mn[soft]) / 60.0, 0.0, 1.0)

    arr[bg, 3] = 0
    arr[soft, 3] = (feather * 255).astype(np.uint8)
    return Image.fromarray(arr, "RGBA")


def trim(im: Image.Image, pad: int = 0) -> Image.Image:
    bbox = im.getchannel("A").getbbox()
    if bbox is None:
        return im
    im = im.crop(bbox)
    if pad <= 0:
        return im
    canvas = Image.new("RGBA", (im.width + pad * 2, im.height + pad * 2), (0, 0, 0, 0))
    canvas.paste(im, (pad, pad))
    return canvas


def grid_preview(path: Path, out: Path, label: str):
    im = Image.open(path).convert("RGBA")
    w, h = im.size
    bg = Image.new("RGBA", (w, h), (18, 18, 24, 255))
    bg.alpha_composite(im)
    d = ImageDraw.Draw(bg)
    for i in range(1, 10):
        x, y = int(w * i / 10), int(h * i / 10)
        d.line([(x, 0), (x, h)], fill=(255, 0, 0, 150), width=2)
        d.line([(0, y), (w, y)], fill=(0, 255, 0, 150), width=2)
        d.text((x + 4, 4), f"{i * 10}%", fill=(255, 255, 0, 255))
        d.text((4, y + 2), f"{i * 10}%", fill=(255, 255, 0, 255))
    scale = 900 / max(w, h)
    bg.resize((int(w * scale), int(h * scale))).save(out)
    print(label, im.size, "->", out.name)


for src_name, out_name in [
    ("victory_panel_source.png", "victory_panel.png"),
    ("defeat_panel_source.png", "defeat_panel.png"),
    ("result_button_source.png", "result_button.png"),
]:
    im = Image.open(SRC / src_name).convert("RGBA")
    im = key_white(im)
    im = trim(im, 2)
    if out_name == "result_button.png":
        im = im.resize((512, 192), Image.LANCZOS)
    im.save(OUT / out_name)
    print(out_name, im.size)

grid_preview(OUT / "victory_panel.png", DOCS / "result_victory_grid.png", "victory")
grid_preview(OUT / "defeat_panel.png", DOCS / "result_defeat_grid.png", "defeat")

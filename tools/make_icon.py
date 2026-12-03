"""Builds the CuteTail icon (app.png + multi-size app.ico) into src/CuteTail/Assets.

The source is tools/icon-source/icon.png: the cat on a transparent background, with a wide empty margin.
It is cropped to a square around the cat, so the cat fills the icon; small sizes get a little sharpening
so ears and tail stay readable.

Run: python tools/make_icon.py
"""
import os

from PIL import Image, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
SOURCE = os.path.join(HERE, "icon-source", "icon.png")
OUT = os.path.join(HERE, "..", "src", "CuteTail", "Assets")
SIZES = [16, 20, 24, 32, 40, 48, 64, 128, 256]


def square_around_content(image, margin):
    """The smallest square holding every visible pixel, plus `margin` (a fraction of its side)."""
    alpha = image.getchannel("A").point(lambda v: 255 if v > 24 else 0)
    x0, y0, x1, y1 = alpha.getbbox()
    side = max(x1 - x0, y1 - y0) * (1 + 2 * margin)
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    # crop() fills whatever lies outside the image with transparent pixels.
    return image.crop((round(cx - side / 2), round(cy - side / 2), round(cx + side / 2), round(cy + side / 2)))


def main():
    src = Image.open(SOURCE).convert("RGBA")
    large = square_around_content(src, margin=0.03)
    small = square_around_content(src, margin=0.0)
    icons = {}
    for s in SIZES:
        icon = (small if s <= 32 else large).resize((s, s), Image.LANCZOS)
        if s <= 32:
            icon = icon.filter(ImageFilter.UnsharpMask(radius=0.6, percent=60, threshold=2))
        icons[s] = icon
    os.makedirs(OUT, exist_ok=True)
    icons[256].save(os.path.join(OUT, "app.png"))
    icons[256].save(os.path.join(OUT, "app.ico"), sizes=[(s, s) for s in SIZES[::-1]],
                    append_images=[icons[s] for s in SIZES if s != 256])
    print("icon written to", os.path.normpath(OUT))


if __name__ == "__main__":
    main()

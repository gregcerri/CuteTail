"""Builds the LogFlow Studio icon (app.png + multi-size app.ico) into src/LogFlowStudio/Assets.

The source is tools/icon-source/icon.png: a rounded square with a neon border and three waves,
on a transparent background with a dark halo around the border. The halo would show as a dark,
ragged blob on light backgrounds, so it is cut away along a smooth rounded outline just outside
the border and replaced by a soft teal glow. Small sizes get no glow and almost no margin, so the
square fills them.

Run: python tools/make_icon.py
"""
import os

from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
SOURCE = os.path.join(HERE, "icon-source", "icon.png")
OUT = os.path.join(HERE, "..", "src", "LogFlowStudio", "Assets")
SIZES = [16, 20, 24, 32, 40, 48, 64, 128, 256]

# Centre line of the neon border in the source image (1254 x 1254), and its corner radius.
LEFT, TOP, RIGHT, BOTTOM, RADIUS = 115, 119, 1130, 1124, 265
OUTSIDE = 12          # keep this much beyond the border's centre line (the line and its inner glow)
GLOW_RGB = (29, 249, 232)
SUPER = 4             # supersampling for a smooth outline


def outline_mask(size, box, radius):
    """An antialiased rounded-rectangle mask."""
    big = Image.new("L", (size[0] * SUPER, size[1] * SUPER), 0)
    x0, y0, x1, y1 = (v * SUPER for v in box)
    ImageDraw.Draw(big).rounded_rectangle((x0, y0, x1, y1), radius=radius * SUPER, fill=255)
    return big.resize(size, Image.LANCZOS)


def master(src, margin, glow):
    """The cleaned icon, cropped to a square around the border with `margin` pixels to spare."""
    box = (LEFT - OUTSIDE, TOP - OUTSIDE, RIGHT + OUTSIDE, BOTTOM + OUTSIDE)
    mask = outline_mask(src.size, box, RADIUS + OUTSIDE)
    body = src.copy()
    body.putalpha(Image.composite(src.getchannel("A"), Image.new("L", src.size, 0), mask))

    canvas = Image.new("RGBA", src.size, (0, 0, 0, 0))
    if glow:
        halo = mask.filter(ImageFilter.GaussianBlur(glow)).point(lambda v: int(v * 0.55))
        canvas.paste(Image.new("RGBA", src.size, GLOW_RGB + (255,)), (0, 0), halo)
    canvas.alpha_composite(body)

    cx, cy = (LEFT + RIGHT) / 2, (TOP + BOTTOM) / 2
    half = max(RIGHT - LEFT, BOTTOM - TOP) / 2 + OUTSIDE + margin
    return canvas.crop((round(cx - half), round(cy - half), round(cx + half), round(cy + half)))


def main():
    src = Image.open(SOURCE).convert("RGBA")
    large = master(src, margin=70, glow=28)
    small = master(src, margin=14, glow=0)
    icons = {s: (small if s <= 32 else large).resize((s, s), Image.LANCZOS) for s in SIZES}
    os.makedirs(OUT, exist_ok=True)
    icons[256].save(os.path.join(OUT, "app.png"))
    icons[256].save(os.path.join(OUT, "app.ico"), sizes=[(s, s) for s in SIZES[::-1]],
                    append_images=[icons[s] for s in SIZES if s != 256])
    print("icon written to", os.path.normpath(OUT))


if __name__ == "__main__":
    main()

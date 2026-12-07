"""Draws package/thunderstore/icon.png (256x256, the size Thunderstore asks for)."""
from pathlib import Path

from PIL import Image, ImageDraw

S, K = 256, 4  # drawn at 4x and scaled down, for smooth edges
INK = (10, 12, 16, 255)
img = Image.new("RGBA", (S * K, S * K), (38, 44, 52, 255))
d = ImageDraw.Draw(img)


def xy(pts):
    return [(x * K, y * K) for x, y in pts]


def shape(pts, color):
    d.polygon(xy(pts), fill=color, outline=INK, width=5 * K)


def disc(cx, cy, rx, color, ry=None):
    ry = rx if ry is None else ry
    d.ellipse(xy([(cx - rx, cy - ry), (cx + rx, cy + ry)]), fill=color, outline=INK, width=5 * K)


def ring(cx, cy, rx, color, w, ry=None, start=0, end=360):
    """Ring of width w centred on the radius, over a dark border."""
    ry = rx if ry is None else ry
    for c, width in ((INK, w + 10), (color, w)):
        ax, ay = rx + width / 2, ry + width / 2
        d.arc(xy([(cx - ax, cy - ay), (cx + ax, cy + ay)]), start, end, fill=c, width=round(width * K))


# map grid
for i in range(0, S, 32):
    d.line(xy([(i, 0), (i, S)]), fill=(52, 60, 70, 255), width=2 * K)
    d.line(xy([(0, i), (S, i)]), fill=(52, 60, 70, 255), width=2 * K)

YELLOW = (255, 209, 64, 255)
WHITE = (236, 239, 244, 255)
FAINT = (70, 84, 100, 255)
cx, cy, R = 128, 128, 104

# minimap disc with range rings and a sweep
disc(cx, cy, R, (28, 33, 41, 255))
d.pieslice(xy([(cx - R + 6, cy - R + 6), (cx + R - 6, cy + R - 6)]), -95, -30, fill=(112, 102, 56, 255))
d.ellipse(xy([(cx - 62, cy - 62), (cx + 62, cy + 62)]), outline=FAINT, width=3 * K)
d.line(xy([(cx - R + 8, cy), (cx + R - 8, cy)]), fill=FAINT, width=3 * K)
d.line(xy([(cx, cy - R + 8), (cx, cy + R - 8)]), fill=FAINT, width=3 * K)
ring(cx, cy, R, (128, 146, 166, 255), 8)

# you, and the creatures around you
shape([(cx, cy - 20), (cx + 15, cy + 15), (cx, cy + 7), (cx - 15, cy + 15)], WHITE)
for x, y in ((162, 72), (72, 100), (160, 176), (94, 184)):
    disc(x, y, 18, YELLOW)

out = Path(__file__).resolve().parent.parent / "package" / "thunderstore" / "icon.png"
out.parent.mkdir(parents=True, exist_ok=True)
img.resize((S, S), Image.LANCZOS).save(out)
print(out)

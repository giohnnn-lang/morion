"""Original, procedurally painted tileable ground textures (grass, dirt). Seeded, so output is reproducible.
usage: python make_ground.py <out_dir>"""
import math
import os
import random
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

SIZE = 1024
SS = 2  # supersample for smooth strokes
BIG = SIZE * SS


def periodic_noise(cells, seed):
    """Smooth value noise that wraps at the texture edge."""
    rng = np.random.default_rng(seed)
    grid = rng.random((cells, cells))
    t = np.arange(SIZE) * cells / SIZE
    i = t.astype(int)
    f = t - i
    f = f * f * (3 - 2 * f)
    a = grid[np.ix_(i % cells, i % cells)]
    b = grid[np.ix_(i % cells, (i + 1) % cells)]
    c = grid[np.ix_((i + 1) % cells, i % cells)]
    d = grid[np.ix_((i + 1) % cells, (i + 1) % cells)]
    fx, fy = f[None, :], f[:, None]
    return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy


def blend(base, color, mask):
    return base + (np.array(color, float) - base) * mask[..., None]


def wrapped(draw_fn, x, y, margin):
    xs = [x] + ([x + BIG] if x < margin else []) + ([x - BIG] if x > BIG - margin else [])
    ys = [y] + ([y + BIG] if y < margin else []) + ([y - BIG] if y > BIG - margin else [])
    for px in xs:
        for py in ys:
            draw_fn(px, py)


def to_big(arr):
    img = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGB")
    return img.resize((BIG, BIG), Image.BICUBIC)


def grass():
    rnd = random.Random(7)
    base = np.zeros((SIZE, SIZE, 3)) + (96, 158, 62)
    base = blend(base, (126, 182, 68), np.clip((periodic_noise(5, 1) - 0.45) * 2.2, 0, 1))
    base = blend(base, (72, 134, 60), np.clip((periodic_noise(7, 2) - 0.5) * 2.0, 0, 1))
    base = blend(base, (150, 190, 76), np.clip((periodic_noise(14, 3) - 0.62) * 1.8, 0, 1) * 0.7)
    img = to_big(base)
    d = ImageDraw.Draw(img)
    tones = [(82, 146, 54), (112, 174, 64), (134, 190, 70), (158, 202, 82), (70, 128, 52)]
    # blade tufts: short tapered strokes fanning upward
    for _ in range(2600):
        x, y = rnd.uniform(0, BIG), rnd.uniform(0, BIG)
        tone = rnd.choice(tones)
        blades = [(rnd.uniform(-0.75, 0.75), rnd.uniform(14, 34), rnd.uniform(3, 6)) for _ in range(rnd.randint(3, 5))]

        def tuft(px, py, tone=tone, blades=blades):
            for lean, length, width in blades:
                tip = (px + math.sin(lean) * length, py - math.cos(lean) * length)
                d.polygon([(px - width, py), tip, (px + width, py)], fill=tone)

        wrapped(tuft, x, y, 48)
    # a few tiny flowers for the storybook look
    for _ in range(46):
        x, y = rnd.uniform(0, BIG), rnd.uniform(0, BIG)
        petal = rnd.choice([(255, 250, 232), (255, 226, 112), (255, 184, 200)])
        for _ in range(rnd.randint(1, 3)):
            ox, oy, r = rnd.uniform(-26, 26), rnd.uniform(-26, 26), rnd.uniform(4.0, 5.6)

            def flower(px, py, ox=ox, oy=oy, r=r, petal=petal):
                cx, cy = px + ox, py + oy
                for k in range(5):
                    a = k * math.tau / 5
                    fx, fy = cx + math.cos(a) * r, cy + math.sin(a) * r
                    d.ellipse([fx - r * 0.75, fy - r * 0.75, fx + r * 0.75, fy + r * 0.75], fill=petal)
                d.ellipse([cx - r * 0.55, cy - r * 0.55, cx + r * 0.55, cy + r * 0.55], fill=(246, 178, 52))

            wrapped(flower, x, y, 48)
    return img.resize((SIZE, SIZE), Image.LANCZOS)


def dirt():
    rnd = random.Random(11)
    base = np.zeros((SIZE, SIZE, 3)) + (196, 154, 102)
    base = blend(base, (216, 178, 124), np.clip((periodic_noise(6, 21) - 0.42) * 2.0, 0, 1))
    base = blend(base, (170, 128, 84), np.clip((periodic_noise(9, 22) - 0.52) * 2.0, 0, 1))
    base += ((periodic_noise(180, 23) - 0.5) * 20)[..., None]
    img = to_big(base)
    d = ImageDraw.Draw(img)
    # rounded pebbles with a shadow underneath and a highlight on top
    for _ in range(230):
        x, y = rnd.uniform(0, BIG), rnd.uniform(0, BIG)
        rx = rnd.choice([rnd.uniform(5, 11)] * 5 + [rnd.uniform(18, 30)])
        ry = rx * rnd.uniform(0.6, 0.85)
        stone = rnd.choice([(214, 188, 150), (186, 160, 132), (230, 205, 164), (166, 138, 112)])

        def pebble(px, py, rx=rx, ry=ry, stone=stone):
            d.ellipse([px - rx, py - ry + ry * 0.45, px + rx, py + ry + ry * 0.45], fill=(146, 108, 72))
            d.ellipse([px - rx, py - ry, px + rx, py + ry], fill=stone)
            hl = tuple(min(255, c + 24) for c in stone)
            d.ellipse([px - rx * 0.6, py - ry * 0.7, px + rx * 0.25, py - ry * 0.05], fill=hl)

        wrapped(pebble, x, y, 48)
    return img.resize((SIZE, SIZE), Image.LANCZOS)


def flagstone():
    """Irregular stone slabs (wrapping Voronoi cells) for the dungeon floor."""
    rng = np.random.default_rng(41)
    n = 7
    pts = np.array([((i + rng.uniform(0.15, 0.85)) / n, (j + rng.uniform(0.15, 0.85)) / n) for i in range(n) for j in range(n)]) * SIZE
    yy, xx = np.mgrid[0:SIZE, 0:SIZE].astype(float)
    wob = (periodic_noise(22, 42) - 0.5) * 22
    xx, yy = xx + wob, yy + (periodic_noise(22, 43) - 0.5) * 22
    d1 = np.full((SIZE, SIZE), 1e9)
    d2 = np.full((SIZE, SIZE), 1e9)
    cell = np.zeros((SIZE, SIZE), int)
    for k, (px, py) in enumerate(pts):
        dx = np.abs(xx - px) % SIZE
        dy = np.abs(yy - py) % SIZE
        d = np.hypot(np.minimum(dx, SIZE - dx), np.minimum(dy, SIZE - dy))
        closer = d < d1
        d2 = np.where(closer, d1, np.minimum(d2, d))
        cell = np.where(closer, k, cell)
        d1 = np.where(closer, d, d1)
    shades = np.array([(128, 124, 132), (142, 136, 138), (116, 114, 126), (150, 142, 136)], float)
    base = shades[rng.integers(0, len(shades), len(pts))][cell]
    base += ((periodic_noise(30, 44) - 0.5) * 26 + (periodic_noise(140, 45) - 0.5) * 14)[..., None]
    edge = d2 - d1
    base += (np.clip(1 - np.abs(edge - 20) / 9, 0, 1) * 16)[..., None]
    base = blend(base, (66, 62, 70), np.clip((13 - edge) / 5, 0, 1))
    return Image.fromarray(np.clip(base, 0, 255).astype(np.uint8), "RGB")


def leaves():
    """Overlapping rounded leaves, darker underneath, for bush clumps."""
    rnd = random.Random(53)
    img = to_big(np.zeros((SIZE, SIZE, 3)) + (58, 112, 50))
    d = ImageDraw.Draw(img)
    layers = [((70, 130, 52), 420), ((94, 154, 58), 380), ((122, 178, 66), 300), ((158, 200, 80), 150)]
    for tone, count in layers:
        for _ in range(count):
            x, y = rnd.uniform(0, BIG), rnd.uniform(0, BIG)
            a, length = rnd.uniform(0, math.tau), rnd.uniform(60, 100)
            wide = length * rnd.uniform(0.36, 0.5)

            def leaf(px, py, a=a, length=length, wide=wide, tone=tone):
                ca, sa = math.cos(a), math.sin(a)
                outline = []
                for k in range(24):
                    t = k / 24 * math.tau
                    u, v = math.cos(t) * length * 0.5, math.sin(t) * wide * 0.5 * (1 - 0.35 * max(0, math.cos(t)) ** 3)
                    outline.append((px + u * ca - v * sa, py + u * sa + v * ca))
                d.polygon([(ox + 6, oy + 9) for ox, oy in outline], fill=(48, 96, 44))
                d.polygon(outline, fill=tone)
                vein = tuple(min(255, c + 22) for c in tone)
                d.line([(px - ca * length * 0.36, py - sa * length * 0.36), (px + ca * length * 0.36, py + sa * length * 0.36)], fill=vein, width=5)

            wrapped(leaf, x, y, 120)
    return img.resize((SIZE, SIZE), Image.LANCZOS)


if __name__ == "__main__":
    out = sys.argv[1]
    os.makedirs(out, exist_ok=True)
    grass().save(os.path.join(out, "MorionGround_grass.png"))
    dirt().filter(ImageFilter.SMOOTH).save(os.path.join(out, "MorionGround_dirt.png"))
    # grayscale wrap noise: large-scale tint variation and ragged path edges
    n = periodic_noise(8, 31) * 0.6 + periodic_noise(24, 32) * 0.3 + periodic_noise(64, 33) * 0.1
    Image.fromarray((n * 255).astype(np.uint8), "L").save(os.path.join(out, "MorionGround_noise.png"))
    flagstone().save(os.path.join(out, "MorionGround_flagstone.png"))
    leaves().save(os.path.join(out, "MorionBush_leaves.png"))
    print("ok")

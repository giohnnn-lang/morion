"""Recolour the dull beige/olive areas of the baked slime texture to its mint body colour.
Saturated parts (sprout), cheeks, eyes and mouth are left alone. usage: python tint_slime.py <texture.jpg>"""
import sys

import numpy as np
from PIL import Image, ImageFilter

path = sys.argv[1]
img = Image.open(path).convert("RGB")
hsv = np.array(img.convert("HSV"), float)
h, s, v = hsv[..., 0] * 360 / 255, hsv[..., 1] / 255, hsv[..., 2] / 255


def ramp(x, lo, hi):
    return np.clip((x - lo) / (hi - lo), 0, 1)


dull = ramp(h, 32, 42) * (1 - ramp(h, 100, 140)) * (1 - ramp(s, 0.62, 0.75)) * ramp(v, 0.25, 0.4)
mask = Image.fromarray((dull * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(3))
mask = np.array(mask, float)[..., None] / 255
rgb = np.array(img, float)
lum = rgb @ np.array([0.299, 0.587, 0.114])
mint = np.array([112, 205, 160], float)
mint_lum = mint @ np.array([0.299, 0.587, 0.114])
shade = np.clip(0.55 + 0.45 * lum / mint_lum, 0.6, 1.2)[..., None]
out = rgb * (1 - mask) + np.clip(mint * shade, 0, 255) * mask
Image.fromarray(out.astype(np.uint8)).save(path, quality=95)
print("tinted", round(float(mask.mean()), 3))

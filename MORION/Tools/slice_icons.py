"""Slice a Gemini icon sheet (dark cells separated by light gaps) into square 256px icons.
Usage: python slice_icons.py <sheet.png> <out_dir> <cols> <rows> id1 id2 ...
The Gemini sparkle watermark (bottom-right corner of the sheet) is painted over with the cell background."""
import sys, os
import numpy as np
from PIL import Image

sheet, out_dir, cols, rows = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
ids = sys.argv[5:]
assert len(ids) == cols * rows, f"{len(ids)} ids for {cols}x{rows}"
im = Image.open(sheet).convert("RGB")
a = np.asarray(im).astype(np.float32)
H, W, _ = a.shape

# Watermark: sparkle sits in the bottom-right ~5% of the sheet; replace with median of the surrounding dark bg.
wm = int(min(H, W) * 0.065)
patch = a[H - wm * 2:H - wm, W - wm * 2:W - wm].reshape(-1, 3)
a[H - wm:H, W - wm:W] = np.median(patch, axis=0)

# Content mask: pixels that differ from the sheet background (sampled at the top-left corner).
bg = np.median(a[:max(4, H // 100), :max(4, W // 100)].reshape(-1, 3), axis=0)
content = (np.abs(a - bg).sum(axis=2) > 60).astype(np.float32)
def spans(profile, n):
    on = profile > 0.15
    runs, start = [], None
    for i, d in enumerate(on):
        if d and start is None: start = i
        if not d and start is not None: runs.append((start, i)); start = None
    if start is not None: runs.append((start, len(on)))
    runs = [r for r in runs if r[1] - r[0] > len(profile) / (n * 3)]
    if len(runs) != n:  # fall back to an even grid
        step = len(profile) / n
        runs = [(int(i * step), int((i + 1) * step)) for i in range(n)]
    return runs

xs = spans(content.mean(axis=0), cols)
ys = spans(content.mean(axis=1), rows)
os.makedirs(out_dir, exist_ok=True)
img = Image.fromarray(a.clip(0, 255).astype(np.uint8))
k = 0
for (y0, y1) in ys:
    for (x0, x1) in xs:
        inset = 0
        x0i, x1i, y0i, y1i = x0 + inset, x1 - inset, y0 + inset, y1 - inset
        cell = img.crop((x0i, y0i, x1i, y1i))
        side = max(cell.size)
        sq = Image.new("RGBA", (side, side), (0, 0, 0, 0))
        sq.paste(cell, ((side - cell.width) // 2, (side - cell.height) // 2))
        sq.resize((256, 256), Image.LANCZOS).save(os.path.join(out_dir, ids[k] + ".png"))
        k += 1
print(f"sliced {k} icons cols={xs} rows={ys}")

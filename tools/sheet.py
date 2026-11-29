#!/usr/bin/env python3
# Usage: sheet.py out.jpg cols width img1 img2 ... ; makes a labelled contact sheet.
import sys
from PIL import Image, ImageDraw
out, cols, w = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
ims = [Image.open(p).convert("RGB") for p in sys.argv[4:]]
h = int(w * ims[0].height / ims[0].width)
rows = (len(ims) + cols - 1) // cols
S = Image.new("RGB", (cols * w, rows * h), (0, 0, 0))
d = ImageDraw.Draw(S)
for i, (im, p) in enumerate(zip(ims, sys.argv[4:])):
    x, y = (i % cols) * w, (i // cols) * h
    S.paste(im.resize((w, h)), (x, y))
    d.text((x + 6, y + 6), p.split("/")[-1], fill=(255, 255, 0))
S.save(out, quality=88)

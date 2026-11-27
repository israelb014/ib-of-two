# Converts Poly Haven model PNG maps (except alpha/opacity) to JPG to keep the repository small.
import sys, os
from PIL import Image
for root, _, files in os.walk(sys.argv[1]):
    for f in files:
        if not f.endswith('.png') or 'alpha' in f or 'opacity' in f: continue
        p = os.path.join(root, f)
        im = Image.open(p)
        if im.mode in ('RGBA', 'LA'):
            if im.getextrema()[-1][0] < 250: continue  # real alpha, keep PNG
            im = im.convert('RGB')
        elif im.mode not in ('RGB', 'L'): im = im.convert('RGB')
        im.save(p[:-4] + '.jpg', quality=92); os.remove(p)

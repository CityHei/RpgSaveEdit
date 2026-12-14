import os
from collections import deque

import numpy as np
from PIL import Image

SRC = r'E:\VibeCoding\rpgse\orig\icon-src.png'
OUT_DIR = r'E:\VibeCoding\rpgse\src\RpgMakerSaveEdit\Assets'
os.makedirs(OUT_DIR, exist_ok=True)

im = Image.open(SRC).convert('RGBA')
a = np.array(im)
h, w = a.shape[:2]

# flood fill near-white background from the border
white = (a[:, :, 0] >= 236) & (a[:, :, 1] >= 236) & (a[:, :, 2] >= 236)
bg = np.zeros((h, w), dtype=bool)
q = deque()
for x in range(w):
    for y in (0, h - 1):
        if white[y, x] and not bg[y, x]:
            bg[y, x] = True
            q.append((y, x))
for y in range(h):
    for x in (0, w - 1):
        if white[y, x] and not bg[y, x]:
            bg[y, x] = True
            q.append((y, x))
while q:
    y, x = q.popleft()
    for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        ny, nx = y + dy, x + dx
        if 0 <= ny < h and 0 <= nx < w and white[ny, nx] and not bg[ny, nx]:
            bg[ny, nx] = True
            q.append((ny, nx))

alpha = a[:, :, 3].copy()
alpha[bg] = 0
a[:, :, 3] = alpha
im = Image.fromarray(a, 'RGBA')

# square crop centred on the face
side = 780
cx, cy = 735, 460
x0 = max(0, min(w - side, cx - side // 2))
y0 = max(0, min(h - side, cy - side // 2))
face = im.crop((x0, y0, x0 + side, y0 + side))

# tiny padding
pad = int(side * 0.03)
canvas = Image.new('RGBA', (side + 2 * pad, side + 2 * pad), (0, 0, 0, 0))
canvas.paste(face, (pad, pad))

canvas.resize((256, 256), Image.LANCZOS).save(os.path.join(OUT_DIR, 'app-256.png'))
canvas.save(os.path.join(OUT_DIR, 'app.ico'),
            sizes=[(256, 256), (128, 128), (64, 64), (48, 48), (32, 32), (24, 24), (16, 16)])

# also keep a 512 preview for docs
canvas.resize((512, 512), Image.LANCZOS).save(os.path.join(OUT_DIR, 'app-512.png'))
print('icon written', os.path.getsize(os.path.join(OUT_DIR, 'app.ico')), 'bytes')



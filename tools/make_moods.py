import os
import shutil
from collections import deque

import numpy as np
from PIL import Image

SRC = [
    ('greet', r'D:\DSH\attachments\v1\objects\65\65114666f430617c4193ab9c15fad42c1d35ecbf54fb3c8eb9a071df07d0ad80'),
    ('cheer', r'D:\DSH\attachments\v1\objects\28\2850fb0b6847e3daf83a55302058133bf66a0d30e3200a63fcab46f8abb23445'),
    ('oops', r'D:\DSH\attachments\v1\objects\a3\a37a3639cd9deee85e702ec886dff4387212366522ea41fde0e22d5191dfbf5a'),
    ('stretch', r'D:\DSH\attachments\v1\objects\30\307b5a6db76e457bfa9390740e38225305336f3927092b4bc0f850fde23c4b50'),
    ('tongue', r'D:\DSH\attachments\v1\objects\c1\c1cff602a948ad47d6237418938d8b043e0bd0b3ef9db9808c79c2d3444dfaa1'),
]

OUT = r'E:\VibeCoding\rpgse\src\app\Assets\moods'
os.makedirs(OUT, exist_ok=True)


def cut_background(im):
    a = np.array(im.convert('RGBA'))
    h, w = a.shape[:2]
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
    return Image.fromarray(a, 'RGBA')


for name, path in SRC:
    im = cut_background(Image.open(path))
    bbox = im.getbbox()
    if bbox:
        im = im.crop(bbox)
    side = max(im.width, im.height)
    pad = int(side * 0.06)
    canvas = Image.new('RGBA', (side + 2 * pad, side + 2 * pad), (0, 0, 0, 0))
    canvas.paste(im, ((canvas.width - im.width) // 2, (canvas.height - im.height) // 2))
    for size in (128, 96, 64):
        canvas.resize((size, size), Image.LANCZOS).save(os.path.join(OUT, f'{name}-{size}.png'), optimize=True)
    print(name, im.size, '->', canvas.size)

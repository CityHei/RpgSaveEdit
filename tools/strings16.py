import re, sys

b = open(r'E:\VibeCoding\rpgse\orig\RpgMakerSaveEdit.exe', 'rb').read()

# UTF-16LE runs
res = []
i = 0
n = len(b)
while i < n - 1:
    # try to start a run of printable utf16 chars
    start = i
    chars = []
    while i < n - 1:
        lo, hi = b[i], b[i+1]
        if hi == 0 and (0x20 <= lo <= 0x7e):
            chars.append(chr(lo)); i += 2
        elif hi in (0x4e, 0x5b, 0x8b, 0x9a, 0xff) or (0x30 <= hi <= 0x9f):
            cp = lo | (hi << 8)
            if 0x2000 <= cp <= 0xffff and cp not in (0xfffd,):
                try:
                    ch = bytes([lo, hi]).decode('utf-16le')
                    chars.append(ch); i += 2
                except Exception:
                    break
            else:
                break
        else:
            break
    if len(chars) >= 3:
        res.append(''.join(chars))
    else:
        i = start + 1

seen = set()
out = []
for t in res:
    if t in seen:
        continue
    seen.add(t)
    if re.search(u'[\u4e00-\u9fff]', t) or len(t) > 8:
        out.append(t)

print('\n'.join(repr(x) for x in out[:400]))

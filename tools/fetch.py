import json, os, sys, ssl, urllib.request, hashlib

CTX = ssl.create_default_context()
CTX.check_hostname = False
CTX.verify_mode = ssl.CERT_NONE

def get(url, timeout=120):
    req = urllib.request.Request(url, headers={'User-Agent': 'Mozilla/5.0'})
    return urllib.request.urlopen(req, timeout=timeout, context=CTX)

def download(url, dest):
    if os.path.exists(dest) and os.path.getsize(dest) > 0:
        print('skip', dest, os.path.getsize(dest)); return
    with get(url) as r, open(dest + '.part', 'wb') as f:
        total = r.length or 0
        done = 0
        while True:
            chunk = r.read(262144)
            if not chunk: break
            f.write(chunk); done += len(chunk)
            if total and done % (8*262144) < 262144:
                print('%s %d/%d' % (os.path.basename(dest), done, total), flush=True)
    os.replace(dest + '.part', dest)
    print('done', dest, os.path.getsize(dest), flush=True)

if __name__ == '__main__':
    mode = sys.argv[1]
    if mode == 'versions':
        with get('https://api.nuget.org/v3-flatcontainer/icsharpcode.decompiler/index.json') as r:
            print(r.read().decode())
    elif mode == 'dl':
        download(sys.argv[2], sys.argv[3])

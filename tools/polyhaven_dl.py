# Downloads selected Poly Haven assets (CC0) into Assets/ThirdParty/PolyHaven and records credits.
import json, os, sys, urllib.request
ROOT = os.path.expanduser('~/work/ib-of-two')
OUT = ROOT + '/Assets/ThirdParty/PolyHaven'
MAN = ROOT + '/_downloads/polyhaven_manifest.json'
UA = {'User-Agent': 'ib-of-two-asset-fetch'}
def get(url):
    return urllib.request.urlopen(urllib.request.Request(url, headers=UA), timeout=60).read()
def save(url, path):
    if os.path.exists(path) and os.path.getsize(path) > 0: return
    os.makedirs(os.path.dirname(path), exist_ok=True)
    data = get(url); open(path, 'wb').write(data)
TEX = sys.argv[1].split(',') if len(sys.argv) > 1 and sys.argv[1] else []
HDR = sys.argv[2].split(',') if len(sys.argv) > 2 and sys.argv[2] else []
MOD = sys.argv[3].split(',') if len(sys.argv) > 3 and sys.argv[3] else []
man = json.load(open(MAN)) if os.path.exists(MAN) else {}
def info(i): return json.loads(get('https://api.polyhaven.com/info/' + i))
for t in TEX:
    try:
        f = json.loads(get('https://api.polyhaven.com/files/' + t))
        maps = {'Diffuse': 'diff', 'nor_gl': 'nor_gl', 'Rough': 'rough', 'AO': 'ao'}
        got = []
        for k, s in maps.items():
            if k in f and '1k' in f[k] and 'jpg' in f[k]['1k']:
                save(f[k]['1k']['jpg']['url'], f'{OUT}/Textures/{t}/{t}_{s}.jpg'); got.append(s)
        inf = info(t); man[t] = {'type': 'texture', 'authors': list(inf.get('authors', {}).keys()), 'url': 'https://polyhaven.com/a/' + t}
        print('tex', t, got)
    except Exception as e: print('FAIL tex', t, e)
for h in HDR:
    try:
        f = json.loads(get('https://api.polyhaven.com/files/' + h))
        save(f['hdri']['2k']['hdr']['url'], f'{OUT}/HDRI/{h}_2k.hdr')
        inf = info(h); man[h] = {'type': 'hdri', 'authors': list(inf.get('authors', {}).keys()), 'url': 'https://polyhaven.com/a/' + h}
        print('hdri', h)
    except Exception as e: print('FAIL hdri', h, e)
for m in MOD:
    try:
        f = json.loads(get('https://api.polyhaven.com/files/' + m))
        fb = f.get('fbx', {}).get('1k', {}).get('fbx')
        if fb:
            save(fb['url'], f'{OUT}/Models/{m}/{m}.fbx')
            for rel, inc in fb.get('include', {}).items():
                save(inc['url'], f'{OUT}/Models/{m}/' + rel)
        else:
            g = f['gltf']['1k']['gltf']
            save(g['url'], f'{OUT}/Models/{m}/{m}.gltf')
            for rel, inc in g.get('include', {}).items():
                save(inc['url'], f'{OUT}/Models/{m}/' + rel)
        inf = info(m); man[m] = {'type': 'model', 'authors': list(inf.get('authors', {}).keys()), 'url': 'https://polyhaven.com/a/' + m}
        print('model', m, 'fbx' if fb else 'gltf')
    except Exception as e: print('FAIL model', m, e)
json.dump(man, open(MAN, 'w'), indent=1)

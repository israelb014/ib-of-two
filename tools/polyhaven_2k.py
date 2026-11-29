# Upgrades Poly Haven textures to 2K diffuse + normal (PC tier; Android is capped at 1024 by the importer).
import json, os, sys, urllib.request
UA = {'User-Agent': 'ib-of-two-asset-fetch'}
T = os.path.expanduser('~/work/ib-of-two/Assets/ThirdParty/PolyHaven/Textures')
for t in sorted(os.listdir(T)):
    if not os.path.isdir(f'{T}/{t}'): continue
    try:
        f = json.loads(urllib.request.urlopen(urllib.request.Request('https://api.polyhaven.com/files/' + t, headers=UA), timeout=60).read())
        for k, suf in (('Diffuse', 'diff'), ('nor_gl', 'nor_gl')):
            u = f.get(k, {}).get('2k', {}).get('jpg', {}).get('url')
            if not u: continue
            data = urllib.request.urlopen(urllib.request.Request(u, headers=UA), timeout=120).read()
            open(f'{T}/{t}/{t}_{suf}.jpg', 'wb').write(data)
        print('2k', t, flush=True)
    except Exception as e: print('FAIL', t, e, flush=True)

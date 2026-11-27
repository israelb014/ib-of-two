# Mixamo downloader using the logged-in session token (~/work/_secrets/mixamo.token).
# Raw Mixamo files go to Assets/ThirdParty/Mixamo (git-ignored) and are backed up to ~/GameAssets/ib-of-two/mixamo.
import json, os, sys, time, urllib.request, shutil, zipfile, io
TOK = open(os.path.expanduser('~/work/_secrets/mixamo.token')).read().strip()
API = 'https://www.mixamo.com/api/v1'
ROOT = os.path.expanduser('~/work/ib-of-two/Assets/ThirdParty/Mixamo')
BAK = os.path.expanduser('~/GameAssets/ib-of-two/mixamo')
H = {'Authorization': 'Bearer ' + TOK, 'X-Api-Key': 'mixamo2', 'Content-Type': 'application/json', 'Accept': 'application/json'}
def req(method, path, body=None):
    r = urllib.request.Request(API + path if path.startswith('/') else path, method=method, headers=H,
                               data=json.dumps(body).encode() if body is not None else None)
    try: return json.loads(urllib.request.urlopen(r, timeout=120).read() or b'{}')
    except urllib.error.HTTPError as e: raise RuntimeError(f'{e.code} {e.read()[:400]}')
def search(q, typ='Motion', limit=24):
    return req('GET', f'/products?page=1&limit={limit}&type={typ}&query=' + urllib.parse.quote(q))['results']
def product(pid, cid): return req('GET', f'/products/{pid}?similar=0&character_id={cid}')
def fetch(url): return urllib.request.urlopen(urllib.request.Request(url), timeout=300).read()
def export(cid, name, gms, prefs, typ='Motion'):
    body = {'character_id': cid, 'product_name': name, 'type': typ, 'preferences': prefs, 'gms_hash': gms}
    req('POST', '/animations/export', body)
    for _ in range(300):
        time.sleep(2)
        m = req('GET', f'/characters/{cid}/monitor')
        if m.get('status') == 'completed': return fetch(m['job_result'])
        if m.get('status') == 'failed': raise RuntimeError('export failed ' + json.dumps(m)[:400])
    raise RuntimeError('timeout')
def save(sub, fname, data):
    for base in (ROOT, BAK):
        os.makedirs(f'{base}/{sub}', exist_ok=True)
        if data[:2] == b'PK':
            with zipfile.ZipFile(io.BytesIO(data)) as z:
                for n in z.namelist():
                    if n.lower().endswith('.fbx'):
                        open(f'{base}/{sub}/' + os.path.basename(n), 'wb').write(z.read(n))
        else: open(f'{base}/{sub}/{fname}', 'wb').write(data)
import urllib.parse
def gms_str(g, inplace):
    g = dict(g); g['inplace'] = bool(inplace)
    g['params'] = ','.join(str(p[1]) for p in g['params']) if isinstance(g['params'], list) else g['params']
    if isinstance(g.get('trim'), list): g['trim'] = g['trim']
    return g
ANIM_PREFS = {'format': 'fbx7_unity', 'skin': 'false', 'fps': '30', 'reducekf': '0'}
CHAR_PREFS = {'format': 'fbx7_unity', 'skin': 'true', 'fps': '30', 'reducekf': '0', 'mesh': 't-pose'}
if __name__ == '__main__':
    print(json.dumps(search(sys.argv[1], sys.argv[2] if len(sys.argv) > 2 else 'Motion')[:3], indent=1)[:1500])

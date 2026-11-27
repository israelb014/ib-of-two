# Downloads OpenGameArt entries only if their sole license is CC0. Usage: oga_dl.py <category> slug1 slug2 ...
import sys, os, re, json, urllib.request, urllib.parse, html
ROOT = os.path.expanduser('~/work/ib-of-two')
MAN = ROOT + '/_downloads/oga_manifest.json'
UA = {'User-Agent': 'Mozilla/5.0 ib-of-two-asset-fetch'}
def get(u): return urllib.request.urlopen(urllib.request.Request(u, headers=UA), timeout=90).read()
man = json.load(open(MAN)) if os.path.exists(MAN) else {}
cat = sys.argv[1]
for slug in sys.argv[2:]:
    try:
        page = get('https://opengameart.org/content/' + slug).decode('utf8', 'replace')
        lic = re.search(r'License\(s\):(.*?)</div>\s*</div>\s*</div>', page, re.S)
        lics = re.findall(r"license-name'>([^<]+)<", page)
        if not lics or any(l.strip() != 'CC0' for l in lics):
            print('SKIP (license)', slug, lics); continue
        author = re.search(r'Author:&nbsp;.*?<a[^>]*>([^<]+)</a>', page, re.S)
        files = sorted(set(re.findall(r'https://opengameart.org/sites/default/files/[^"\']+', page)))
        files = [f for f in files if re.search(r'\.(zip|ogg|wav|mp3|flac|7z|rar)$', f, re.I) and '/styles/' not in f]
        d = f'{ROOT}/_downloads/oga/{slug}'; os.makedirs(d, exist_ok=True)
        for f in files:
            p = d + '/' + urllib.parse.unquote(f.rsplit('/', 1)[1])
            if not os.path.exists(p): open(p, 'wb').write(get(f))
        man[slug] = {'category': cat, 'author': html.unescape(author.group(1)) if author else '?', 'license': 'CC0', 'url': 'https://opengameart.org/content/' + slug, 'files': [os.path.basename(f) for f in files]}
        print('OK', slug, len(files), man[slug]['author'])
    except Exception as e: print('FAIL', slug, e)
json.dump(man, open(MAN, 'w'), indent=1)

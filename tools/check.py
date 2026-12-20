"""Check the theme data, embedded SVG resources, and theme color contrast."""
from pathlib import Path
from xml.etree import ElementTree
import base64
import json
import re
import sys

ROOT = Path(sys.argv[1]).resolve() if len(sys.argv)>1 else Path(__file__).resolve().parents[1]
manifest = json.loads((ROOT / 'plugin.json').read_text(encoding='utf8'))
assert manifest['name'] == 'snowstar-antigravity'
theme_file, = (ROOT / 'themes').glob('*.json')
assert theme_file.stat().st_size <= 65536
theme = json.loads(theme_file.read_text(encoding='utf8'))
assert theme['id'] == theme_file.stem and theme['mode']=='dark'
assert set(theme['wallpapers']) == {'home','chat'}
sidecar = ROOT / 'sidecars' / 'companion'
config = json.loads((sidecar / 'sidecar.json').read_text(encoding='utf8'))
assert config['command'] == './Snowstar.exe' and config['args'] == []
assert (sidecar / 'Snowstar.exe').read_bytes()[:2] == b'MZ'

def luminance(value):
    assert re.fullmatch('#[0-9a-fA-F]{6}', value)
    channels = (int(value[j:j+2],16)/255 for j in (1,3,5))
    return sum(f * (v/12.92 if v <= .04045 else ((v+.055)/1.055)**2.4)
               for f,v in zip((.2126,.7152,.0722), channels))

def contrast(a,b):
    lo,hi = sorted((luminance(a),luminance(b)))
    return (hi+.05)/(lo+.05)

c = theme['seeds']
ratios = [contrast(c['primary'], c['primaryForeground'])]
for surface in ['background','card','sidebar','cardStrong','sidebarStrong']:
    ratios.extend(contrast(c[surface], c[t]) for t in ['foreground','codeForeground','link','success','warning','error'])
    ratios.extend(contrast(c[surface],v) for v in theme['syntax'].values())
assert min(ratios) >= 4.5
print(f'Minimum contrast against solid UI surfaces: {min(ratios):.2f}:1')
for src in sorted({manifest['logo'], *(v['src'] for v in theme['wallpapers'].values())}):
    asset = (ROOT/src).resolve()
    assert asset.is_relative_to(ROOT/'assets') and asset.stat().st_size <= 512*1024
    text = asset.read_text(encoding='utf8')
    root = ElementTree.fromstring(text)
    assert root.tag == '{http://www.w3.org/2000/svg}svg'
    assert not re.search(r'<!DOCTYPE|@import|<script|foreignObject|url\((?!#)',text,re.I)
    ids = [el.attrib['id'] for el in root.iter() if 'id' in el.attrib]
    assert len(ids) == len(set(ids))
    count = 0
    for el in root.iter():
        for key,value in el.attrib.items():
            assert not key.lower().startswith('on')
            if not key.endswith('href'):
                continue
            if value.startswith('#'):
                assert value[1:] in ids
            else:
                assert value.startswith('data:image/webp;base64,')
                data = base64.b64decode(value.split(',')[1],validate=True)
                assert data[:4]==b'RIFF' and data[8:12]==b'WEBP'
                count += 1
    assert count == {'sky':1, 'star':0}[asset.stem]
    if count:
        assert 'prefers-reduced-motion' in text
    print(f'{src}: {asset.stat().st_size} bytes, {count} embedded images')

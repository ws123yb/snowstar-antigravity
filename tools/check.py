"""Check the theme data, embedded SVG resources, and theme color contrast."""
from pathlib import Path
from xml.etree import ElementTree
import json
import re
import sys

ROOT = Path(sys.argv[1]).resolve() if len(sys.argv)>1 else Path(__file__).resolve().parents[1]
manifest = json.loads((ROOT / 'plugin.json').read_text(encoding='utf8'))
assert manifest['name'] == 'snowstar-antigravity'
presets = sorted((ROOT / 'themes').glob('*.json'))
assert len(presets) == 8
sidecar = ROOT / 'sidecars' / 'companion'
config = json.loads((sidecar / 'sidecar.json').read_text(encoding='utf8'))
assert config['command'] == './Snowstar.exe' and config['args'] == ['--sidecar']
assert (sidecar / 'Snowstar.exe').read_bytes()[:2] == b'MZ'

def luminance(value):
    assert re.fullmatch('#[0-9a-fA-F]{6}', value)
    channels = (int(value[j:j+2],16)/255 for j in (1,3,5))
    return sum(f * (v/12.92 if v <= .04045 else ((v+.055)/1.055)**2.4)
               for f,v in zip((.2126,.7152,.0722), channels))

def contrast(a,b):
    lo,hi = sorted((luminance(a),luminance(b)))
    return (hi+.05)/(lo+.05)

modes = []
for theme_file in presets:
    assert theme_file.stat().st_size <= 65536
    theme = json.loads(theme_file.read_text(encoding='utf8'))
    assert theme['id'] == theme_file.stem and not theme.get('wallpapers')
    modes.append(theme['mode'])
    assert theme['seeds']['homeGlow'].endswith('00')
    c = theme['seeds']
    ratios = [contrast(c['primary'], c['primaryForeground'])]
    for surface in ['background','card','sidebar','cardStrong','sidebarStrong']:
        ratios.extend(contrast(c[surface], c[t]) for t in ['foreground','codeForeground','link','success','warning','error'])
        ratios.extend(contrast(c[surface],v) for v in theme['syntax'].values())
    assert min(ratios) >= 4.5, (theme_file, min(ratios))
    print(f'{theme_file.stem} minimum contrast: {min(ratios):.2f}:1')
assert modes.count('light') == modes.count('dark') == 4
star = ROOT / manifest['logo']
assert star.stat().st_size <= 512*1024
assert ElementTree.parse(star).getroot().tag == '{http://www.w3.org/2000/svg}svg'

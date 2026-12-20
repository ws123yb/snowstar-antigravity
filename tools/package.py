"""Assemble the installable folder and zip from an explicit runtime-only list."""
from pathlib import Path
import json
import argparse
from zipfile import ZipFile, ZIP_DEFLATED

root = Path(__file__).resolve().parents[1]
plugin = json.loads((root / 'plugin.json').read_text(encoding='utf8'))
args = argparse.ArgumentParser()
args.add_argument('--still', action='store_true', help='Disable motion in all three wallpaper images')
still = args.parse_args().still
package = root / 'dist' / ('still' if still else '') / plugin['name']
files = ['plugin.json','themes/snowstar.json','assets/home.svg','assets/runner.svg',
         'assets/sky.svg','assets/star.svg']
if package.exists():
    unexpected = [p for p in package.rglob('*') if p.is_file() and p.relative_to(package).as_posix() not in files]
    if unexpected:
        raise RuntimeError(f'Unexpected files in the staging folder: {unexpected}')
suffix = '-still' if still else ''
zipfile = root / 'dist' / f"Snowstar-v{plugin['version']}{suffix}.zip"
package.mkdir(parents=True, exist_ok=True)
with ZipFile(zipfile,'w',compression=ZIP_DEFLATED,compresslevel=9) as archive:
    for path in files:
        data = (root / path).read_bytes()
        if still and path.endswith('.svg') and path != 'assets/star.svg':
            assert data.count(b'</style>') == 1
            data = data.replace(b'</style>',b'*{animation:none!important}.kicks,.flake{display:none}</style>')
        dest = package / path
        dest.parent.mkdir(parents=True, exist_ok=True)
        dest.write_bytes(data)
        archive.writestr(path,data)
with ZipFile(zipfile) as archive:
    assert archive.testzip() is None
    for path in files:
        assert archive.read(path)==(package/path).read_bytes()
print(zipfile, zipfile.stat().st_size,'bytes')

"""Assemble the installable folder and zip from an explicit runtime-only list."""
from pathlib import Path
import json
from zipfile import ZipFile, ZIP_DEFLATED

root = Path(__file__).resolve().parents[1]
plugin = json.loads((root / 'plugin.json').read_text(encoding='utf8'))
package = root / 'dist' / 'v3' / plugin['name']
files = ['plugin.json','THIRD_PARTY_NOTICES.txt',*(p.relative_to(root).as_posix() for p in sorted((root/'themes').glob('*.json'))),'assets/star.svg',
         'sidecars/companion/sidecar.json','sidecars/companion/Snowstar.exe']
if package.exists():
    unexpected = [p for p in package.rglob('*') if p.is_file() and p.relative_to(package).as_posix() not in files]
    if unexpected:
        raise RuntimeError(f'Unexpected files in the staging folder: {unexpected}')
zipfile = root / 'dist' / f"Snowstar-v{plugin['version']}-Windows.zip"
package.mkdir(parents=True, exist_ok=True)
with ZipFile(zipfile,'w',compression=ZIP_DEFLATED,compresslevel=9) as archive:
    for path in files:
        data = (root / path).read_bytes()
        dest = package / path
        dest.parent.mkdir(parents=True, exist_ok=True)
        dest.write_bytes(data)
        archive.writestr(path,data)
with ZipFile(zipfile) as archive:
    assert archive.testzip() is None
    for path in files:
        assert archive.read(path)==(package/path).read_bytes()
print(zipfile, zipfile.stat().st_size,'bytes')

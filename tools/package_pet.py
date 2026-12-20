"""Build the theme-free plugin from the exact same single-file Windows EXE."""
import hashlib
import json
import shutil
from pathlib import Path
from zipfile import ZipFile,ZIP_DEFLATED

root=Path(__file__).resolve().parents[1]
dist=root/'dist'
meta=json.loads((root/'pet/plugin.json').read_text(encoding='utf8'))
control='sidecars/companion/sidecar.json'
config=json.loads((root/'pet'/control).read_text(encoding='utf8'))
exe=dist/'Snowstar-Pet.exe'
assert config['command']=='./'+exe.name and config['args']==['--sidecar']
assert meta['name']=='snowstar-pet' and 'themes' not in meta
binary=exe.read_bytes()
assert binary[:2]==b'MZ' and len(binary)>1000000
assert all(marker not in binary for marker in (b'assets/sky.svg',b'assets/home.svg',b'themes/snowstar.json',b'WEBPVP8'))
folder=dist/'windows'/meta['name']
for source, destination in ((exe,root/'pet/sidecars/companion'/exe.name),
                            (root/'assets/star.svg',root/'pet/assets/star.svg')):
    destination.parent.mkdir(parents=True,exist_ok=True)
    shutil.copyfile(source,destination)
files={'THIRD_PARTY_NOTICES.txt':root/'THIRD_PARTY_NOTICES.txt','plugin.json':root/'pet/plugin.json',control:root/'pet'/control,
       'assets/star.svg':root/'pet/assets/star.svg','sidecars/companion/'+exe.name:exe}
if folder.exists():
    assert not [p for p in folder.rglob('*') if p.is_file() and p.relative_to(folder).as_posix() not in files]
bundle=dist/("Snowstar-Pet-v"+meta['version']+"-Plugin.zip")
with ZipFile(bundle,'w',ZIP_DEFLATED,compresslevel=9) as z:
    for name,src in files.items():
        dest=folder/name
        dest.parent.mkdir(exist_ok=True,parents=True)
        shutil.copyfile(src,dest)
        z.write(dest,name)
with ZipFile(bundle) as z:
    assert z.testzip() is None and set(z.namelist())==set(files)
    assert all(z.read(name)==src.read_bytes() for name,src in files.items())
for file in (exe,bundle):
    print(file.name,file.stat().st_size,hashlib.sha256(file.read_bytes()).hexdigest())

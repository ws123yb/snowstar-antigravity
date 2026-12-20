"""Prepare the optional self-contained local preview, excluding it from git."""
from pathlib import Path
import hashlib
import json
import shutil
import zipfile

root=Path(__file__).resolve().parents[1]
out=root/'dist'/'Preview'
out.mkdir(exist_ok=True,parents=True)
for path in ['preview.js','preview.css','effort.js','effort.css','THIRD_PARTY_NOTICES.txt','palettes.js','companions.js','art/cat.png','art/walk.png','assets/star.svg']:
    (out/path).parent.mkdir(exist_ok=True)
    shutil.copyfile(root/path,out/path)
(out/'packs').mkdir(exist_ok=True)
entries=json.loads((root/'companions.js').read_text(encoding='utf8').split('const packs = ')[1].strip().rstrip(';'))
for entry in entries:
    path=root/'.work'/'companions'/(entry['id']+'.zip')
    assert hashlib.sha256(path.read_bytes()).hexdigest()==entry['sha']
    with zipfile.ZipFile(path) as z:
        (out/'packs'/(entry['id']+'.webp')).write_bytes(z.read('spritesheet.webp'))
html=(root/'preview.html').read_text(encoding='utf8').replace('<body>', '<body data-bundled="true">')
(out/'index.html').write_text(html,encoding='utf8')
print(out/'index.html')

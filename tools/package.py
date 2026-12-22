"""Build a self-contained ZIP from a fresh publish directory."""
from pathlib import Path
import hashlib, json, os, re, subprocess, tempfile, zipfile
from xml.etree import ElementTree

root = Path(__file__).resolve().parents[1]
out = root / 'artifacts'
out.mkdir(exist_ok=True)
version = ElementTree.parse(root/'Game/Tochki.csproj').findtext('.//Version')
if not re.fullmatch(r'\d+\.\d+\.\d+', version) or not (root/'Запуск.txt').read_text('utf8').startswith('ТОЧКИ '+version+' '):
    raise ValueError('Check app version and Запуск.txt')
archive = out/'Tochki-win-x64.zip'
items = {'Tochki.exe','Tochki.deps.json','Tochki.runtimeconfig.json','Запуск.txt',
         'LICENSE','THIRD_PARTY_NOTICES.md','Silero-LICENSE.txt','course.json','voice/index.json'}
# Game declares win-x64. Passing -r globally would also change Core's lock graph.
subprocess.run(['dotnet','restore','Game','--locked-mode','-p:SelfContained=true'],cwd=root,check=True)
with tempfile.TemporaryDirectory(prefix='Tochki-') as tmp:
    stage = Path(tmp)
    subprocess.run(['dotnet','publish','Game','--no-restore','-c','Release','-r','win-x64',
                    '--self-contained','true','-p:PublishTrimmed=false','-o',stage],cwd=root,check=True)
    deps = json.loads((stage/'Tochki.deps.json').read_bytes())['libraries']
    if 'Tochki/'+version not in deps:
        raise ValueError('Wrong binary version')
    with zipfile.ZipFile(archive.with_suffix('.part'),'w',zipfile.ZIP_DEFLATED,compresslevel=5) as z:
        for f in sorted(stage.rglob('*')):
            if not f.is_file() or f.name=='createdump.exe' or f.suffix in ['.pdb','.xml']:
                continue
            name = f.relative_to(stage).as_posix()
            if name not in items and not re.fullmatch(
                r'(?:ru/)?[\w.-]+\.dll|characters/\w+\.png|(?:voice|effects)/[\w.-]+\.wav|licenses/[\w.-]+\.[tT][xX][tT]',name):
                raise ValueError(name)
            data = f.read_bytes()
            flat = data.replace(b'\0',b'').lower()
            if (b'users\\' in flat or b'users/' in flat or str(root).lower().encode() in flat
                or data.startswith((b'SQLite format 3',b'PK\x03\x04'))):
                raise ValueError('Private path or container in '+name)
            z.writestr(name,data)
    os.replace(archive.with_suffix('.part'),archive)
with archive.open('rb') as f:
    digest=hashlib.file_digest(f,'sha256').hexdigest()
(out/'SHA256SUMS.txt').write_text(digest+'  '+archive.name+'\n','utf8')
print(version,digest)

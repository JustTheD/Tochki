"""Приёмка на чистых временных копиях ZIP. Запускать из корня на Windows."""
from pathlib import Path
import tempfile,hashlib,zipfile,subprocess,os,json,sys
root=Path(__file__).resolve().parents[1]
def run(*args,**kwargs):
    subprocess.run(args,cwd=root,check=True,**kwargs)
out=root/'artifacts'
archive=out/'Tochki-win-x64.zip'
with archive.open('rb') as f:
    assert hashlib.file_digest(f,'sha256').hexdigest()==(out/'SHA256SUMS.txt').read_text().split()[0]
def inputs():
    return [(root/p).read_bytes() for p in ['examples/voice.ru.json','assets/course.json']]
original=inputs()
run(sys.executable,'tools/course.py')
assert inputs()==original, 'Course regeneration changed content'
row=next(r for r in json.loads(original[0])['lines'] if r['id']=='ok')
assert row['text']=='Здорово! Ты нашёл решение!' and row['spoken']=='Зд+орово! Ты нашёл решение!'
run(sys.executable,'tools/voice.py','--check',stdout=subprocess.DEVNULL)
with tempfile.TemporaryDirectory(prefix='Проверка содержимого ') as folder:
    tmp=Path(folder)
    with zipfile.ZipFile(archive) as z:
        assert not z.testzip()
        z.extractall(tmp)
    for name in ['Tochki.exe','e_sqlite3.dll','coreclr.dll','PresentationFramework.dll','Запуск.txt','Silero-LICENSE.txt','THIRD_PARTY_NOTICES.md','LICENSE','licenses/Microsoft.Data.Sqlite.txt']:
        assert (tmp/name).is_file()
    assert len(list(tmp.glob('characters/*.png')))==15 and len(list(tmp.glob('effects/*.wav')))==8
    for f in (root/'assets').rglob('*'):
        if f.is_file():assert (tmp/f.relative_to(root/'assets')).read_bytes()==f.read_bytes()
    assert [p.name for p in tmp.rglob('*.exe')]==['Tochki.exe']
    clips=json.loads((tmp/'voice/index.json').read_text('utf8'))
    praise=(tmp/'voice'/clips['ok']['file']).read_bytes()
    assert hashlib.sha256(praise).hexdigest()==clips['ok']['sha256']
    assert clips['ok']['text']==row['text']
    assert {v['file'] for v in clips.values()}=={p.name for p in (tmp/'voice').glob('*.wav')}
    assert not any(p.suffix in {'.cs','.pdb','.sqlite','.pt','.py','.db','.gif','.svg'} for p in tmp.rglob('*'))
    print('ZIP + SHA + content OK',len(clips),'WAV',flush=True)
    run('dotnet','test','Tests','-c','Release','--no-restore',env=dict(os.environ,TOCHKI_ASSETS=folder))
if '--quick' in sys.argv: sys.exit(0)
run('dotnet','run','--project','Checks','-c','Release','--no-restore')
run('dotnet','run','--project','Checks','-c','Release','--no-build','--','external')
for scenario in ('practice','training','dialogs','portable'):
    run('dotnet','run','--project','Checks','-c','Release','--no-build','--',scenario)
if len(sys.argv)>1:
    run('dotnet','run','--project','Checks','-c','Release','--no-build','--','compat',str(Path(sys.argv[1]).resolve()))


"""Сверка классики. Первый аргумент — исходный portable ZIP 1.4."""
import hashlib, shutil, subprocess, sys, tempfile, zipfile
from pathlib import Path
root=Path(__file__).resolve().parents[1]
subprocess.run(['dotnet','build','tools/Ladder','-c','Release','--no-restore'],cwd=root,check=True)
build=root/'tools/Ladder/bin/Release/net10.0'
with tempfile.TemporaryDirectory(prefix='Сверка уровней ') as temp:
    tmp=Path(temp)
    for name in ('Ladder.dll','Ladder.runtimeconfig.json','Ladder.deps.json'):
        shutil.copyfile(build/name,tmp/name)
    def choices(archive):
        with zipfile.ZipFile(archive) as z:
            (tmp/'Core.dll').write_bytes(z.read('Core.dll'))
        data=subprocess.check_output(['dotnet',tmp/'Ladder.dll','all-levels'],cwd=tmp)
        assert len(data.splitlines())==9600
        print(len(data.splitlines()),hashlib.sha256(data).hexdigest())
        return data
    assert choices(sys.argv[1])==choices(root/'artifacts/Tochki-win-x64.zip')

"""Local and CI preparation only. Never pushes, tags or publishes."""
import os
from pathlib import Path
import re
import subprocess
import sys
from xml.etree import ElementTree

root = Path(__file__).resolve().parents[1]
os.chdir(root)
os.environ['PYTHONUTF8'] = '1'
def run(*args):
    subprocess.run(args, check=True)

version = ElementTree.parse('Game/Tochki.csproj').findtext('.//Version')
notes = Path('docs/notes.md').read_text('utf8')
if not notes.startswith('# Точки '+version+'\n'):
    raise ValueError('Update docs/notes.md')
paths = subprocess.check_output(['git','ls-files','-z']).decode().split('\0')
for path in filter(None,paths):
    if re.search(r'(?i)(^|/)(data|artifacts|bin|obj|\.tools|\.venv|\.codex|\.vs|__pycache__)/|\.(sqlite\d*|db|pt|pth|onnx|bak|dmp|log|zip|exe|dll|pdb|pem|key|7z|rar)$',path):
        raise ValueError(path)
    body = Path(path).read_bytes()
    if (body.startswith((b'SQLite format 3',b'PK\x03\x04')) or
        re.search(rb'(?i)[a-z]:[\\/](?:users|documents and settings)[\\/]|gh[pousr]_[a-z0-9]{30,}|-----BEGIN [A-Z ]*PRIVATE KEY-----',body)):
        raise ValueError(path)
run('dotnet','restore','--locked-mode')
run('dotnet','build','-c','Release','--no-restore')
run('dotnet','test','Tests','-c','Release','--no-build')
run(sys.executable,'tools/package.py')
run(sys.executable,'tools/verify.py','--quick')
out = Path('artifacts')
(out/'ReleaseNotes.md').write_text(notes+'\n\nSHA-256\n\n    '+(out/'SHA256SUMS.txt').read_text(), 'utf8')

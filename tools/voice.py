"""Generate Russian classroom clips locally. Python 3.12 and CPU PyTorch."""
from pathlib import Path
import io, array, hashlib, json, os, re, sys, urllib.request, wave
root = Path(__file__).resolve().parents[1]
out = root / 'assets' / 'voice'
model_path = root / '.tools' / 'v5_6_ru.pt'
url = 'https://models.silero.ai/models/tts/ru/v5_6_ru.pt'
expected = '04cc9b1d08ce38bcaa9d02c488d80d3e6806d17f7eaa7c95982f36a3cbf50b2e'
speaker = 'xenia'
rate = 24000

def sha(path):
    with path.open('rb') as f:
        return hashlib.file_digest(f, 'sha256').hexdigest()

def load():
    import torch
    model_path.parent.mkdir(exist_ok=True)
    if not model_path.exists():
        part = model_path.with_suffix('.part')
        urllib.request.urlretrieve(url, part)
        if sha(part) != expected:
            raise RuntimeError('Model checksum mismatch')
        part.replace(model_path)
    if sha(model_path) != expected:
        raise RuntimeError('Model checksum mismatch')
    torch.set_num_threads(4)
    torch.manual_seed(42)
    model = torch.package.PackageImporter(io.BytesIO(model_path.read_bytes())).load_pickle('tts_models', 'model')
    model.to(torch.device('cpu'))
    return model

def build():
    lines = json.loads((root/'examples'/'voice.ru.json').read_text(encoding='utf-8-sig'))['lines']
    out.mkdir(parents=True,exist_ok=True)
    catalog = out/'index.json'
    old = json.loads(catalog.read_text(encoding='utf-8')) if catalog.exists() else {}
    new = {}
    model = None
    for row in lines:
        key, text = row['id'], row['text'].strip()
        if not re.fullmatch('[a-z][a-z0-9._-]*',key) or key in new or not text:
            raise ValueError(key)
        path = out/(key+'.wav')
        spoken = row.get('spoken',text)
        speaker = 'aidar' if row.get('speaker')=='robot' else 'xenia'
        signature = hashlib.sha256(f'{expected}/{speaker}/{rate}/{spoken}'.encode()).hexdigest()
        prev = old.get(key,{})
        if not (prev.get('signature')==signature and path.exists() and sha(path)==prev.get('sha256')):
            if '--check' in sys.argv:
                raise RuntimeError('Missing or outdated clip: '+key)
            if model is None:
                model = load()
            import torch
            torch.manual_seed(42)
            samples = model.apply_tts(text=spoken, speaker=speaker, sample_rate=rate)
            peak = samples.abs().max().item()
            if not (0.001 < peak < 100 and samples.isfinite().all().item()):
                raise ValueError('Bad audio: '+key)
            pcm = array.array('h',(samples*(28500/peak)).round().int().tolist())
            if sys.byteorder!='little':
                pcm.byteswap()
            tmp = path.with_suffix('.tmp')
            with wave.open(str(tmp),'wb') as f:
                f.setparams((1,2,rate,0,'NONE','not compressed'))
                f.writeframes(pcm.tobytes())
            tmp.replace(path)
        with wave.open(str(path),'rb') as f:
            if (f.getnchannels(),f.getsampwidth(),f.getframerate())!=(1,2,rate) or f.getnframes()<rate//4:
                raise ValueError(path)
            ms=round(f.getnframes()*1000/rate)
        new[key]=dict(text=text,speaker=speaker,event=row.get("event","school"),file=path.name,ms=ms,signature=signature,sha256=sha(path))
        print(key,ms,flush=True)
    if '--check' in sys.argv:
        if old!=new or not new:
            raise RuntimeError('Index out of sync')
    else:
        tmp=catalog.with_suffix('.tmp')
        tmp.write_text(json.dumps(new,ensure_ascii=False,indent=2),encoding='utf-8')
        tmp.replace(catalog)
if __name__=='__main__':
    build()


import json,wave,audioop,vosk,difflib,re
from pathlib import Path
vosk.SetLogLevel(-1)
model=vosk.Model('.tools/vosk-model-small-ru-0.22')
folder=Path('assets/voice')
def norm(s):return ' '.join(re.findall('[а-я]+',s.lower().replace('ё','е')))
results=[]
for k,v in json.loads((folder/'index.json').read_text('utf8')).items():
    with wave.open(str(folder/v['file'])) as f:
        pcm=f.readframes(f.getnframes())
        assert len(pcm)==2*f.getnframes() and audioop.rms(pcm,2)>80
        rec=vosk.KaldiRecognizer(model,24000)
        rec.AcceptWaveform(pcm)
        s=norm(json.loads(rec.FinalResult())['text'])
        ref=norm(v['text'])
        ratio=difflib.SequenceMatcher(None,ref,s).ratio()
        results.append((round(ratio,3),k,ref,s,audioop.rms(pcm[-480:],2)))
Path('.tools/asr.json').write_text(json.dumps(sorted(results),ensure_ascii=False,indent=2),'utf8')

"""Сопоставление PCM готового файла с парой контрольных синтезов."""
import torch,wave,array,json,voice,hashlib
model=voice.load()
def reference(text,speaker):
    torch.manual_seed(42)
    a=model.apply_tts(text=text,speaker=speaker,sample_rate=24000)
    return (a*(28500/a.abs().max().item())).round().int()
results=[]
for row in json.loads((voice.root/'examples/voice.ru.json').read_text('utf8'))['lines']:
    key=row['id']
    pairs={'ok':('Зд+орово','Здор+ово'),'v14.success.01':('Зд+орово','Здор+ово'),
        'v14.threat.single.01':('х+одом','ход+ом'),'v14.lost.one.02':('Очк+о','+Очко'),
        'v14.threat.single.07':('к+онтуре','конт+уре'),'v14.fork.success.01':('В+илка','Вилк+а'),
        'v14.ladder.reverse.goal.01':('пог+они','погон+и'),'v14.trade.goal.01':('разм+ен','р+азмен'),
        'school15.hint':('кра+я','кр+ая'),'school15.explain':('очк+и','+очки'),
        'school06.explain':('м+еста','мест+а'),'school17.explain':('сто+ят','ст+оят')}
    for a,b in [('х+ода','ход+а'),('ст+ороны','сторон+ы'),('пог+они','погон+и')]:
        if a in row['spoken'].split() or a in row['spoken'].replace('.','').replace('?','').split(): pairs[key]=(a,b)
    if key not in pairs: continue
    a,b=pairs[key];text=row['spoken']
    assert a in text,(key,text)
    speaker='aidar' if row.get('speaker')=='robot' else 'xenia'
    with wave.open(str(voice.out/(key+'.wav'))) as f:
        pcm=torch.tensor(array.array('h',f.readframes(f.getnframes()))).float()
    def corr(t):
        ref=reference(t,speaker).float()
        n=min(len(ref),len(pcm))
        return torch.cosine_similarity(pcm[:n],ref[:n],dim=0).item()
    good,bad=corr(text),corr(text.replace(a,b))
    results.append(f'| {key} | {a} | {b} | {good:.5f} | {bad:.5f} |')
    print(results[-1],flush=True)
    assert good>.999
assert len(results)>=20
for key,text,mark,alt in [
    ('school17.hint','Узкий мост между целями завершит две петл+и.','петл+и','п+етли'),
    ('fork.fail','Петл+я ещё откр+ыта. Найди последнюю верш+ину.','откр+ыта','открыт+а')]:
    with wave.open(str(voice.root/'artifacts/audio-check'/(key+'-before.wav'))) as f:
        pcm=torch.tensor(array.array('h',f.readframes(f.getnframes()))).float()
    speaker='xenia'
    good,bad=corr(text),corr(text.replace(mark,alt))
    results.append(f'| {key} (до) | {mark} | {alt} | {good:.5f} | {bad:.5f} |')
    print(results[-1],flush=True)
    assert good>.999
(voice.root/'.tools/acoustic140.txt').write_text('\n'.join(results),'utf8')
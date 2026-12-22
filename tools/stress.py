"""REG-14. Сравнение PCM с двумя вариантами ударения локальной Silero."""
import array, math, wave
import voice
import torch

model = voice.load()
for version, word in [('after', 'Зд+орово')]:
    with wave.open(str(voice.root / 'assets' / 'voice' / 'ok.wav')) as wav:
        assert wav.getframerate() == voice.rate
        pcm = array.array('h', wav.readframes(wav.getnframes()))
    torch.manual_seed(42)
    a = model.apply_tts(text=word + '! Ты нашёл решение!', speaker=voice.speaker, sample_rate=voice.rate)
    ref = array.array('h', (a * (28500 / a.abs().max().item())).round().int().tolist())
    # Пики огибающей по обе стороны провала на «р», окна по 20 мс.
    rms = [math.sqrt(sum(v*v for v in pcm[i:i+480])/480) for i in range(0, 9600, 480)]
    assert len(pcm) == len(ref)
    corr = sum(x*y for x,y in zip(pcm,ref)) / math.sqrt(sum(x*x for x in pcm)*sum(y*y for y in ref))
    print(version, len(pcm), 'PCM similarity', corr, 'RMS peaks', round(max(rms[8:13])), round(max(rms[14:19])))
    assert corr > .9999

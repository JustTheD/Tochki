"""Собственные эффекты. Шорох графита и короткие созвучия."""
import wave,math,random,array
from pathlib import Path
out=Path('assets/effects')
out.mkdir(exist_ok=True)
rng=random.Random(140)
def clip(name,seconds,notes=(),speed=1):
    values=[]
    noise=0
    for i in range(round(24000*seconds)):
        t=i/24000
        env=math.sin(math.pi*t/seconds)**1.4
        if notes:
            x=sum(math.sin(math.tau*f*t)*math.exp(-9*abs(t-(j+1)*seconds/(len(notes)+1))) for j,f in enumerate(notes))
        else:
            noise=.72*noise+.28*rng.uniform(-1,1)
            x=noise*(.58+.42*math.sin(111*t*speed))+.035*math.sin(math.tau*(740*speed+220*t)*t)
        values.append(x*env)
    scale=min(23000/max(map(abs,values)),3000/math.sqrt(sum(x*x for x in values)/len(values)))
    with wave.open(str(out/(name+'.wav')),'wb') as f:
        f.setparams((1,2,24000,0,'NONE','NONE'))
        f.writeframes(array.array('h',(round(x*scale) for x in values)).tobytes())
clip('pen',.12)
clip('bot',.15,speed=1.48)
clip('line',.34,speed=.65)
clip('shade',.22,speed=1.9)
clip('alert',.29,[440,370])
clip('win',.37,[440,554,659])
clip('star',.48,[659,880,1109])
clip('cup',.72,[392,494,587,784])

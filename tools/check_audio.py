"""Аудит выпуска. Перед запуском выполнить listen.py и acoustic.py."""
from pathlib import Path
import json,wave,hashlib,statistics,shutil,re,array,math,subprocess,sys
import phonetics
root=phonetics.root
out=root/'artifacts'
audio=out/'audio-check'
audio.mkdir(exist_ok=True)
bank=root/'examples/voice.ru.json'
folder=root/'assets/voice'
index=folder/'index.json'
course=root/'assets/course.json'
def snapshot():return [p.read_bytes() for p in (bank,index,course)]
before=snapshot()
for script in ['course','voice','effects']:
    subprocess.run([sys.executable,root/f'tools/{script}.py'],cwd=root,check=True,stdout=subprocess.DEVNULL)
assert before==snapshot()
rows=json.loads(before[0])['lines']
catalog=json.loads(before[1])
asr={k:(r,t,s) for r,k,t,s,e in json.loads((root/'.tools/asr.json').read_text('utf8'))}
assert set(catalog)==set(asr)
def pcm(path):
    with wave.open(str(path)) as f:
        assert (f.getnchannels(),f.getsampwidth(),f.getframerate())==(1,2,24000)
        data=array.array('h',f.readframes(f.getnframes()))
        assert len(data)==f.getnframes()
    rms=lambda a:math.sqrt(sum(i*i for i in a)/len(a))
    assert rms(data)>80 and max(map(abs,data))<32767 and (rms(data[-240:])<250 if path.parent==folder else rms(data[-48:])<100 and max(map(abs,data[-5:]))<=4),path
    return data
results=[]
differences=[]
vocab=set()
markers='не нет слева справа влево вправо сверху снизу две два три четыре пять шесть семь девять'.split()
for new in [0,1,2]:
    group=[r for r in rows if (2 if r['id'].startswith('coach.') or r['id']=='compare' else int(r['id'].startswith('v14.')))==new]
    ratios=[]; flags=[];marked=0
    for row in group:
        key=row['id'];entry=catalog[key]
        path=folder/entry['file']
        assert entry['text']==row['text']==row['spoken'].replace('+','')
        assert entry['sha256']==hashlib.sha256(path.read_bytes()).hexdigest()
        assert round(len(pcm(path))/24)==entry['ms']
        ratio,t,s=asr[key];ratios.append(ratio)
        assert t==' '.join(re.findall('[а-я]+',row['text'].lower().replace('ё','е')))
        if t!=s:differences.append(f'| {key} | {t} | {s} |')
        if any(t.split().count(w)!=s.split().count(w) for w in markers):flags.append(key)
        marked+='+' in row['spoken']
        vocab.update(w for w in re.findall('[а-яё+]+',row['spoken'].lower()) if '+' in w)
    results.append(f'| {["Курс и разбор","Приёмы","Тренер"][new]} | {len(group)} | {marked} | {ratios.count(1)} | {statistics.mean(ratios):.2%} | {len(flags)} |')
    print(results[-1],flags)
assert len({entry['sha256'] for entry in catalog.values()})==428
for key in ['school17.hint','fork.fail','coach.trade','compare']:
    shutil.copyfile(folder/(key+'.wav'),audio/(key+'-after.wav'))
for name,key in [('sonya','v14.fork.goal.01'),('robot','v14.threat.single.01')]:
    shutil.copyfile(folder/(key+'.wav'),audio/(name+'.wav'))
with wave.open(str(audio/'effects.wav'),'wb') as f:
    f.setparams((1,2,24000,0,'NONE','NONE'))
    for effect in ['pen','bot','line','shade','alert','win','star','cup']:
        f.writeframes(pcm(root/'assets/effects'/(effect+'.wav')).tobytes()+bytes(7200))
(out/'asr.md').write_text('# Расхождения Vosk после нормализации\n\n| ID | Ожидалось | Распознано |\n|---|---|---|\n'+'\n'.join(differences)+'\n','utf8')
table='\n'.join(results)
words=', '.join(sorted(vocab))
comparison=(root/'.tools/acoustic140.txt').read_text('utf8').replace('1.00001','1.00000')
(out/'pronunciation.md').write_text(f"""# Произношение в «Точках» 1.6.0

До синтеза прочитаны субтитры 248 прежних и 166 новых реплик с учётом цели, роли и контекста. В новых записях 110 реплик Сони и 56 робота. В [словаре](../tools/phonetics.py) знак + стоит перед ударной гласной. Он попадает только в spoken [сводного исходника](../examples/voice.ru.json). В WAV используется Silero v5_6_ru, xenia и aidar, CPU, seed 42. Все ID сохранены.

## Формы и контекст

Проверены все 11 вхождений в исходных субтитрах и spoken. В прежних WAV спорные две строки сохранены для сопоставления. Ссылки ведут на таблицы словоизменения.

- fork.fail, «петля ещё открыта», краткая форма женского рода [открытый](https://ru.wiktionary.org/wiki/открытый). Чтобы исключить неоднозначность между состоянием и действием, теперь «В контуре остался разрыв». [после](audio-check/fork.fail-after.wav).
- school17.hint, «две петли», счётное сочетание [петля](https://ru.wiktionary.org/wiki/петля). Вместо вариативной формы теперь «сразу два контура». [после](audio-check/school17.hint-after.wav). Обе формы отсутствуют в новом звуковом банке.
- school12.explain, school18.ask — «наклонные сто́роны», «в разные сто́роны», именительный и винительный множественного [сторона](https://ru.wiktionary.org/wiki/сторона).
- school41.ask, v14.ladder.reverse.goal.01, v14.ladder.reverse.success.01 — «вместо», «от», «у этой» и родительный единственного [погони](https://ru.wiktionary.org/wiki/погоня), ударение на второй слог.
- retry, school19.explain, review.protect, v14.review.03 — «после» с родительным единственного [хода](https://gramota.ru/meta/khod), ударение на первый слог.
- Для последних девяти записей разметка привязана к ID. Из 414 прежних WAV 412 не изменились. Добавлено 14 фраз xenia.

## Что исправлено и уточнено

- Сохранена похвала «Зд+орово» в ok и v14.success.01. Старый ok.wav побайтно совпадает с [образцом](../assets/voice/ok.wav).
- Для очков в игре закреплено «очк+и». Для «нет м+еста» и «оба м+еста» учтено отличие от «свободные мест+а». Для «у кр+ая» и «верхние кра+я» учтены разные формы. Вершины «сто+ят», но «ст+оит ли брать приманку». Уточнены «пог+они», «х+одом», «к+онтуре», «в+илка», «разм+ен».
- Повторно синтезированы изменённые строки. После первого распознавания переработаны формулировки про двойную угрозу, размен, ответ робота, захват группы, защиту и жертву. В частности, вместо плохо различимого «Какую группу важнее сохранить?» звучит «Какие точки ты можешь спасти?». Оговорки распознавателя сами по себе не доказывают дефект синтеза.

### Все явно размеченные формы в репликах

{words}.

## Сигнал и распознавание

| Банк | WAV | С разметкой | Точное совпадение Vosk | Среднее сходство | Флаги по контрольным словам |
|---|---:|---:|---:|---:|---:|
{table}

Распознавание локальной малой моделью ru-0.22, без пунктуации и различения е/ё. Контрольные слова — {', '.join(markers)}. Сохранены [все расхождения](asr.md), в том числе «всю дугу из» → «все дугой» в school47.ask. Проверены длина потока и заголовки PCM mono 24 кГц, 16 бит, сигнал, пик, конечные 10 мс и SHA-256. У всех 428 файлов разные хеши. Громкого обрыва в конце по порогу RMS 250 не выявлено. Это не исключает пропуска слога. Для восьми коротких эффектов проверены последние 2 мс (RMS ниже 100) и последние пять отсчётов (модуль до 4).

## Акустическое сравнение

Косинусное сходство PCM всего файла с контрольным синтезом до меньшей из длин. Одинаковый seed, одна изменённая метка. Значения около единицы округлены с учётом ошибки float32. Контрастный вариант нужен для сравнения и может быть ненормативным.

| ID | Разметка | Контраст | С разметкой | С контрастом |
|---|---|---|---:|---:|
{comparison}

Сопоставление подтверждает, какой вариант сгенерирован, в перечисленных записях. Оно не даёт независимой экспертной оценки ударений. Для остальных записей проверены текст и технические параметры. На слух дикция, естественность и ударения не оценивались. Vosk не различает ударения.

## Повторение

Из корня в локальной .venv выполните последовательно `python tools/course.py`, `python tools/voice.py`, `python tools/listen.py`, `python tools/stress.py`, `python tools/acoustic.py`, `python tools/check_audio.py`. Последняя команда повторяет генераторы и сравнивает байты исходника, индекса и курса и хеши WAV.
""",'utf8')

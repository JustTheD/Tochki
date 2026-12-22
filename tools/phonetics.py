"""Редакторский словарь Silero. Контекстные варианты задаются по ID."""
import re,json
from pathlib import Path
root=Path(__file__).resolve().parents[1]
forms="""зд+орово к+онтур к+онтура к+онтуре к+онтуров р+омба в+илка в+илку в+илки
захв+ат захв+ата захв+ату захват+ить захв+атов захв+атом замкн+и замкн+уть з+амкнута з+амкнут з+амкнутую
угр+оза угр+озу угр+озы угр+оз ход+у х+одом ход+ами ход+ов х+одят
очк+о очк+а очк+и очк+ов очк+ами т+очка т+очку т+очки т+очек т+очкой т+очками т+очке
л+есенка л+есенки л+есенку л+естнице л+естницы лов+ушка лов+ушку м+остик
разм+ен разм+ене ж+ертва прим+анку пог+оню пог+оня в+овремя
ц+ели ц+елями ц+елью цеп+очка цеп+очки цеп+очке цеп+очку цеп+очкой
сторон+а ст+орону сторон+ами в+ыход в+ыхода в+ыходов в+ыходы
кр+ая кра+ю +узел узл+а узл+ы узл+ов верш+ины верш+ину верш+ина
спаст+и защ+ита защищ+аться двойн+ую з+анял зан+ять повт+ор отв+ет отв+ета
сл+ева спр+ава сн+изу св+ерху вл+ево впр+аво р+яда ряд+у р+ядом разр+ыв
п+ару п+ары п+арой р+обот р+обота р+оботу р+оботом с+ерия с+ерии
поз+ицию поз+иции кольц+о кольц+е гр+уппа гр+уппу гр+уппы гр+уппой
внутр+и снар+ужи закр+ыть отв+етит пост+авить ст+авлю прервал+ась з+амкнутая сто+ят петл+я ст+оит р+омбов"""
lex={v.replace('+',''):v.index('+') for v in forms.split()}
def mark(row):
    def accent(m):
        word=m[0]
        context={
            "хода":("х+ода",("retry","school19.explain","review.protect","v14.review.03")),
            "стороны":("ст+ороны",("school12.explain","school18.ask")),
            "погони":("пог+они",("school41.ask","v14.ladder.reverse.goal.01","v14.ladder.reverse.success.01"))}
        if word.lower() in context:
            form,ids=context[word.lower()]
            assert row["id"] in ids,row
            i=form.index("+")
        else: i=lex.get(word.lower())
        return word if i is None else word[:i]+'+'+word[i:]
    row['spoken']=re.sub('[А-Яа-яЁё]+',accent,row['text'])
    row['spoken']=row['spoken'].replace("верхние кр+ая","верхние кра+я").replace("свободные места","свободные мест+а").replace("Пустые места","Пустые мест+а").replace("оба места","оба м+еста").replace("нет места","нет м+еста")
    assert row['spoken'].replace('+','')==row['text']
    assert not re.search(r'\+[^аеёиоуыэюя]',row['spoken'],re.I)

def extend(lines):
    bank=json.loads((root/'examples/tactics.ru.json').read_text('utf8'))['lines']
    for row in bank: lines[row['id']]=row
    advice={
        "capture":"Давай поищем последний узел для захвата.",
        "save":"Потренируемся спасать точки от окружения.",
        "fork":"Посмотрим, как устроена вилка.",
        "antifork":"Научимся замечать двойную угрозу заранее.",
        "bridge":"Проверим, где можно соединить две группы.",
        "ladder":"Разберём погоню по ступенькам.",
        "escape":"Поищем выход из лесенки.",
        "counter":"Проверим, когда помогает встречная атака.",
        "sacrifice":"Выясним, зачем иногда отдают точку.",
        "trade":"При размене важно учесть ответ соперника.",
        "recapture":"Посмотрим, как окружить чужой контур.",
        "fronts":"Сравним угрозы в разных частях поля.",
        "trap":"Давай разберём ловушку по шагам."}
    for topic,text in advice.items():
        key='coach.'+topic
        lines[key]=dict(id=key,text=text,event="coach")
    lines["compare"]=dict(id="compare",text="Сравни оба варианта. Сколько очков останется после ответа соперника?",event="compare")
    for row in lines.values(): mark(row)
    assert len(lines)==428
    seen=set()
    for r in lines.values():
        key=re.sub('[^а-яё]','',r['text'].lower())
        assert key not in seen,r
        seen.add(key)

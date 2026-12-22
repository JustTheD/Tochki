namespace Tochki;
public partial class Shell
{
    void Skills(bool games=false,int page=0,Topic? focus=null,bool reverse=false,int examples=0){
        Page("Тренировка / Мои навыки",Training,"Назад",true);
        Label(focus?.Name??"Мои навыки",54,111,770,76,41);
        Box(829,111,555,69,"#DFEAF6");
        foreach(bool source in new[]{false,true})
            Btn(source?"В партиях":"Упражнения",837+(source?271:0),117,266,56,
                ()=>Skills(source,page,focus,reverse),games==source?White:"#DFEAF6",games==source?Blue:Muted);
        Card(52,211,825,630);Card(902,211,480,630);
        var tip=Coach.Advice(Me);
        var topic=focus??(Me.Tips?tip.Topic:Topic.All[page*7]);
        bool role=focus==null?Me.Tips&&tip.Reverse:reverse;
        if(focus==null){
            Label(games?"Самостоятельные решения в партиях":"С первой попытки без подсказок",88,226,760,57,27);
            Label("До 20 последних позиций каждой роли • нажми на тему",88,281,760,40,19,Muted);
            int k=0;
            foreach(var t in Topic.All.Skip(7*page).Take(7)){
                int y=334+60*k++;
                var main=Coach.Stats(Me,t.Id,false,games);
                var other=Coach.Stats(Me,t.Id,true,games);
                bool second=other.Count>main.Count;
                var sample=second?other:main;
                if(t==topic)Box(72,y,784,56,Pale,15);
                Label(t.Name,90,y,261,54,22,t==topic?Blue:Ink);
                Label(second?"II":"I",327,y,36,54,16,Muted,true);
                if(sample.Count>=5){
                    Box(370,y+21,216,13,"#E6EFF9",7);
                    if(sample.Wins>0)Box(370,y+21,216d*sample.Wins/sample.Count,13,sample.Wins*4>=3*sample.Count?Green:Blue,7);
                }
                Label(sample.Text,590,y,213,54,19,sample.Count<5?Muted:Ink,true);
                Label("›",812,y,38,53,28,Blue);
                Tap(t.Name,73,y,780,54,()=>Skills(games,page,t,second));
            }
            Btn(page==0?"Ещё 6 приёмов  ›":"‹  Первые 7 приёмов",82,769,345,53,()=>Skills(games,1-page),White,Blue,20);
            Label("I / II  •  роль с бо́льшим числом примеров",426,767,432,57,17,Muted,true);
        }else{
            foreach(bool second in new[]{false,true}){
                int x=76+(second?391:0);
                Btn(focus.Goal(second),x,231,382,56,()=>Skills(games,page,focus,second),reverse==second?Blue:Pale,reverse==second?White:Blue,19);
            }
            var sample=Coach.Stats(Me,focus.Id,reverse,games);
            var events=Me.Skills.Values.Where(e=>e.Topic==focus.Id&&e.Reverse==reverse&&(e.MatchId!=null)==games)
                .OrderByDescending(e=>e.LastRepeat??e.Time).ToArray();
            Label(sample.Text+"    "+sample.Trend,90,295,752,62,26);
            Label(games?"С предупреждением отдельно • "+events.Count(e=>e.Help!=0):
                $"С подсказкой или показом • {events.Count(e=>e.Help!=0)}     Исправлено • {events.Count(e=>e.Corrected)}     Освоено при повторе • {events.Count(e=>e.Repeated)}",
                90,357,764,47,18,Muted,wrap:true);
            int k=0;
            foreach(var e in events.Skip(examples*5).Take(5)){
                int y=415+k++*66;
                string result=games?e.Action+(e.Success?" ✓":" • повторить")+(e.Help>0?" • помощь":""):
                    e.Corrected?"После ошибки":e.Help>0?"С помощью":"Самостоятельно";
                string source=games?$"Ход {e.Index+1}":$"Уровень {e.Level-100}";
                Label($"{(e.LastRepeat??e.Time).LocalDateTime:dd.MM.yyyy}    {source}   •   {result}",90,y,554,60,18);
                bool ready=e.MatchId==null||F.Game(e.MatchId).Done;
                Btn(ready?"К позиции":"Игра идёт",650,y+4,200,51,()=>{
                    if(e.MatchId!=null)Replay(e.MatchId,e.Index);
                    else BeginSeries(new([e.Exercise!],e.Level,false){State="done",Moves=[..e.Moves],Return=Me.Training,Coached=true,Help=e.Help});
                },size:18).IsEnabled=ready;
            }
            Btn("Все приёмы",83,766,310,55,()=>Skills(games,page));
            if(examples>0)Btn("‹",642,766,89,55,()=>Skills(games,page,focus,reverse,examples-1));
            if(events.Length>5*(examples+1))Btn("›",744,766,89,55,()=>Skills(games,page,focus,reverse,examples+1));
        }
        if(focus==null)Btn("Разбор партий",61,849,300,45,()=>Library(false),White,Blue,19);
        Face(8,1051,157,175);
        Label(focus==null&&Me.Tips?"Совет Сони":"Практика",925,335,434,62,30,Ink,true);
        Box(932,410,421,171,Pale,20);
        Label(topic.Name+"  •  "+topic.Goal(role),952,419,381,67,21,Blue,true,wrap:true);
        Label(focus==null&&Me.Tips?tip.Reason:"Три позиции. Уровень "+SelectedRival.Number+". Можно вернуться к прерванной серии.",953,481,378,92,19,Ink,true,wrap:true);
        if(Me.Training is {Coached:true})Btn("Продолжить серию",938,590,409,49,ResumeSeries);
        else Label("3 позиции   •   "+SelectedRival.Title,940,585,401,58,20,Muted,true);
        MainBtn("Потренировать",937,651,411,async()=>{
            var ct=life.Token;var player=Me;
            var queue=await Task.Run(()=>Coach.Queue(player,topic,role));
            if(ct.IsCancellationRequested)return;
            var session=new Series(queue,SelectedRival.Id,false){Coached=true,Return=player.Training is {Coached:true} old?old.Return:player.Training};
            if(await Save(f=>{var p=f.Who(player.Id);p.LastAdvice=topic.Id;p.Training=session;}))Episode(true);
        });
        if(focus==null&&Me.Tips){
            Btn("Другой совет",940,722,408,47,async()=>{if(await Save(f=>f.Who(Me.Id).LastAdvice=topic.Id))Skills(games,page);},White,Blue,19);
            if(Me.Audio.Hints&&page==0&&!games)Speak("coach."+topic.Id,important:true);
        }
        Btn(Me.Tips?"Отключить советы":"Включить советы",940,776,408,47,async()=>{
            if(await Save(f=>f.Who(Me.Id).Tips=!Me.Tips))Skills(games,page,focus,reverse);
        },White,Muted,18);
    }
}

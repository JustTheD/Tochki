namespace Tochki;
public partial class Shell
{
    async void BeginSeries(Series s){
        if(await Save(f=>f.Who(Me.Id).Training=s))Episode(true);
    }
    void ResumeSeries()=>Episode(false);
    async void Episode(bool fresh)
    {
        var series=Me.Training!;
        int index=series.Scores.Count;
        if(index==series.Queue.Length){Summary(series);return;}
        var spec=series.Queue[index];var d=spec.Build();var rival=Rival.Resolve(2,series.Level)!;
        bool study=series.Study&&!series.Previewed;
        bool replay=series.State is "done" or "show" or "miss" or "declined"||study;
        bool show=series.State=="show";
        bool done=series.State=="done";
        bool miss=series.State=="miss";
        bool declined=series.State=="declined";
        string id=Me.Id;
        Page("Приёмы / "+spec.Topic.Name+" / "+spec.Topic.Goal(spec.Reverse),Topics,"К выбору",true);
        var ct=life.Token;
        async Task<bool> Change(Action<Series,Player> edit){
            return !ct.IsCancellationRequested&&await Save(f=>{var p=f.Who(id);edit(p.Training!,p);})&&!ct.IsCancellationRequested;
        }
        var moves=series.Moves.ToList();
        if(study||show){
            if(series.Help!=2&&!await Change((s,p)=>Coach.Help(p,s,d,2)))return;
            try{moves=await Task.Run(()=>d.Demo(ct),ct);}catch(OperationCanceledException){return;}
            if(ct.IsCancellationRequested)return;
        }
        int frame=study||show?0:moves.Count;
        var board=d.Replay(moves.Take(frame));
        Label(spec.Topic.Goal(spec.Reverse),51,108,653,81,35);
        Label($"Позиция {index+1} из {series.Queue.Length}",690,113,232,69,21,Muted,true);
        Card(49,205,875,578);
        var view=Put(new Paper(board,875,578){Calm=F.Calm,Numbers=replay},49,205,875,578);
        Card(958,205,434,578);
        Face(8,984,158,146);Label("Сова Соня",1141,210,236,58,25);
        Btn("Голос • "+AudioOptions.Names[Me.Audio.Mode],1130,264,240,46,()=>AudioPanel(ResumeSeries,rival),White,Blue,17);
        if(!replay)Box(980,327,389,218,Pale);
        string line="v14."+spec.Key+".goal.01";
        var caption=Label("",991,328,375,116,22,Ink,wrap:true);
        var detail=Label(d.Detail,991,447,372,99,19,Muted,wrap:true);
        Btn("Повторить фразу",982,552,384,46,()=>Speak(line,true),White,Blue,20);
        Label("●  "+Me.Name,52,804,242,65,21,d.Side==1?Red:Blue);
        Label("●  Робот • "+rival.Title,310,804,340,65,21,d.Side==2?Red:Blue);
        var status=Label("",639,804,288,65,19,Green,true,wrap:true);
        void Say(string key,bool play,bool request=false,bool important=false){
            line=key;caption.Text=Sound.Index[key].Text;
            if(play)Speak(key,request,important);
        }
        async void Reset(bool guided=false){
            if(await Change((s,p)=>{
                s.State="play";s.Previewed=true;s.Moves=[];
                if(guided)Coach.Help(p,s,d,2);
            }))Episode(true);
        }
        async void Next(){
            if(await Change((s,p)=>{
                s.Scores.Add(declined?3:s.Wrong&&s.Help==0?4:s.Help);s.Wrong=false;s.State="play";s.Moves=[];s.Help=0;s.Previewed=false;
                if(s.Error!=null||s.Paired)p.Training=s.Return;
            })){
                if(series.Error!=null)Errors();
                else if(series.Paired)ResumeSeries();
                else Episode(true);
            }
        }
        async void Reveal(){
            if(await Change((s,p)=>{s.State="show";Coach.Help(p,s,d,2);}))Episode(true);
        }
        if(replay){
            string explanation="v14."+spec.Key+".success.01";
            if(miss)explanation=Rotation.Pick("retry");
            if(declined)explanation="v14."+spec.Key+".hint.01";
            if(study)explanation=line;
            if(done&&fresh&&series.Help==0&&Me.Audio.Praise&&Rotation.Allow(Environment.TickCount64,false))
                explanation=Rotation.Pick("success");
            Say(explanation,fresh,show,done||miss||study);
            if(done&&fresh)PlayEffect("win");
            string verdict=study?"Изучение":show?"Пример решения":miss?"Попробуй ещё":declined?"Робот уклонился":"Цель достигнута";
            bool running=false;int generation=0;
            void Seek(int n){
                frame=Math.Clamp(n,0,moves.Count);
                var b=d.Start.Copy();var steps=new List<string>();
                for(int i=0;i<frame;i++){
                    int side=b.Turn,score=b.Score(side);b.Play(moves[i]);
                    int delta=b.Score(side)-score;
                    string action=delta>0?"захват +"+delta:b.Active(moves[i])==0?"вход в домик":d.Task=="fork"&&i==0?"две угрозы":
                        d.Task=="fork"&&i==1?(Tactics.Gain(d.Replay(moves.Take(1)),moves[i],d.Side)>0?"защита от захвата":"ответ в стороне"):
                        d.Task=="chase"&&side==d.Side?"выход перекрыт":
                        side==d.Side?"твой ход":"ответ робота";
                    steps.Add($"{i+1}. {(side==1?"Красные":"Синие")} • {action}");
                }
                view.Show(b,frame>0);
                status.Text=$"{verdict}  ·  {frame}/{moves.Count}";
                detail.Text=frame==0?d.Detail:string.Join("\n",steps.TakeLast(3));
                if(declined)caption.Text="Ты подготовил приём. Робот не пошёл на него. Это не ошибка.";
                if(frame==moves.Count&&(show||study)&&!running){
                    line="v14."+spec.Key+".success.01";
                    caption.Text=Sound.Index[line].Text;
                }
                if(done)caption.Foreground=C(Green);
                if(d.Task=="trade"&&frame>0)detail.Text=$"Два хода с лучшим ответом\nРазница {d.Balance(d.Start,moves[0])}, другой вариант {d.Balance(d.Start,d.Other)}.";
            }
            Seek(frame);
            Button? auto=null;
            void Stop(){generation++;running=false;auto!.Content="▶ Повтор";}
            async void Run(){
                if(running){Stop();Sound.Pause();return;}
                if(Sound.Paused)Sound.Pause();
                if(frame==moves.Count){
                    Seek(0);Say(Rotation.Pick("review"),true,true);
                }
                running=true;auto!.Content="Пауза";int k=++generation;
                while(frame<moves.Count){
                    do{
                        await Task.Delay(F.Calm?350:750);
                        if(ct.IsCancellationRequested||k!=generation)return;
                    }while(frame==0&&Sound.Speaking&&!Sound.Paused);
                    if(ct.IsCancellationRequested||k!=generation)return;
                    Seek(frame+1);
                }
                Stop();Seek(frame);
                if((study||show||done)&&!ct.IsCancellationRequested)
                    Say("v14."+spec.Key+".success.01",true,!study,true);
            }
            Btn("До",976,611,76,51,()=>{Stop();Seek(0);});
            Btn("‹",1058,611,58,51,()=>{Stop();Seek(frame-1);});
            auto=Btn("▶ Повтор",1122,611,164,51,Run,size:19);
            Btn("›",1292,611,78,51,()=>{Stop();Seek(frame+1);});
            if(study||show||miss||declined){
                MainBtn(study?"Попробовать самому":declined?"Другая позиция":"Ещё раз",982,687,383,()=>{
                    if(declined)Next();else Reset(study||show);
                });
                if(study)Btn("Пропустить показ",971,812,413,54,()=>Reset(true));
                else if(show)Btn("Следующая позиция",974,812,406,54,Next);
                else Btn("Показать решение",974,812,406,54,Reveal);
            }else{
                MainBtn(series.Error!=null?"К ошибкам":series.Paired?"Вернуться к серии":"Следующая позиция",982,687,383,Next);
                Btn("Ещё раз",965,809,149,58,()=>BeginSeries(new([spec],series.Level,false){Paired=true,Return=series.Paired?series.Return:series}));
                if(!series.Paired)Btn(spec.Topic.Goal(!spec.Reverse),1124,809,282,58,()=>{
                    var other=spec with{Reverse=!spec.Reverse,Seed=(spec.Seed+5)%20};
                    BeginSeries(new([other],series.Level,false){Paired=true,Return=series});
                },size:17);
            }
            if(study||show)Run();
            return;
        }
        if(moves.Count!=0){
            line=d.Task=="chase"?"v14."+spec.Key+".hint.01":"v14."+spec.Key+".goal.01";
            detail.Text=d.Task=="chase"?"Следи за цепочкой. Есть ли уже захват?":"Теперь заверши захват.";
        }
        Say(line,fresh&&moves.Count==0,false,true);
        if(series.Paired&&series.Return?.Queue[series.Return.Scores.Count].Reverse!=spec.Reverse)
            detail.Text="Другая роль. "+d.Detail;
        status.Text="Твой ход";
        bool locked=false;
        int hints=0;
        var hint=MainBtn("Дай подсказку",983,612,384,async()=>{
            if(locked)return;
            if(!await Change((s,p)=>Coach.Help(p,s,d,1)))return;
            Say("v14."+spec.Key+".hint.01",Me.Audio.Hints,true);
            if(++hints>=2){
                try{
                    var q=await Task.Run(()=>d.Suggest(board,ct),ct);
                    if(!ct.IsCancellationRequested){view.Region=q;view.InvalidateVisual();}
                }catch(OperationCanceledException){}
            }
        });
        var reveal=Btn("Показать решение",983,692,384,60,Reveal);
        Btn("К приёмам",981,812,385,54,Topics);
        async void Turn(P? move){
            if(locked||ct.IsCancellationRequested)return;
            locked=true;view.Locked=true;hint.IsEnabled=reveal.IsEnabled=false;Sound.Stop();
            try{
                var result=Outcome.Continue;
                if(move is P p){
                    var next=board.Copy();if(!next.Play(p))return;
                    result=await Task.Run(()=>d.Judge(board,p,ct),ct);
                    if(!await Change((s,owner)=>{
                        s.Moves.Add(p);s.State=result==Outcome.Success?"done":result==Outcome.Miss?"wrong":"reply";
                        if(result==Outcome.Miss)s.Wrong=true;
                        if(result is Outcome.Success or Outcome.Miss)Coach.Record(owner,s,d,result==Outcome.Success);
                        if(result==Outcome.Success){
                            if(s.Error!=null)owner.Mistakes.RemoveAll(x=>x.Attempt==s.Error);
                            if(!s.Paired){
                                owner.Mastery[spec.Key]=Math.Max(owner.Mastery.GetValueOrDefault(spec.Key),3-s.Help);
                                owner.Episodes[s.Id+"/"+index]=s.Moves.ToList();
                            }
                        }
                    }))return;
                    Pencil(board,next,false,ct);board=next;view.Show(board);view.Region=null;
                    if(result==Outcome.Success){
                        await Task.Delay(view.Animating?550:140,ct);Episode(true);return;
                    }
                }else result=series.State=="wrong"?Outcome.Miss:Outcome.Continue;
                status.Text="Ход робота";
                var nextBoard=board.Copy();
                var reply=await Task.Run(()=>rival.Choose(nextBoard,spec.Seed*100+nextBoard.Moves.Count,ct),ct);
                if(reply is P q)nextBoard.Play(q);
                if(result!=Outcome.Miss)result=await Task.Run(()=>d.AfterReply(nextBoard,ct),ct);
                await Task.Delay(F.Calm?80:390,ct);
                if(!await Change((s,owner)=>{
                    s.Moves=nextBoard.Moves.ToList();
                    s.State=result==Outcome.Miss?"miss":result==Outcome.Declined?"declined":"play";
                    if(result==Outcome.Miss){
                        s.Attempts++;
                        if(s.Error==null&&!s.Paired&&!owner.Mistakes.Any(m=>m.Position==spec))
                            owner.Mistakes.Add(new(spec,s.Id+"/"+index+"/"+s.Attempts,s.Moves.ToList()));
                    }
                }))return;
                Pencil(board,nextBoard,true,ct);view.Show(nextBoard);
                await Task.Delay(view.Animating?550:120,ct);Episode(true);
            }catch(OperationCanceledException){}
            finally{
                if(!ct.IsCancellationRequested){locked=view.Locked=false;hint.IsEnabled=reveal.IsEnabled=true;}
            }
        }
        view.Click=p=>Turn(p);
        if(board.Turn!=d.Side)Turn(null);
    }
    void Summary(Series s){
        Page("Тренировка / Результат",Topics,"К выбору",true);
        Card(239,166,962,618);
        Face(8,618,182,188);
        Label("Серия завершена",270,366,900,77,39,Green,true);
        Label(s.Queue[0].Topic.Goal(s.Queue[0].Reverse),276,420,890,35,19,Muted,true);
        string[] labels=["Сразу без помощи","С подсказкой","С показом","Робот уклонился"];
        Label("После исправления   "+s.Scores.Count(n=>n==4),280,552,880,36,19,Muted,true);
        for(int i=0;i<4;i++)Label(labels[i]+"   "+s.Scores.Count(n=>n==i),265+i%2*450,455+i/2*48,450,49,24,Ink,true);
        var hard=s.Queue.Where((q,i)=>s.Scores[i]!=0||Me.Mistakes.Any(m=>m.Position==q)).ToArray();
        if(hard.Length>0)Btn("Повторить трудные позиции",400,590,640,60,()=>BeginSeries(new(hard,s.Level,false){Coached=s.Coached,Return=s.Return}));
        MainBtn(s.Coached?"Мои навыки":"К приёмам",400,677,640,async()=>{if(await Save(f=>f.Who(Me.Id).Training=s.Return)){if(s.Coached)Skills();else Topics();}});
        Speak(Rotation.Pick("series"),important:true);
    }
}
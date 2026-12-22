namespace Tochki;
public partial class Shell
{
    async void Compare(Match match,int origin){
        if(!match.Done)return;
        void Back()=>Replay(match.Id,origin);
        Page("Разбор / Выбор хода",Back,"К партии");
        var ct=life.Token;
        var title=Label("Соня проверяет ответы…",52,102,920,85,38);
        Label(match.BlueLabel(),946,115,425,66,21,Blue,true);
        try{
            using var timeout=CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(6000);
            var pair=await Task.Run(()=>{
                var token=timeout.Token;
                var order=Enumerable.Range(0,match.Moves.Count)
                    .Where(i=>match.Side(1+i%2).Id==Me.Id)
                    .OrderBy(i=>i==origin?0:1).ThenByDescending(i=>i);
                foreach(int i in order){
                    token.ThrowIfCancellationRequested();
                    var b=match.Replay(i,token);
                    if(Tactics.Win(b,b.Turn,token)==null&&Tactics.Win(b,3-b.Turn,token)==null)continue;
                    if(Strategy.Compare(b,match.Moves[i],token) is {} lines)
                        return (b,lines.Actual,lines.Other);
                }
                return default;
            },timeout.Token);
            if(ct.IsCancellationRequested)return;
            var (start,a,other)=pair;
            if(start==null){title.Text="Не нашлось ходов с явной разницей";return;}
            int side=start.Turn;
            string ActionText(Line line){
                var d=start.Copy();d.Play(line.Move);
                int gain=d.Score(side)-start.Score(side);
                return gain>0?"Захват +"+gain:"Ход "+line.Move;
            }
            title.Text=$"Ход {start.Moves.Count+1}  •  Сравним два варианта";
            Card(50,205,863,603);
            var view=Put(new Paper(start,863,603){Options=(a.Move,other.Move)},50,205,863,603);
            view.Fit();
            Card(945,205,450,643);
            Face(8,968,220,104);
            Label(side==1?"Играем за красных":"Играем за синих",1080,225,298,55,24,side==1?Red:Blue);
            Label("С учётом ответа соперника",1080,275,296,49,18,Muted);
            var note=Label("",966,646,403,90,19,Muted,true,wrap:true);
            int step=0;
            Line selected=a;
            void Seek(int n){
                view.Click=null;
                step=Math.Clamp(n,0,selected.Reply==null?1:2);
                var b=start.Copy();
                if(step>=1)b.Play(selected.Move);
                if(step>=2)b.Play(selected.Reply!.Value);
                view.Options=step==0?(a.Move,other.Move):null;
                view.Show(b,false);
                note.Text=step==0?"Считаем твои очки минус очки соперника после его ответа.":
                    (step==1?"Выбранный ход":"Возможный ответ")+$"  •  {b.Moves[^1]}\nКрасные {b.Score(1)}   Синие {b.Score(2)}";
            }
            foreach(var line in new[]{a,other}){
                bool actual=line==a;
                int y=actual?338:492;
                var color=actual?Blue:Green;
                Box(968,y,403,139,actual?"#E8F0FB":"#E0F7EF",17);
                string name=actual?"А  •  В партии":"Б  •  Другой ход";
                Label(name+"   •   "+ActionText(line),989,y+7,370,44,19,color);
                Label("Возможный ответ  "+(line.Reply?.ToString()??"нет"),989,y+52,370,37,18);
                Label($"Изменение разницы  {line.Delta:+0;-0;0}",989,y+89,370,38,19,color);
                Tap(name,968,y,403,139,()=>{selected=line;Seek(1);});
            }
            Btn("До",52,820,142,56,()=>Seek(0));
            Btn("‹",206,820,78,56,()=>Seek(step-1));
            Btn("›",296,820,78,56,()=>Seek(step+1));
            Btn("Показать ответ",388,820,284,56,()=>Seek(2));
            Btn("Повторить фразу",682,820,230,56,()=>Speak("compare",true),size:19);
            MainBtn("Попробовать самому",972,755,396,()=>{
                Seek(0);view.Options=null;view.InvalidateVisual();
                note.Text="Поставь точку. Проверим ответ.";
                view.Click=async p=>{
                    view.Click=null;
                    Line line;
                    using var retry=CancellationTokenSource.CreateLinkedTokenSource(ct);
                    retry.CancelAfter(2200);
                    try{line=await Task.Run(()=>Strategy.Evaluate(start,p,retry.Token),retry.Token);}
                    catch(OperationCanceledException){if(!ct.IsCancellationRequested)note.Text="Не успели проверить ответы.";return;}
                    if(ct.IsCancellationRequested)return;
                    selected=line;Seek(2);
                    note.Text+=$"   •   Разница изменилась на {line.Delta:+0;-0;0}";
                };
            });
            Seek(0);Speak("compare",important:true);
        }catch(OperationCanceledException){if(!ct.IsCancellationRequested)title.Text="Не успели проверить все ответы";}
    }
}

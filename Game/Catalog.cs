namespace Tochki;
public partial class Shell
{
    Rival SelectedRival=>Rival.Resolve(2,Me.TrainingId??0)??Rival.All[2];
    void Tabs(int current){
        Box(757,113,623,73,"#DFEAF6");
        Action[] pages=[Training,Topics,()=>Errors(),()=>Skills()];
        for(int i=0;i<4;i++)
            Btn(new[]{"Партия","Приёмы","Мои ошибки","Мои навыки"}[i],764+i*152,120,151,59,pages[i],current==i?White:"#DFEAF6",current==i?Blue:Muted,19);
    }
    int selectedTopic=2, seriesSize=5,mode=1,field;
    bool reverse;
    string? optionsOwner;
    void Topics(){
        if(optionsOwner!=Me.Id){selectedTopic=2;mode=1;seriesSize=5;reverse=false;optionsOwner=Me.Id;}
        Page("Тренировка / Приёмы",Menu,"В меню",true);
        Tabs(1);Label("Что потренируем?",60,109,730,76,41);
        int page=selectedTopic/6;
        foreach(int j in Enumerable.Range(0,6)){
            int i=6*page+j;
            if(i>=Topic.All.Length)break;
            int x=60+j%3*295,y=213+j/3*285;
            var t=Topic.All[i];
            Card(x,y,273,261,White,i==selectedTopic?Blue:null);
            var d=new Setup(t.Id,reverse,0).Build();
            var paper=Put(new Paper(d.Start,194,145){IsHitTestVisible=false,Focusable=false},x+39,y+14,194,145);
            paper.Preview(d.Sample,t.Id is "fronts" or "trade" or "sacrifice" or "counter"?10:26);
            Label(t.Name,x+5,y+161,263,48,23,i==selectedTopic?Blue:Ink,true);
            Label(t.Goal(reverse),x+6,y+206,261,48,17,Muted,true,wrap:true);
            if(i==selectedTopic)Label("✓",x+228,y+8,40,44,28,Blue,true);
            Tap(t.Name,x,y,273,261,()=>{selectedTopic=i;Topics();});
        }
        Btn("‹",60,792,81,63,()=>{selectedTopic-=6;Topics();}).IsEnabled=page>0;
        Label($"{page+1} из 3",146,790,131,64,22,Muted,true);
        Btn("›",282,792,81,63,()=>{selectedTopic=(page+1)*6;Topics();}).IsEnabled=page<2;
        if(Me.Training is {} active){
            var pending=active.Queue[Math.Min(active.Scores.Count,active.Queue.Length-1)];
            Btn(active.Scores.Count==active.Queue.Length?"Итоги серии":"Продолжить • "+pending.Topic.Name,391,792,529,63,ResumeSeries);
        }
        Card(964,213,416,642);
        Face(1,981,224,105);
        Label(SelectedRival.Title,1095,230,263,49,23);
        Btn("Сменить соперника",1090,278,266,45,Training,White,Blue,19);
        Box(995,341,353,2,"#CBDBED",0);
        var topic=Topic.All[selectedTopic];
        Label(topic.Name,991,348,364,55,28);
        Label(new Setup(topic.Id,reverse,0).Build().Detail,991,399,367,85,20,Muted,wrap:true);
        void Choice(string name,string value,int row,Action action){
            int y=491+row*65;Label(name,991,y,135,54,19,Muted);
            Btn(value+"  ›",1117,y,237,54,action,White,Blue,20);
        }
        Btn("Сменить • "+topic.Goal(!reverse),979,491,387,54,()=>{reverse=!reverse;Topics();},Pale,Blue,17);
        Choice("Режим",new[]{"Изучение","Отработка","Свободный бой"}[mode],1,()=>{mode=(mode+1)%3;Topics();});
        (int w,int h)[] sizes=[(16,12),(32,24),(59,42),(80,60),(200,200)];
        var size=sizes[field];
        if(mode!=2)Choice("Серия",seriesSize+(seriesSize==3?" позиции":" позиций"),2,()=>{seriesSize=seriesSize==5?10:seriesSize==10?3:5;Topics();});
        else Choice("Поле",$"{size.w} × {size.h}",2,()=>{field=(field+1)%sizes.Length;Topics();});
        Choice("Голос",AudioOptions.Names[Me.Audio.Mode],3,()=>AudioPanel(Topics));
        MainBtn(mode==2?"Начать бой":"Начать серию  →",990,771,365,()=>{
            if(mode==2)StartGame(size.w,size.h,SelectedRival.Id,rival:SelectedRival,theme:topic.Id+(reverse?".reverse":""));
            else{
                int start=Random.Shared.Next(20);
                var queue=Enumerable.Range(0,seriesSize).Select(i=>new Setup(topic.Id,reverse,(start+i)%20)).ToArray();
                BeginSeries(new(queue,SelectedRival.Id,mode==0));
            }
        });
    }
    void Errors(int page=0){
        Page("Тренировка / Мои ошибки",Menu,"В меню",true);Tabs(2);
        Label("Мои ошибки",60,110,710,70,42);
        List<(string name,string source,Action solve)> rows=[];
        foreach(var error in Me.Mistakes){
            var s=error.Position;
            rows.Add((s.Topic.Name+"  •  "+s.Topic.Goal(s.Reverse),"Тренировка  ·  "+Coach.Stats(Me,s.Id,s.Reverse,false).Text,()=>BeginSeries(new([s],SelectedRival.Id,false){Error=error.Attempt,Return=Me.Training})));
        }
        foreach(var t in F.Tasks.Where(t=>!t.Good&&t.PlayerId==Me.Id&&!Me.Events.Contains(t.SolvedKey)&&!Me.Events.Contains("fixed/"+t.Key))){
            var m=F.Game(t.MatchId);
            rows.Add((t.Kind=="take"?"Пропущенный захват":"Можно было спасти группу",$"{m.Red.Name} и {m.BlueLabel()}   ·   ход {t.Index+1}   ·   "+Coach.Stats(Me,t.Kind=="take"?"capture":"save",false,true).Text,()=>Challenge(t)));
        }
        if(rows.Count==0){
            Card(310,250,820,460);Face(8,620,262,200);
            Label("Пока нет ошибок для повтора",336,481,768,68,31,Ink,true);
            MainBtn("К приёмам",503,593,434,Topics);return;
        }
        int i=0;
        foreach(var row in rows.Skip(page*5).Take(5)){
            int y=211+i++*116;Card(60,y,1320,104);
            Label(row.name,94,y+5,932,51,25);Label(row.source,94,y+52,930,43,20,Muted);
            Btn("Исправить",1095,y+21,244,60,row.solve);
        }
        if(page>0)Btn("Назад",62,813,220,53,()=>Errors(page-1));
        if(rows.Count>(page+1)*5)Btn("Дальше",1110,813,260,53,()=>Errors(page+1));
    }
}
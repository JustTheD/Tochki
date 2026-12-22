namespace Tochki;
public partial class Shell
{
    readonly Dictionary<string,Rotation> rotations=[];
    Rotation Rotation=>rotations.TryGetValue(Me.Id,out var r)?r:rotations[Me.Id]=new();
    int channel;
    void StopEffects(){foreach(var f in vm.Fx)f.Stop();}
    void PlayEffect(string name,AudioOptions? settings=null){
        var a=settings??Me.Audio;
        if(a.Effects&&a.Level>0)vm.Fx[channel++%vm.Fx.Length].Play(name,a.Level*(Sound.Speaking?.22:1));
    }
    async void Pencil(Board before,Board after,bool robot,CancellationToken ct){
        PlayEffect(robot?"bot":"pen");
        foreach(var zone in after.Zones.Except(before.Zones)){
            await Task.Delay(70);if(ct.IsCancellationRequested)return;
            PlayEffect("line");
            await Task.Delay(300);if(ct.IsCancellationRequested)return;
            PlayEffect("shade");
        }
    }
    void Speak(string id,bool request=false,bool important=false,bool praise=false){
        var a=Me.Audio;
        if(!Sound.Index.TryGetValue(id,out var clip))return;
        Sound.Play(id,F.Volume*a.Volume(clip.Speaker=="aidar",request,important,praise));
    }
    void AudioPanel(Action back,Rival? current=null){
        var a=Me.Audio;
        Page("Тренировка / Звук",async()=>{
            if(Me.Audio==a||await Save(f=>f.Who(Me.Id).Audio=a))back();
        },"Назад",true);
        Label("Как часто говорить?",60,105,920,78,42);
        async void Apply(AudioOptions change){
            Sound.Stop();StopEffects();
            if(await Save(f=>f.Who(Me.Id).Audio=change with{Speech=a.Speech,Level=a.Level}))AudioPanel(back,current);
        }
        for(int i=0;i<4;i++){
            int n=i,x=60+335*i;
            Card(x,200,315,112,White,a.Mode==i?Blue:null);
            Label(AudioOptions.Names[i],x,209,315,49,26,a.Mode==i?Blue:Ink,true);
            Label(new[]{"Без голосов","Важные моменты","Объяснения по ходу","Только по кнопке"}[i],x,257,315,40,18,Muted,true);
            Tap(AudioOptions.Names[i],x,200,315,112,()=>Apply(a with{Mode=n}));
        }
        Card(60,346,745,504);Card(835,346,545,504);
        var opponent=current??SelectedRival;
        bool can=Me.Warn(opponent);
        void Toggle(int i,string title,bool value,AudioOptions change){
            int y=349+i*49;
            Label(title,94,y,554,52,22);
            var button=Btn(value?"Вкл":"Выкл",660,y+5,108,43,()=>Apply(change),value?Blue:Pale,value?White:Muted,19);
            AutomationProperties.SetName(button,title);
            
        }
        Toggle(0,"Сова Соня",a.Sonya,a with{Sonya=!a.Sonya});
        Toggle(1,"Голос робота",a.Robot,a with{Robot=!a.Robot});
        Toggle(2,"Голос предупреждений",a.Alerts,a with{Alerts=!a.Alerts});
        Toggle(3,"Подсказки Сони",a.Hints,a with{Hints=!a.Hints});
        Toggle(4,"Похвала после ходов",a.Praise,a with{Praise=!a.Praise});
        Toggle(5,"Звуковые эффекты",a.Effects,a with{Effects=!a.Effects});
        async void Warning(){
            Sound.Stop();
            if(await Save(f=>{var p=f.Who(Me.Id);p.Warnings[opponent.Id]=!can;p.Audio=a;}))AudioPanel(back,current);
        }
        Label($"Предупреждать об угрозе  •  уровень {opponent.Number}",94,644,555,52,21);
        var warn=Btn(can?"Вкл":"Выкл",660,648,108,43,Warning,can?Blue:Pale,can?White:Muted,19);
        AutomationProperties.SetName(warn,"Предупреждать об угрозе");
        string reason=a.Mode==0?"Тишина":!a.Robot?"Голос робота выключен":!a.Alerts?"Голос предупреждений выключен":
            a.Mode==3?"По запросу • нажми ↻":a.Speech*F.Volume==0?"Громкость речи на нуле":"Голос включён";
        Label((can?"Подсказка на поле включена":"Угрозы выключены")+"  •  "+reason,94,692,688,36,17,Muted);
        if(!can&&a.Alerts)Btn($"Включить предупреждения для уровня {opponent.Number}",94,730,674,43,Warning,size:18);
        Btn("Отключить всё",94,783,674,49,()=>Apply(a with{Mode=0,Effects=false}));
        bool robot=true;
        var portrait=Put(new Image{Source=portraits[1]},859,354,108,106);
        var who=Btn("Робот   ⇄",986,372,355,61,()=>{},White,Blue,26);
        Box(863,467,490,122,Pale);
        var line=Label("",885,472,449,110,21,Ink,wrap:true);
        string key="";
        void Example(bool play){
            who.Content=robot?"Робот   ⇄":"Сова Соня   ⇄";
            portrait.Source=portraits[robot?1:8];
            key=Rotation.Pick(robot?"threat.single":"success");
            line.Text=Sound.Index[key].Text;
            if(play)Speak(key,true);
        }
        AutomationProperties.SetName(who,"Сменить голос");who.Click+=(_,_)=>{robot=!robot;Example(true);};
        Example(false);
        Btn("Послушать другой вариант",863,600,490,54,()=>Example(true));
        void Volume(string title,int y,double v,bool speech){
            Label(title,867,y,136,54,20);
            var s=Put(new Slider{Minimum=0,Maximum=1,Value=v,TickFrequency=.05,IsSnapToTickEnabled=true,VerticalContentAlignment=VerticalAlignment.Center},1010,y+14,266,38);
            AutomationProperties.SetName(s,title);
            var pc=Label(v.ToString("P0"),1280,y,82,54,18,Muted,true);
            int version=0;var token=life.Token;
            s.ValueChanged+=async(_,e)=>{
                int k=++version;pc.Text=s.Value.ToString("P0");
                a=speech?a with{Speech=s.Value}:a with{Level=s.Value};
                await Task.Delay(180);if(token.IsCancellationRequested||k!=version)return;
                if(await Save(f=>f.Who(Me.Id).Audio=a)){
                    if(speech)Speak(key,true);else PlayEffect("pen");
                }
            };
        }
        Volume("Речь",665,a.Speech,true);Volume("Эффекты",725,a.Level,false);
        string[] ids=["pen","bot","line","shade","alert","win","star","cup"];
        string[] labels=["Точка игрока","Точка робота","Линия","Штриховка","Угроза","Приём","Звезда","Кубок"];
        int sample=0;
        var listen=Btn("▶  Точка игрока",865,784,480,49,()=>{},Pale,Blue,19);
        AutomationProperties.SetName(listen,"Пример эффекта");
        listen.Click+=(_,_)=>{
            PlayEffect(ids[sample],a);
            sample=(sample+1)%ids.Length;
            listen.Content="▶  "+labels[sample];
        };
    }
}
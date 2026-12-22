using Dots;
using Tochki;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Text.Json;
partial class Run
{
    internal static void SeedCoach(Family f){
        f.People.Add(new("a","Искра",2));f.People.Add(new("b","Лотос",4));
        var m=f.New("a","bot",12,8,rival:Rival.All[7]);m.Strategic=true;
        var b=m.Replay();
        using var doc=JsonDocument.Parse(File.ReadAllText("Tochki_160/trade.json"));
        foreach(var p in doc.RootElement.GetProperty("moves").EnumerateArray().Append(doc.RootElement.GetProperty("cases")[0].GetProperty("move"))){
            Check(b.Play(new(p[0].GetInt32(),p[1].GetInt32())),"trade");f.Commit(m,b);
        }
        f.Commit(m,b,true);
    }
    static async Task CoachWindow(){
        var store=new Store(file("data"));var f=store.Load();
        store.Change(f,x=>{
            SeedCoach(x);
            foreach(var t in Topic.All)
            for(int i=0;i<10;i++){
                var setup=new Setup(t.Id,false,i);
                var d=setup.Build();
                Coach.Record(x.Who("a"),new([setup],108,false){Help=i%4==0?1:0,Moves=d.Demo()},d,true);
            }
        });
        window=new Shell{WindowStyle=WindowStyle.None};window.Show();
        await Press("Искра");await Press("Продолжить  →");await Press("Тренировка");await Press("8 · Средний");
        await Press("Выбрать стратегию");await Shot("Strategy");
        await Press("Звук");await Press("Голос предупреждений");await Press("Голос предупреждений");
        await Press("Включить предупреждения для уровня 8");await Press("Назад");
        Check(Find<CheckBox>().Single().IsChecked==true,"warning");
        await Press("Мои навыки");await Shot("Skills");await Press("Ещё 6 приёмов  ›");
        await Press("Ловушка");await Shot("SkillDetails");await Press("Обойти ловушку");
        await Press("Все приёмы");await Press("Разбор партий");await Press("Искра  1 : 0  8 · Средний / Стратегия");
        await Until(()=>Button("★ 13  •  Искра")!=null,"review");await Press("Сравнить ходы");
        await Until(()=>Button("Попробовать самому")!=null,"comparison");await Shot("Compare");
        await Press("К партии");await Press("В меню");await Press("Тренировка");await Press("10 · Старший");
        await Press("Выбрать стратегию");await Press("Начать тренировку");await Move(new(8,6));await Press("В меню");
        await Press("Профили");await Press("Искра");await Press("Лотос");await Press("Продолжить  →");
        await Task.Delay(2300);Check(store.Load().Games[0].Moves.Count==1,"late move");
        window.Close();Console.WriteLine("Skills, warning, comparison, cancellation OK");
    }
}

using Dots;
using Tochki;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.IO;
using Microsoft.Data.Sqlite;
using System.Security.Cryptography;

partial class Run
{
    static async Task Drills(){
        var store=new Store(file("data"));
        var data=store.Load();
        store.Change(data,f=>{
            f.People.Add(new("a","Северный-Ветерок",0));
            f.People.Add(new("b","Кедр",1));
        });
        window=new Shell{WindowStyle=WindowStyle.None};window.Show();
        Console.WriteLine("DPI "+VisualTreeHelper.GetDpi(window).PixelsPerInchX);
        await Press("Северный-Ветерок");await Press("Продолжить  →");await Press("Тренировка");await Press("Приёмы");
        await Shot("01-Practice");
        foreach(var t in Topic.All){
            if(Button(t.Name)==null)await Press("›");
            await Press(t.Name);
        }
        await Press("‹");await Press("‹");await Press("Вилка");
        await Press("Сменить • Сорвать вилку");await Press("Сменить • Создать вилку");await Press("5 позиций  ›");
        await Press("10 позиций  ›");await Press("3 позиции  ›");
        await Press("Отработка  ›");await Press("16 × 12  ›");await Press("Свободный бой  ›");await Press("Изучение  ›");
        await Press("Сменить соперника");await Press("8 · Средний");await Press("Приёмы");
        await Press("По делу  ›");await Shot("04-Voice");
        await Press("Послушать другой вариант");await Press("Сменить голос");await Press("С тренером");await Press("Назад");
        await Press("Начать серию  →");await Until(()=>Button("Дай подсказку")!=null,"series");
        await Move(new(0,0));await Press("Ещё раз");await Press("К выбору");await Press("Мои ошибки");
        await Shot("05-Errors");await Press("Исправить");
        await Until(()=>Button("Дай подсказку")!=null,"error");
        var d=store.Load().Who("a").Training!.Queue[0].Build();
        await Move(d.Sample);await Until(()=>BoardView.B.Moves.Count==2&&!BoardView.Locked,"reply");
        await Move(d.Suggest(BoardView.B));await Press("К ошибкам");await Until(()=>Has("Пока нет ошибок для повтора"),"empty");
        Check(store.Load().Who("b").Mistakes.Count==0,"profile");
        await Press("К приёмам");
        window.Close();
        var user=store.Load();
        store.Change(user,f=>f.Who("a").Training=new([new("fork",false,0)],108,false));
        window=new Shell{WindowStyle=WindowStyle.None};window.Show();
        await Press("Северный-Ветерок");await Press("Продолжить  →");await Press("Тренировка");
        await Press("Приёмы");await Press("Продолжить • Вилка");
        Check(BoardView.Mark==null&&BoardView.Region==null,"spoiler");
        await Shot("02-Fork");await Press("Дай подсказку");await Press("Дай подсказку");
        await Until(()=>BoardView.Region!=null,"hint");
        await Move(new(6,4));await Until(()=>BoardView.B.Moves.Count==2&&!BoardView.Locked,"reply");
        await Move(Tactics.Win(BoardView.B,1)!.Value);await Until(()=>Button("Сорвать вилку")!=null,"review");
        await Shot("03-Replay");await Press("До");await Press("›");Check(BoardView.B.Moves.Count==1,"step");
        await Press("Сорвать вилку");
        var other=store.Load().Who("a").Training!.Queue[0].Build();
        Check(other.Spec.Reverse&&other.Side==2,"paired");
        await Move(other.Sample);await Press("Вернуться к серии");await Press("Следующая позиция");
        await Until(()=>Has("Серия завершена"),"summary");
        Check(store.Load().Who("a").Training!.Scores.SequenceEqual([1]),"no double credit");
        await Press("К приёмам");await Press("Отработка  ›");await Press("Свободный бой  ›");
        await Press("Начать серию  →");await Press("▶ Повтор");await Press("▶ Повтор");await Press("Пропустить показ");
        await Until(()=>Button("Дай подсказку")!=null,"study");
        var lesson=store.Load().Who("a").Training!.Queue[0].Build();
        await Move(lesson.Sample);
        await Until(()=>BoardView.B.Moves.Count==1||BoardView.B.Moves.Count==2,"first move");
        await Press("К выбору");await Task.Delay(750);
        var saved=store.Load().Who("a").Training!;
        Check(saved.Moves.Count==1,"late bot");
        window.Close();window=new Shell();window.Show();
        await Press("Северный-Ветерок");await Press("Продолжить  →");await Press("Тренировка");await Press("Приёмы");
        await Press("Продолжить • Вилка");await Until(()=>BoardView.B.Moves.Count==2&&!BoardView.Locked,"resume");
        Check(BoardView.B.Moves[0]==lesson.Sample,"restored");
        await Move(lesson.Suggest(BoardView.B));await Press("Следующая позиция");
        Check(store.Load().Who("a").Training!.Scores.SequenceEqual([2]),"study award");
        await Press("К выбору");
        if(Button("Изучение  ›")==null){await Press("Отработка  ›");await Press("Свободный бой  ›");}
        await Press("Изучение  ›");await Press("Отработка  ›");await Press("Начать бой");
        await Move(new(8,6));await Until(()=>BoardView.B.Moves.Count==2,"free");await Press("В меню");
        Check(store.Load().Games[0].Theme=="fork","theme");
        window.Close();
        var before=store.Load();
        store.Change(before,f=>{
            var g=f.New("a","bot",16,12,rival:Rival.All[0]);g.Theme="capture";
            var b=g.Replay();
            foreach(var p in new P[]{new(6,6),new(7,6),new(7,5),new(10,6),new(8,6),new(10,7)}){
                b.Play(p);f.Commit(g,b);
            }
        });
        window=new Shell();window.Show();
        await Press("Северный-Ветерок");await Press("Продолжить  →");await Press("Тренировка");
        await Press("Продолжить • 1 · Начальный");await Move(new(7,7));await Until(()=>Has("Ход 9"),"thematic capture");
        Check(BoardView.B.Score(1)==1&&store.Load().Who("a").Total==0,"capture in free duel");
        window.Close();Console.WriteLine("Cards, errors, fork, paired, study, free OK");
    }
    static void Synthetic(){
        var path=file("fixture");var store=new Store(path);
        var data=store.Load();
        store.Change(data,f=>{
            var a=new Player("a","Искра",2);f.People.Add(a);f.People.Add(new("b","Лотос",0));
            a.Stars["move"]=3;
            var m=f.New("a","b",16,12);var b=m.Replay();
            foreach(var p in new P[]{new(6,6),new(7,6),new(7,5),new(10,6),new(8,6),new(10,7),new(4,4),new(11,7),new(7,7)}){
                b.Play(p);f.Commit(m,b);
            }
            f.Commit(m,b,true);f.Remember(Review.Find(m,default));
            f.New("a","bot",16,12,rival:Rival.All[0]);
        });
        var db=Path.Combine(path,"family.sqlite");
        using(var sql=new SqliteConnection("Pooling=false;Data Source="+db)){
            sql.Open();using var cmd=sql.CreateCommand();
            cmd.CommandText="pragma user_version=2";cmd.ExecuteNonQuery();
            foreach(var field in new[]{"Audio","Training","Mistakes","Mastery","Episodes","Theme","AlertKey"}){
                cmd.CommandText=$"UPDATE library SET json=json_remove(json,'$.People[0].{field}','$.People[1].{field}','$.Games[0].{field}','$.Games[1].{field}')";
                cmd.ExecuteNonQuery();
            }
        }
        string Hash()=>Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(db)));
        Console.WriteLine("Synthetic before "+Hash());
        External.Test(temp,source:db);
        Console.WriteLine("Synthetic after "+Hash());
        Check(Directory.GetFiles(file("data"),"*.bak").Length==1,"backup");
    }
}
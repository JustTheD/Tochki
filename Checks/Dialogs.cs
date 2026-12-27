using Dots;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Tochki;

partial class Run
{
    static async Task Dialogs()
    {
        var db = new Store(file("data"));
        var family = db.Change(db.Load(), f =>
        {
            f.People.Add(new("a","Огонёк",2));
            f.People.Add(new("b","Дракон",6));
            var m = f.New("a","b",16,12);
            var b = m.Replay();
            foreach (var p in new P[] {new(7,6),new(6,6),new(5,6),new(7,5),new(10,6),new(8,6),new(4,4),new(7,7)})
            {
                Check(b.Play(p),"seed"); f.Commit(m,b);
            }
        });
        async Task OpenMatch(int move)
        {
            window = new Shell(); window.Show();
            await Press("Огонёк"); await Press("Дракон"); await Press("Играть вдвоём  →");
            await Press("Продолжить • ход " + move);
            await Until(()=>Button("Завершить партию")!=null,"game");
        }
        async Task Escape()
        {
            var target=(UIElement)Keyboard.FocusedElement;
            target.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(target),
                Environment.TickCount,Key.Escape){RoutedEvent=Keyboard.PreviewKeyDownEvent});
            await Until(()=>Button("В меню")!=null,"Escape");
        }
        await OpenMatch(9);
        await Press("Завершить партию");
        Check(!BoardView.IsEnabled && Button("В меню")==null,"modal");
        await Shot("ConfirmEnd");
        await Press("Завершить"); await Escape();
        Check(!db.Load().Games[0].Done && BoardView.IsEnabled,"second refused");
        await Press("Завершить партию"); await Press("Завершить"); await Press("Завершить");
        await Until(()=>Button("К полю")!=null,"result");
        Check(Has("Победитель") && db.Load().Games[0].B==1,"blue winner");
        if(SystemParameters.ClientAreaAnimation) Check(Find<Canvas>().Any(c=>c.RenderTransform is RotateTransform {HasAnimatedProperties:true}),"cup motion");
        await Task.Delay(1100); await Shot("Winner"); await Press("К полю");
        Check(BoardView.Click==null && Button("Реванш")!=null,"finished board");
        window.Close();
        family=db.Change(db.Load(), f=>{
            f.Calm=true;
            var m=f.New("a","b",4,4);
            var b=m.Replay();
            while(b.Free>1)
            {
                Check(b.Play(b.LegalMoves().First()),"seed full"); f.Commit(m,b);
            }
        });
        var pending=family.Games[0];
        await OpenMatch(pending.Moves.Count+1);
        await Move(pending.Replay().LegalMoves().Single());
        await Until(()=>Button("К полю")!=null,"auto result");
        Check(db.Load().Games[0].Done && !Find<Canvas>().Any(c=>c.RenderTransform is RotateTransform or ScaleTransform),"calm");
        await Escape(); await Press("Реванш");
        await Until(()=>Button("Завершить партию")!=null,"rematch");
        db.Change(db.Load(),f=>f.Calm=false);
        await Press("Завершить партию"); await Press("Завершить"); await Press("Завершить");
        await Until(()=>Button("Понятно")!=null,"save conflict");
        Check(Has("Изменения не сохранены") && !db.Load().Games[0].Done,"false result");
        await Press("Понятно");
        window.Close();
        db.Change(db.Load(), f =>
        {
            f.Calm=true;
            var bot=f.New("a","bot",16,12,rival:Rival.All[2]);
            var board=bot.Replay();
            foreach(var move in family.Games.Single(m=>m.W==16).Moves)
            {
                Check(board.Play(move),"bot fixture");
                f.Commit(bot,board);
            }
        });
        window=new Shell(); window.Show();
        await Press("Огонёк"); await Press("Продолжить  →"); await Press("Тренировка");
        await Press("Продолжить • 3 · Следопыт");
        await Press("Завершить партию"); await Press("Завершить");
        await Until(()=>Button("К полю")!=null,"robot result");
        Check(Find<Viewbox>().Any(v=>v.Child is TextBlock {Text:"Робот"}),"robot winner");
        Check(!Find<Canvas>().Any(c=>c.RenderTransform is RotateTransform),"static cup");
        await Shot("RobotWinner");
        window.Close();
        Console.WriteLine("Dialogs: second refusal, blue winner, trophy, full board, calm, conflict OK");
    }
}

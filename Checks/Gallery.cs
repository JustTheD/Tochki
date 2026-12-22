using Dots;
using Tochki;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

partial class Run
{
    static async Task Gallery()
    {
        var db = new Store(file("data"));
        var family = db.Load();
        db.Change(family, f => {
            f.People.Add(new("r", "Искра", 6));
            f.People.Add(new("b", "Ветер", 2));
        });
        window = new Shell { WindowStyle = WindowStyle.None, Width = 1440, Height = 900 };
        window.Show();
        await Press("Искра");
        await Press("Ветер");
        await Press("Играть вдвоём  →");
        await Press("Учебное");
        await Press("Начать партию");
        foreach (var p in new P[] {
            new(11,4), new(5,5), new(4,5), new(10,4), new(5,4), new(11,3),
            new(6,5), new(12,4), new(5,6), new(11,5),
            new(7,4), new(9,5), new(8,3), new(8,6), new(9,3), new(7,7),
            new(4,7), new(12,6), new(3,8), new(13,7),
            new(6,8), new(10,8), new(9,8), new(5,8), new(10,7), new(6,7),
            new(11,8), new(6,9), new(8,9), new(7,8), new(11,9), new(12,10)
        }) {
            await Until(() => Find<Paper>().Length == 1, "board");
            int count = BoardView.B.Moves.Count;
            await Move(p);
            await Until(() => BoardView.B.Moves.Count == count + 1, p.ToString());
        }
        async Task Frame(int i)
        {
            var bmp = new RenderTargetBitmap(1440,900,96,96,PixelFormats.Pbgra32);
            bmp.Render(panel);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(bmp));
            using var stream = File.Create(Path.Combine(root,"screens",$"capture{i:D2}.png"));
            png.Save(stream);
            await Task.Delay(32);
        }
        await Until(() => !BoardView.Animating, "ready");
        await Frame(0);
        await Move(new(10,9));
        await Until(() => BoardView.B.Moves.Count == 33, "capture");
        for(int i=1;i<=12;i++) await Frame(i);
        await Task.Delay(550);
        Check(BoardView.B.Score(1)>=2 && BoardView.B.Score(2)>=2,"captures");
        await Shot("Match");
        window.Close();
    }
}


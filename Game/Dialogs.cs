using System.Windows.Media.Animation;
using Shape = System.Windows.Shapes.Path;

namespace Tochki;

public partial class Shell
{
    // One layer above the page keeps the board and its keyboard shortcuts inactive.
    async Task<int> Dialog(double width, double height, Func<Canvas, Action<int>, Button> build)
    {
        var answer = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        void Finish(int value) => answer.TrySetResult(value);
        var previous = Keyboard.FocusedElement;
        var layer = new Canvas { Background = C("#63203654") };
        var card = Put(new Canvas(), (1440-width)/2, (900-height)/2, width, height, layer);
        Card(0, 0, width, height, parent: card);
        var focus = build(card, Finish);
        KeyboardNavigation.SetTabNavigation(layer, KeyboardNavigationMode.Cycle);
        // A double-click must not approve both seats or start a rematch.
        layer.PreviewMouseLeftButtonDown += (_, e) => { if (e.ClickCount > 1) e.Handled = true; };
        layer.PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) { e.Handled = true; Finish(0); }
            if (e.IsRepeat && e.Key is Key.Enter or Key.Space) e.Handled = true;
        };
        var below = (UIElement)host.Children[host.Children.Count-1];
        below.IsEnabled = false;
        Put(layer, 0, 0, 1440, 900, host);
        using var cancel = life.Token.Register(() => Finish(0));
        try
        {
            focus.Focus();
            if (!F.Calm && SystemParameters.ClientAreaAnimation)
            {
                layer.BeginAnimation(OpacityProperty, Fade(0,1,200));
                var scale = new ScaleTransform();
                card.RenderTransformOrigin = new(.5,.5);
                card.RenderTransform = scale;
                scale.BeginAnimation(ScaleTransform.ScaleXProperty, Fade(.94,1,200));
                scale.BeginAnimation(ScaleTransform.ScaleYProperty, Fade(.94,1,200));
            }
            return await answer.Task;
        }
        finally
        {
            host.Children.Remove(layer);
            below.IsEnabled = true;
            if (previous is UIElement { IsVisible:true, IsEnabled:true } element) element.Focus();
        }
    }

    static DoubleAnimation Fade(double from, double to, int ms) =>
        new(from,to,TimeSpan.FromMilliseconds(ms)) { EasingFunction = new QuadraticEase() };

    async Task<bool> Notice(string title, string message, string? action = null) =>
        await Dialog(740, 410, (card, close) =>
        {
            Label(title, 25, 16, 690, 70, 34, Ink, true, card);
            Put(new ScrollViewer {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap, FontSize = 23, Foreground = C(Ink) }
            }, 42, 105, 656, 185, card);
            if (action != null) Btn("Закрыть игру", 42, 316, 312, 60, () => close(0), parent:card);
            return MainBtn(action ?? "Понятно", action == null ? 214 : 386, 316, 312, () => close(1), card);
        }) == 1;

    async Task<bool> ConfirmEnd(Match game, Seat seat) =>
        await Dialog(640, 476, (card, close) =>
        {
            bool red = seat == game.Red;
            Face(seat.Face, 252, 22, 136, card, seat.Style);
            Label(red ? "Красные" : "Синие", 20, 158, 600, 40, 23, red ? Red : Blue, true, card);
            Label(seat.Name + ", завершить партию?", 25, 198, 590, 95, 34, Ink, true, card, true);
            Label($"{game.R} : {game.B}", 20, 289, 600, 52, 36, Ink, true, card);
            string hint = game.Bot >= 0 ? "Сохраним итог тренировки." :
                red ? "Затем спросим второго игрока." : "Красные уже согласились.";
            Label(hint, 20, 343, 600, 38, 21, Muted, true, card);
            Btn("Завершить", 332, 390, 276, 60, () => close(1), parent:card);
            return MainBtn("Играть дальше", 32, 390, 276, () => close(0), card);
        }) == 1;

    async void ResultDialog(Match game, Action rematch, Action review)
    {
        var token = life.Token;
        int choice = await Dialog(640, 580, (card, close) =>
        {
            if (game.R == game.B)
            {
                Label("Ничья", 20, 28, 600, 84, 52, Ink, true, card);
                foreach (int side in new[] {1,2})
                {
                    var seat = game.Side(side);
                    int x = side == 1 ? 20 : 320;
                    Face(seat.Face, x+66, 119, 168, card, seat.Style);
                    Label(seat.Name, x, 295, 300, 58, seat.Name.Length > 12 ? 22 : 28, side==1 ? Red : Blue, true, card);
                }
            }
            else
            {
                var winner = game.Side(game.R > game.B ? 1 : 2);
                Box(211, 24, 218, 218, "#FFBE29", 109, parent:card);
                Face(winner.Face, 217, 30, 206, card, winner.Style);
                Trophy(card);
                Label("Победитель", 22, 250, 596, 48, 30, "#985700", true, card);
                Put(new Viewbox {
                    StretchDirection = StretchDirection.DownOnly,
                    Child = new TextBlock { Text=winner.Name, FontSize=50, FontWeight=FontWeights.Bold, Foreground=C(Ink) }
                }, 18, 296, 604, 72, card);
            }
            Label("Красные", 26, 370, 175, 62, 24, Red, true, card);
            Label($"{game.R} : {game.B}", 201, 370, 238, 62, game.R+game.B>999 ? 29 : 40, Ink, true, card);
            Label("Синие", 439, 370, 175, 62, 24, Blue, true, card);
            Btn("Разбор партии", 32, 450, 276, 60, () => close(2), parent:card);
            MainBtn("Реванш", 332, 450, 276, () => close(1), card);
            return Btn("К полю", 205, 520, 230, 51, () => close(0), White, Blue, 22, card);
        });
        if (token.IsCancellationRequested) return;
        if (choice == 1) rematch();
        if (choice == 2) review();
    }

    void Trophy(Canvas card)
    {
        var cup = Put(new Canvas { IsHitTestVisible=false }, 370, 130, 110, 110, card);
        void Part(string path, string fill) =>
            cup.Children.Add(new Shape { Data=Geometry.Parse(path), Fill=C(fill) });
        Part("M21,16 H3 Q2,53 41,56 V48 Q15,46 12,24 H21 Z M89,16 H107 Q108,53 69,56 V48 Q95,46 98,24 H89 Z", "#E7950C");
        Part("M48,58 H62 L65,81 L81,88 H29 L45,81 Z", "#D77A09");
        Part("M20,10 H90 Q88,69 55,69 Q22,69 20,10 Z", "#FFBC1D");
        Part("M27,14 H39 Q38,43 51,61 Q30,54 27,14 Z", "#FFE888");
        Box(16, 5, 78, 11, "#FFDF65", 6, parent:cup);
        Part("M55,21 L61,33 74,35 64,44 67,57 55,50 43,57 46,44 36,35 49,33 Z", "#FFF8CE");
        Box(26, 86, 58, 20, Ink, 6, parent:cup);
        Box(40, 91, 30, 10, "#FFCD37", 3, parent:cup);
        if (F.Calm || !SystemParameters.ClientAreaAnimation) return;
        var rotation = new RotateTransform(0,55,104);
        cup.RenderTransform = rotation;
        var swing = new DoubleAnimationUsingKeyFrames { BeginTime=TimeSpan.FromMilliseconds(200) };
        int time = 0;
        foreach (int angle in new[] {0,-10,8,-4,2,0})
        {
            swing.KeyFrames.Add(new LinearDoubleKeyFrame(angle, TimeSpan.FromMilliseconds(time)));
            time += 140;
        }
        rotation.BeginAnimation(RotateTransform.AngleProperty, swing);
        string[] colors = [Red, Blue, "#FFBD21", Green];
        for (int i=0; i<20; i++)
        {
            int sign = i%2==0 ? 1 : -1;
            var bit = Box(315+sign*114, 110, 10, 15, colors[i%4], 4, parent:card);
            var offset = new TranslateTransform();
            bit.RenderTransform = new TransformGroup { Children = { new RotateTransform(47*i), offset } };
            offset.BeginAnimation(TranslateTransform.XProperty, Fade(0, sign*(45+i*6), 950));
            var arc = new DoubleAnimationUsingKeyFrames();
            arc.KeyFrames.Add(new LinearDoubleKeyFrame(-30-i*3,TimeSpan.FromMilliseconds(310)));
            arc.KeyFrames.Add(new LinearDoubleKeyFrame(60+i*6,TimeSpan.FromMilliseconds(1050)));
            offset.BeginAnimation(TranslateTransform.YProperty, arc);
            var fade = Fade(1,0,500);
            fade.BeginTime = TimeSpan.FromMilliseconds(550);
            bit.BeginAnimation(OpacityProperty, fade);
        }
    }
}

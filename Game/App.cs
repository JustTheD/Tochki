global using System.IO;
global using System.Windows;
global using System.Windows.Controls;
global using System.Windows.Media;
global using System.Windows.Input;
global using System.Windows.Automation;
global using Dots;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
namespace Tochki;

public class LibraryViewModel
{
    public Family Data { get; private set; } = new();
    public List<string> Selected = [];
    public Player Me => Data.Who(Selected[0]);
    public Lesson[] Course = [];
    public Voice Sound = null!;
    public Voice[] Fx=[];
    public Store Db = null!;
    public int Chapter = 1;
    public static string FileAt(string path) => Path.Combine(AppContext.BaseDirectory, path);
    public async Task Load(string path)
    {
        Db = new(path);
        Data = await Task.Run(() => Db.Load());
    }
    public async Task Update(Action<Family> edit) => Data = await Task.Run(() => Db.Change(Data, edit));
    public Puzzle[] Puzzles() => Puzzle.Available(Data, Me, Course.Take(Current + 1)).OrderBy(p => p.Done).ToArray();
    public int Current => Array.FindIndex(Course, l => !Me.Stars.ContainsKey(l.Id)) is int i && i >= 0 ? i : Course.Length - 1;
}
public partial class Shell : Window
{
    [STAThread]
    public static void Main()
    {
        Application app = new();
        var shell = new Shell();
        app.DispatcherUnhandledException += (sender, e) => { e.Handled = true; _ = shell.Notice("Ошибка игры", e.Exception.Message); };
        app.Run(shell);
    }
    readonly LibraryViewModel vm = new();
    Family F => vm.Data;
    Player Me => vm.Me;
    List<string> Pick => vm.Selected;
    Voice Sound => vm.Sound;
    readonly Canvas screen = new(), host = new() { Width = 1440, Height = 900 };
    CancellationTokenSource life = new();
    bool saving;
    const string Ink = "#203654", Blue = "#215FD0", Muted = "#577394", Pale = "#E7F0FD", White = "#FFFFFF", Gold = "#C37600", Green = "#078871", Red = "#D43030";
    static Brush C(string s) => Paper.Paint(s);
    static string[] faces = ["builder", "robot", "fox", "pilot", "knight", "scout", "dragon", "guardian", "sonya", "rider1", "rider2", "rider3", "rider4", "rider5", "rider6"];
    static string[] names = ["Строитель", "Робот", "Лиса", "Пилот", "Рыцарь", "Следопыт", "Дракоша", "Страж", "",
        "Королевский страж", "Огненная атака", "Ожившая фигурка", "Кубический рыцарь", "Покоритель миров", "Повелитель лавы"];
    static string[] tones = ["#FFECE4", "#DDF1FF", "#E0F5EF", "#F2EBFF", "#E3F0FF", "#FCEFDA", "#F1E9FF", "#E5FAEF", "#FFFDF6"];
    BitmapImage[] portraits = [];
    public Shell()
    {
        Title = "Точки"; Width = Math.Min(1440, SystemParameters.WorkArea.Width); Height = Math.Min(900, SystemParameters.WorkArea.Height); MinHeight = 440; MinWidth = 720;
        WindowStartupLocation = WindowStartupLocation.CenterScreen; Background = C("#EDF4FA");
        FontFamily = new FontFamily("Segoe UI"); UseLayoutRounding = true;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal);
        Content = new Viewbox { Child = host, Stretch = Stretch.Uniform };
        host.Children.Add(screen);
        screen.Width = 1440; screen.Height = 900; screen.Background = Background;
        Loaded += async (_, _) => await Init();
        Closing += (_, e) => { if (saving) { e.Cancel = true; return; } life.Cancel(); vm.Sound?.Stop(); StopEffects(); };
    }
    async Task Init()
    {
        Label("Открываем школу точек…", 350, 380, 740, 76, 38, Ink, true);
        await Task.Run(() =>
        {
            vm.Course = Course.Load(LibraryViewModel.FileAt("course.json"));
            vm.Sound = new(LibraryViewModel.FileAt("voice"));
            vm.Fx=Enumerable.Range(0,4).Select(_=>new Voice(LibraryViewModel.FileAt("effects"),true)).ToArray();
            portraits = faces.Select(f =>
            {
                using var stream = File.OpenRead(LibraryViewModel.FileAt($"characters/{f}.png"));
                BitmapImage b = new(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.StreamSource = stream; b.EndInit(); b.Freeze(); return b;
            }).ToArray();
        });
        var path = LibraryViewModel.FileAt("data");
        while (true)
        {
            try { await vm.Load(path); break; }
            catch (Exception e)
            {
                if (!await Notice("Не удалось открыть данные", path + "\n" + e.Message + "\nВыбрать другую папку на этот запуск?", "Выбрать папку")) { Close(); return; }
                var dialog = new Microsoft.Win32.OpenFolderDialog();
                if (dialog.ShowDialog(this) != true) { Close(); return; }
                path = dialog.FolderName;
            }
        }
        if (F.People.Count == 0) Avatar(); else Profiles();
    }
    async Task<bool> Save(Action<Family> edit)
    {
        if (saving) return false;
        saving = true; host.IsEnabled = false;
        string error;
        try { await vm.Update(edit); return true; }
        catch (Exception e) { error = e.Message; }
        finally { saving = false; host.IsEnabled = true; }
        await Notice("Изменения не сохранены", error);
        return false;
    }
    T Put<T>(T el, double x, double y, double w, double h, Canvas? parent = null) where T : FrameworkElement
    {
        el.Width = w; el.Height = h; Canvas.SetLeft(el, x); Canvas.SetTop(el, y); (parent ?? screen).Children.Add(el); return el;
    }
    Border Box(double x, double y, double w, double h, string bg = White, double radius = 26, string? line = null, Canvas? parent = null)
    {
        return Put(new Border { Background = C(bg), CornerRadius = new(radius), BorderBrush = line == null ? null : C(line), BorderThickness = new(line == null ? 0 : 3) }, x, y, w, h, parent);
    }
    void Card(double x, double y, double w, double h, string bg = White, string? line = null, Canvas? parent = null)
    {
        Box(x, y + 5, w, h, "#D3E1EE", 26, null, parent); Box(x, y, w, h, bg, 26, line, parent);
    }
    TextBlock Label(string s, double x, double y, double w, double h, double size = 24, string color = Ink, bool center = false, Canvas? parent = null, bool wrap = false)
    {
        var t = new TextBlock
        {
            Text = s,
            FontWeight = FontWeights.SemiBold,
            Foreground = C(color),
            FontSize = size,
            VerticalAlignment = VerticalAlignment.Center,
            TextWrapping = wrap ? TextWrapping.Wrap : TextWrapping.NoWrap,
            TextTrimming = TextTrimming.CharacterEllipsis,
            TextAlignment = center ? TextAlignment.Center : TextAlignment.Left
        };
        Put(new Border { Child = t, IsHitTestVisible = false }, x, y, w, h, parent); return t;
    }
    readonly ControlTemplate template = (ControlTemplate)XamlReader.Parse("""
    <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="Button">
    <Border x:Name="body" CornerRadius="18" Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="{TemplateBinding BorderThickness}">
    <ContentPresenter VerticalAlignment="Center" HorizontalAlignment="Center"/></Border>
    <ControlTemplate.Triggers>
    <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="body" Property="Opacity" Value=".83"/></Trigger>
    <Trigger Property="IsPressed" Value="True"><Setter TargetName="body" Property="Opacity" Value=".6"/></Trigger>
    <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="body" Property="BorderBrush" Value="#F8AA29"/><Setter TargetName="body" Property="BorderThickness" Value="4"/></Trigger>
    <Trigger Property="IsEnabled" Value="False"><Setter Property="Opacity" Value=".56"/></Trigger>
    </ControlTemplate.Triggers></ControlTemplate>
    """);
    Button Btn(string s, double x, double y, double w, double h, Action go, string bg = Pale, string fg = Blue, double size = 22, Canvas? parent = null)
    {
        var b = Put(new Button { Content = s, Template = template, Background = C(bg), Foreground = C(fg), FontSize = size, FontWeight = FontWeights.SemiBold, Cursor = Cursors.Hand, BorderThickness = new(0) }, x, y, w, h, parent);
        AutomationProperties.SetName(b, s); b.Click += (_, _) => { if (!saving) go(); }; return b;
    }
    Button MainBtn(string s, double x, double y, double w, Action go, Canvas? parent = null)
    {
        Box(x, y + 4, w, 60, "#154797", 18, null, parent); return Btn(s, x, y, w, 60, go, Blue, White, 23, parent);
    }
    void Tap(string name, double x, double y, double w, double h, Action a, Canvas? parent = null)
    {
        var b = Btn("", x, y, w, h, a, "#00FFFFFF", Ink, 1, parent); AutomationProperties.SetName(b, name);
        b.MouseEnter += (_, _) => b.Background = C("#10215FD0"); b.MouseLeave += (_, _) => b.Background = Brushes.Transparent;
    }
    void Face(int index, double x, double y, double size, Canvas? parent = null, int style = 0)
    {
        if (index >= 9)
        {
            Box(x, y, size, size, White, size, style == 0 ? null : style % 2 == 1 ? "#F2A625" : Green, parent);
            double inset = style == 0 ? 0 : 4;
            double width = size - 2 * inset;
            var center = new Point(width / 2, width / 2);
            Put(new Image { Source = portraits[index], Stretch = Stretch.Uniform, IsHitTestVisible = false,
                Clip = new EllipseGeometry(center, center.X, center.Y) }, x + inset, y + inset, width, width, parent);
        }
        else
        {
            if (index != 8) Box(x + size * .04, y + size * .07, size * .92, size * .92, tones[index], size, style == 0 ? null : style % 2 == 1 ? "#F2A625" : Green, parent);
            Put(new Image { Source = portraits[index], Stretch = Stretch.Uniform, IsHitTestVisible = false }, x, y, size, size, parent);
        }
        if (style > 0) Label(new[] { "", "★", "◆", "✦", "✿", "♛", "🏆" }[style], x + size * .7, y, size * .33, size * .36, size * .27, Gold, true, parent);
    }
    TextBox Input(string title, string text, double x, double y, double w, int max = 18, Canvas? parent = null)
    {
        Box(x, y, w, 58, White, 15, "#CBDBED", parent);
        var t = Put(new TextBox { Text = text, MaxLength = max, VerticalContentAlignment = VerticalAlignment.Center, BorderThickness = new(0), Foreground = C(Ink), FontSize = 25, FontWeight = FontWeights.SemiBold }, x + 12, y + 6, w - 24, 46, parent);
        AutomationProperties.SetName(t, title); return t;
    }
    void Page(string title, Action? back = null, string caption = "В меню", bool user = false)
    {
        life.Cancel(); life.Dispose(); life = new(); Sound.Stop(); StopEffects(); screen.Children.Clear();
        Box(0, 0, 1440, 88, White, 0);
        Put(new Logo(), 40, 14, 75, 60);
        Label("Точки", 119, 5, 138, 76, 39); Box(264, 23, 2, 42, "#D6E4F0", 0);
        Label(title, 294, 6, 670, 75, 25, Muted);
        if (user)
        {
            Face(Me.Face, 976, 8, 68, style: Me.Style); Label(Me.Name, 1047, 5, 177, 76, Me.Name.Length>12?16:21);
            Label("★ " + Me.Total, 1226, 6, 88, 75, 22, Gold);
        }
        if (back != null) Btn(caption, user ? 1310 : 1150, 14, user ? 118 : 245, 60, back, White, Blue, user ? 18 : 23);
    }
    class Logo : FrameworkElement
    {
        protected override void OnRender(DrawingContext d)
        {
            var p = new Pen(C("#739CCE"), 5); d.DrawLine(p, new(14, 38), new(35, 18)); d.DrawLine(p, new(35, 18), new(56, 38));
            Paper.Dot(d, new(14, 38), 11, 2); Paper.Dot(d, new(56, 38), 11, 2); Paper.Dot(d, new(35, 18), 11, 1);
        }
    }
}


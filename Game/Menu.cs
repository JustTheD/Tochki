using System.Windows.Shapes;
namespace Tochki;

public partial class Shell
{
    int profilePage;
    string Display(Player p) => F.People.Count(t => t.Name == p.Name) > 1 ? (F.People.IndexOf(p) + 1) + " · " + p.Name : p.Name;
    void Profiles(bool edit = false, bool second = false)
    {
        Page("Профили", () => Settings(), "Настройки");
        Label(edit ? "Чей профиль изменить?" : second ? "Выбери второго игрока" : "Кто сегодня играет?", 100, 115, 1240, 94, 52, Ink, true);
        Label("Выбери один профиль для уроков или два для семейной партии", 100, 200, 1240, 56, 25, Muted, true);
        int start = profilePage * 4;
        for (int i = 0; i < 4; i++)
        {
            int n = i + start, x = 96 + 318 * i;
            if (n > F.People.Count) break;
            if (n == F.People.Count)
            {
                Card(x, 293, 294, 355);
                Box(x + 60, 350, 174, 174, Pale, 90);
                Label("+", x, 327, 294, 200, 120, Blue, true);
                Label("Новый игрок", x, 525, 294, 60, 28, Blue, true);
                Label("Имя и персонаж", x, 582, 294, 50, 20, Muted, true);
                Tap("Новый игрок", x, 293, 294, 355, () => Avatar(null, second)); break;
            }
            var p = F.People[n]; bool selected = Pick.Contains(p.Id);
            Card(x, 293, 294, 355, White, selected ? Blue : null);
            Face(p.Face, x + 39, 315, 216, style: p.Style);
            if (selected) { Box(x + 240, 307, 40, 40, Blue, 22); Label("✓", x + 240, 305, 40, 40, 26, White, true); }
            Label(Display(p), x + 8, 530, 278, 54, p.Name.Length > 12 ? 16 : 27, Ink, true);
            Label("★  " + p.Total, x, 580, 294, 50, 25, Gold, true);
            Tap(Display(p), x, 293, 294, 355, () =>
            {
                if (edit) { Avatar(p); return; }
                if (second && p.Id == Pick[0]) return;
                if (selected) Pick.Remove(p.Id); else if (Pick.Count < 2) Pick.Add(p.Id);
                Profiles(false, second);
            });
        }
        if (start > 0) Btn("‹", 18, 440, 60, 70, () => { profilePage--; Profiles(edit, second); });
        if (start + 4 <= F.People.Count) Btn("›", 1362, 440, 60, 70, () => { profilePage++; Profiles(edit, second); });
        if (edit || second) Btn("Назад", 100, 716, 245, 60, () => Profiles());
        if (!edit)
        {
            var play = MainBtn(Pick.Count == 2 ? "Играть вдвоём  →" : "Продолжить  →", 495, 716, 450, () =>
            {
                vm.Chapter = vm.Course[vm.Current].Chapter;
                if (Pick.Count == 2) Setup(); else Menu();
            });
            play.IsEnabled = Pick.Count > 0 && (!second || Pick.Count == 2);
            Btn("Изменить профили", 485, 799, 470, 60, () => Profiles(true), "#EDF4FA");
        }
    }
    void Avatar(Player? player = null, bool second = false)
    {
        Page(player == null ? "Новый игрок" : "Изменить профиль", F.People.Count > 0 ? () => Profiles(false, second) : null, "К профилям");
        Label("Выбери персонажа", 76, 110, 1100, 80, 44);
        int choice = player?.Face ?? 0;
        Card(1000, 212, 366, 584);
        var input = Input("Имя игрока", player?.Name ?? "", 1030, 595, 306, 16);
        Label("Имя игрока", 1030, 544, 300, 52, 21, Muted);
        var error = Label("", 1030, 653, 310, 40, 18, Red);
        input.TextChanged += (_, _) => error.Text = "";
        var preview = Put(new Canvas(), 1020, 236, 326, 306);
        var frames = new Dictionary<int, Border>();
        void Select(int i)
        {
            choice = i; preview.Children.Clear(); Face(i, 13, 0, 300, preview, player?.Style ?? 0);
            foreach (var (id, frame) in frames)
                frame.BorderBrush = id == i ? C(Blue) : Brushes.Transparent;
        }
        int slot = 0;
        for (int i = 0; i < names.Length; i++)
        {
            if (i == 8) continue; // Соня остаётся учителем. Номера старых портретов хранятся в партиях.
            int k = i, x = 70 + slot % 5 * 182 + (slot >= 10 ? 91 : 0), y = 200 + slot / 5 * 211;
            slot++;
            Card(x, y, 170, 194); frames[i] = Box(x, y, 170, 194, White, 26, Blue);
            Face(i, x + 14, y + 8, 142);
            Label(names[i], x + 2, y + 150, 166, 40, i < 8 ? 20 : 15, Ink, true);
            Tap(names[i], x, y, 170, 194, () => Select(k));
        }
        Select(choice);
        MainBtn(player == null ? "Создать профиль" : "Сохранить", 1030, 699, 306, async () =>
        {
            var name = input.Text.Trim(); if (name == "") { error.Text = "Введи имя"; return; }
            string id = player?.Id ?? Guid.NewGuid().ToString("N");
            if (await Save(f =>
            {
                if (player == null) f.People.Add(new(id, name, choice));
                else f.People[f.People.FindIndex(p => p.Id == id)] = player with { Name = name, Face = choice };
            }))
            {
                if (player == null) { profilePage = (F.People.Count - 1) / 4; if (Pick.Count < 2) Pick.Add(id); }
                Profiles(false, second);
            }
        });
        input.Focus();
    }
    void Settings()
    {
        Page("Настройки", () => Profiles(), "К профилям");
        Card(215, 152, 1010, 628);
        Label("Звук и движение", 284, 188, 810, 68, 38);
        Label("Общая громкость речи", 284, 286, 400, 58, 27);
        var slider = Put(new Slider { Minimum = 0, Maximum = 1, Value = F.Volume, LargeChange = .1, TickFrequency = .1 }, 680, 300, 430, 54);
        var calm = Put(new CheckBox { Content = "Сократить анимацию захвата и победы", IsChecked = F.Calm, FontSize = 24, Foreground = C(Ink) }, 284, 388, 790, 68);
        Label("Точки   •   Для личной некоммерческой игры\nSilero Models, snakers4, v5_6_ru • Соня — xenia, робот — aidar.\nУсловия использования в файле Silero-LICENSE.txt", 284, 460, 872, 138, 22, Muted, false, null, true);
        Btn("Послушать", 284, 645, 320, 62, () => Sound.Play("hello", slider.Value));
        MainBtn("Сохранить", 700, 645, 410, async () => { var v = slider.Value; var c = calm.IsChecked == true; if (await Save(f => { f.Volume = v; f.Calm = c; })) Profiles(); });
    }
    static string[] chapters = ["Первые захваты", "Защита", "Цепочки и диагонали", "Вилки", "Лесенки", "Контратаки и жертвы", "Стратегия", "Итоговый турнир"];
    void Menu()
    {
        Page("Главное меню", () => Profiles(), "Профили", true);
        Label("Школа точек", 62, 114, 780, 84, 46);
        int ch = vm.Chapter;
        Btn("‹", 1110, 134, 54, 49, () => { vm.Chapter--; Menu(); }).IsEnabled = ch > 1;
        Label($"Глава {ch} из 8", 1164, 121, 160, 72, 22, Muted, true);
        Btn("›", 1324, 134, 54, 49, () => { vm.Chapter++; Menu(); }).IsEnabled = ch < 8;
        Card(60, 210, 897, 630, "#FFFDF6");
        for (int i = 0; i < 22; i++) Box(88 + i * 40, 239, 1, 562, "#E1E9E7");
        for (int j = 0; j < 15; j++) Box(88, 239 + j * 40, 841, 1, "#E1E9E7");
        Face(8, 752, 219, ch is 1 or 8 ? 166 : 130);
        var lessons = vm.Course.Where(l => l.Chapter == ch).ToArray();
        int n = lessons.Length, done = lessons.Count(l => Me.Stars.ContainsKey(l.Id));
        Label(chapters[ch - 1], 110, 248, 610, 65, 35);
        Label($"Пройдено {done} из {n} уроков", 110, 303, 600, 56, 22, Muted);
        Point Pos(int i) => new(149 + i * 690d / (n - 1), i % 2 == 0 ? 565 : 453);
        for (int j = 1; j < n; j++)
        {
            var a = Pos(j - 1); var b = Pos(j);
            PathGeometry g = new([new PathFigure(a, [new BezierSegment(new((a.X + b.X) / 2, a.Y), new((a.X + b.X) / 2, b.Y), b, true)], false)]);
            bool open = j <= done;
            screen.Children.Add(new System.Windows.Shapes.Path { Data = g, Stroke = C(open ? Green : "#BBCDE0"), StrokeThickness = 8, StrokeDashArray = open ? null : new DoubleCollection([1, 2]), StrokeDashCap = PenLineCap.Round });
        }
        for (int i = 0; i < n; i++)
        {
            var l = lessons[i]; int idx = Array.IndexOf(vm.Course, l); var a = Pos(i);
            int stars = Me.Stars.GetValueOrDefault(l.Id);
            bool open = idx <= vm.Current;
            if (stars > 0) Label(new string('★', stars) + new string('☆', 3 - stars), a.X - 60, a.Y - 91, 120, 44, 24, Gold, true);
            if (idx == vm.Current) Box(a.X - 54, a.Y - 54, 108, 108, Pale, 60, Blue);
            Box(a.X - 44, a.Y - 44, 88, 88, stars > 0 ? Green : open ? Blue : "#DFE8F1", 48, White);
            Label((i + 1).ToString(), a.X - 44, a.Y - 45, 88, 88, 32, open ? White : Muted, true);
            Label(l.Name, a.X - 82, a.Y + 49, 164, 50, n > 6 ? 17 : 20, open ? Ink : Muted, true);
            if (open) Tap(l.Name, a.X - 46, a.Y - 46, 92, 96, () => Learn(l));
        }
        var cur = lessons[Math.Min(done, n - 1)];
        bool locked = Array.IndexOf(vm.Course, cur) > vm.Current;
        if (locked) cur = vm.Course[vm.Current];
        MainBtn((locked ? "Сначала пройди • " : done == n ? "Повторить • " : "Продолжить • ") + cur.Name, 110, 732, 797, () => { vm.Chapter = cur.Chapter; Learn(cur); });
        void Option(int i, string head, string sub, string symbol, string tone, string ink, Action a)
        {
            int y = 210 + i * 134; Card(990, y, 390, 112); Box(1010, y + 19, 74, 74, tone, 20);
            if (i == 1) Face(1, 1015, y + 21, 66); else if (i == 0 || i == 3) Put(new Symbol(i), 1010, y + 19, 74, 74); else Label(symbol, 1010, y + 11, 74, 86, 40, ink, true);
            Label(head, 1105, y + 12, 265, 54, 25); Label(sub, 1105, y + 56, 268, 43, 18, Muted);
            Tap(head, 990, y, 390, 112, a);
        }
        Option(0, "Игра вдвоём", "За одним компьютером", "● ●", Pale, Blue, () => { if (Pick.Count < 2) Profiles(false, true); else Setup(); });
        Option(1, "Тренировка", "С компьютером", "", "#DDF6EF", Green, Training);
        Option(2, "Задачки", "Найди лучший ход", "?", "#F1EAFF", "#8A52D1", () => Library(true));
        Option(3, "Разбор партий", "История и повторы", "◷", "#FFEBDF", "#F05B39", () => Library(false));
        Option(4, "Мои награды", "Звёзды и кубки", "★", "#FFF3D1", Gold, Awards);
    }
    void Awards()
    {
        Page("Мои награды", Menu, "В меню", true);
        Label($"Твои звёзды   ★  {Me.Total} из 156", 80, 118, 900, 85, 42);
        string[] titles = ["Первый захват", "Десять спасений", "Успешная вилка", "Пять исправлений", "Семейная победа", "Кубок школы"];
        var badges = Me.Badges();
        for (int i = 0; i < 6; i++)
        {
            int k = i + 1, x = 75 + i % 3 * 438, y = 235 + i / 3 * 263;
            Card(x, y, 409, 234, White, Me.Style == k ? Blue : null);
            Face(Me.Face, x + 135, y + 6, 137, style: badges[i] ? k : 0);
            Label(titles[i], x, y + 140, 409, 42, 25, Ink, true);
            Label(badges[i] ? Me.Style == k ? "Надето • снять" : "Надеть рамку" : "Ещё закрыто", x, y + 183, 409, 42, 20, badges[i] ? Green : Muted, true);
            if (badges[i]) Tap(titles[i], x, y, 409, 234, async () => { if (await Save(f => f.Who(Me.Id).Style = Me.Style == k ? 0 : k)) Awards(); });
        }
        Label("За проигрыш звёзды не снимаются", 80, 778, 1280, 60, 23, Muted, true);
    }
    class Symbol(int index) : FrameworkElement
    {
        protected override void OnRender(DrawingContext d)
        {
            if (index == 0) { Paper.Dot(d, new Point(25, 45), 13, 1); Paper.Dot(d, new Point(50, 29), 13, 2); }
            else
            {
                var pen = new Pen(C("#F05B39"), 5) { EndLineCap = PenLineCap.Round };
                d.DrawEllipse(null, pen, new Point(32, 32), 16, 16);
                d.DrawLine(pen, new Point(44, 44), new Point(58, 58));
            }
        }
    }
}

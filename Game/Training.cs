namespace Tochki;

public partial class Shell
{
    void Training()
    {
        Page("Тренировка", Menu, "В меню", true);
        var player = Me.Id;
        var selected = Rival.Resolve(2, Me.TrainingId ?? 0) ?? Rival.All[2];
        Label("Выбери соперника", 84, 105, 800, 88, 42);
        Tabs(0);
        Btn("Звук",620,122,122,56,()=>AudioPanel(Training));

        var buttons = new List<Button>();
        Card(84, 510, 1272, 218);
        Face(1, 108, 519, 196);
        var title = Label("", 340, 527, 900, 56, 30, Blue);
        var phrase = Label("", 340, 584, 980, 54, 25);
        var change = Label("", 340, 637, 970, 72, 22, Muted, wrap: true);
        Button style=null!;CheckBox warning=null!;
        style=Btn("",1020,524,315,53,async()=>{
            if(await Save(f=>{var levels=f.Who(player).Strategic;if(!levels.Remove(selected.Id))levels.Add(selected.Id);}))Refresh();
        },Pale,Blue,19);
        warning = Put(new CheckBox
        {
            Content = "Предупреждать об угрозе",
            LayoutTransform = new ScaleTransform(1.5, 1.5),
            FontSize = 16,
            FontWeight = FontWeights.SemiBold,
            Foreground = C(Ink),
            VerticalContentAlignment = VerticalAlignment.Center,
            Padding = new Thickness(10, 0, 0, 0)
        }, 112, 780, 288, 40);
        foreach (var level in Rival.All)
        {
            int i = level.Number - 1, x = 84 + 258 * (i % 5), y = 206 + 147 * (i / 5);
            Box(x, y + 5, 240, 126, "#D3E1EE", 18);
            var button = Btn(level.Title, x, y, 240, 126, async () =>
            {
                if (level == selected && Me.TrainingId == level.Id) return;
                if (await Save(f => f.Who(player).TrainingId = level.Id))
                {
                    selected = level; Refresh(); buttons[i].Focus();
                }
            }, White, Ink, 23);
            button.TabIndex = i + 1; buttons.Add(button);
            button.PreviewKeyDown += (_, e) =>
            {
                int next = e.Key switch
                {
                    Key.Left => i - 1,
                    Key.Right => i + 1,
                    Key.Up => i - 5,
                    Key.Down => i + 5,
                    _ => -1
                };
                if (next >= 0 && next < buttons.Count) { buttons[next].Focus(); e.Handled = true; }
            };
        }
        warning.TabIndex = 11;
        bool refreshing = false;
        warning.Checked += ChangeWarning;
        warning.Unchecked += ChangeWarning;
        async void ChangeWarning(object sender, RoutedEventArgs e)
        {
            if (refreshing) return;
            bool value = warning.IsChecked == true;
            await Save(f => f.Who(player).Warnings[selected.Id] = value);
            Refresh(); warning.Focus();
        }
        var active = F.Games.FirstOrDefault(g => !g.Done && g.Red.Id == player && g.Opponent() != null);
        if (active != null)
            Btn("Продолжить • " + active.BlueLabel(), 472, 777, 336, 60, () => Open(active.Id), size: 17);
        Btn($"Поле · {Me.TrainingWidth} × {Me.TrainingHeight}", 820, 777, 238, 60, TrainingSize, size: 21);
        MainBtn("Начать тренировку", 1070, 777, 286, () => StartGame(Me.TrainingWidth, Me.TrainingHeight, selected.Id, rival: selected));
        void Refresh()
        {
            foreach (var level in Rival.All)
            {
                bool on = level == selected;
                var button = buttons[level.Number - 1];
                button.Background = C(on ? "#DFEDFF" : White);
                button.Foreground = C(on ? Blue : Ink);
                button.Content = new TextBlock
                {
                    Text = (on ? "✓  " : "") + level.Title +
                    (level.Number>=8&&Me.Strategic.Contains(level.Id)?"\nСтратегия":level.Legacy != null ? "\nкак в 1.1.0" : ""),
                    TextAlignment = TextAlignment.Center
                };
                AutomationProperties.SetItemStatus(button, on ? "Выбрано" : "");
                button.BorderBrush = C(on ? Blue : "#D1E0F0");
                button.BorderThickness = new(on ? 4 : 1);
            }
            title.Text = selected.Title;
            bool smart=selected.Number>=8&&Me.Strategic.Contains(selected.Id);
            style.Visibility=selected.Number>=8?Visibility.Visible:Visibility.Hidden;
            style.Content=smart?"Стратегия  •  сменить":"Классика  •  сменить";
            AutomationProperties.SetName(style,smart?"Выбрать классику":"Выбрать стратегию");
            phrase.Text = selected.Phrase;
            change.Text = selected.Change;
            if(selected.Number>=8){
                change.Text="Стратегия учитывает ответ соперника и разницу очков. Стиль сохраняется для новых партий этого уровня.";
                if(smart)phrase.Text=selected.Number switch{8=>"Размен • сравню захват с защитой.",9=>"Комбинации • проверю своё продолжение.",_=>"Стратегия • проверю ловушки до пяти полуходов."};
            }
            refreshing = true;
            warning.IsChecked = Me.Warn(selected);
            refreshing = false;
        }
        Refresh();
    }
}

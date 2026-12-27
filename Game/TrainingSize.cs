namespace Tochki;

public partial class Shell
{
    static (int w, int h, string name)[] FieldSizes(int w, int h) =>
        [(16,12,"Учебное"), (32,24,"Среднее"), (59,42,"Лист А4"), (80,60,"Большое"), (w,h,"Свой размер")];

    async void TrainingSize()
    {
        string player = Me.Id;
        int w = Me.TrainingWidth, h = Me.TrainingHeight;
        var sizes = FieldSizes(w,h);
        int pick = Array.FindIndex(sizes, s => s.w == w && s.h == h);
        int result = await Dialog(580, 676, (card, close) =>
        {
            Label("Размер поля", 24, 16, 532, 68, 38, Ink, true, card);
            var custom = Put(new Canvas(), 82, 457, 416, 62, card);
            var width = Input("Ширина", w.ToString(), 0, 0, 174, 3, custom);
            var height = Input("Высота", h.ToString(), 242, 0, 174, 3, custom);
            Label("×", 174, 0, 68, 58, 28, Muted, true, custom);
            var hint = Label("", 20, 521, 540, 56, 21, Muted, true, card);
            Btn("Отмена", 34, 582, 246, 60, () => close(0), parent:card);
            var apply = MainBtn("Выбрать", 300, 582, 246, () => close(1), card);
            var rows = new List<Button>();
            void Validate()
            {
                if (pick != sizes.Length-1) (w,h,_) = sizes[pick];
                else if (!int.TryParse(width.Text,out w) || !int.TryParse(height.Text,out h) ||
                         w is <4 or >200 || h is <4 or >200)
                {
                    apply.IsEnabled = false;
                    hint.Foreground = C(Red);
                    hint.Text = "Введи целые числа от 4 до 200";
                    return;
                }
                apply.IsEnabled = true;
                hint.Foreground = C(Muted);
                hint.Text = pick == sizes.Length-1 ? "От 4 до 200 клеток по каждой стороне" : $"{w} × {h} клеток   •   {w+1} × {h+1} узлов";
            }
            void SelectSize(int n)
            {
                pick = n;
                custom.Visibility = n == sizes.Length-1 ? Visibility.Visible : Visibility.Hidden;
                for (int i=0; i<rows.Count; i++)
                {
                    var (x,y,name) = sizes[i];
                    var row = rows[i];
                    row.Content = (n==i ? "✓   " : "") + name + (i==sizes.Length-1 ? "" : $"      {x} × {y}");
                    row.Background = C(n==i ? Pale : "#F2F6FB");
                    row.Foreground = C(n==i ? Blue : Ink);
                    row.BorderBrush = C(Blue);
                    row.BorderThickness = new(n==i ? 3 : 0);
                    AutomationProperties.SetItemStatus(row,n==i ? "Выбрано" : "");
                }
                Validate();
            }
            for (int i=0; i<sizes.Length; i++)
            {
                int n=i;
                rows.Add(Btn(sizes[i].name,34,90+i*72,512,61,()=>SelectSize(n),parent:card));
            }
            width.TextChanged += (_,_)=>Validate();
            height.TextChanged += (_,_)=>Validate();
            SelectSize(pick);
            return rows[pick];
        });
        if (result==1 && await Save(f =>
        {
            var owner = f.Who(player);
            owner.TrainingWidth = w;
            owner.TrainingHeight = h;
        })) Training();
    }
}

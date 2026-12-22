using Dots;
using System.Windows;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Threading;
using System.Diagnostics;
using System.Windows.Automation;
namespace Tochki;

public sealed class Paper : FrameworkElement
{
    public Board B;
    public Action<P>? Click;
    public Action<string>? Notice;
    public P? Mark;
    public (P A,P B)? Options;
    public bool Numbers;
    public P? Region;
    public bool Calm, Locked;
    public double Step { get; private set; }
    double x, y;
    (double, double, double)? previous;
    Point? drag;
    P? hover;
    bool partial => Step * B.W > Width - 36 || Step * B.H > Height - 36;
    double fit => Math.Min((Width - 76) / B.W, (Height - 76) / B.H);
    bool mapVisible = true;
    bool HasMap => partial && mapVisible;
    public void ToggleMap() { mapVisible = !mapVisible; InvalidateVisual(); }
    Rect Map => new(Width - 184, Step * B.H < Height - 250 ? Height - 126 : (Height - 112) / 2, 170, 112);
    Rect Mini
    {
        get
        {
            var s = Math.Min(150d / B.W, 92d / B.H);
            return new(Map.X + 85 - s * B.W / 2, Map.Y + 56 - s * B.H / 2, B.W * s, B.H * s);
        }
    }
    readonly Stopwatch clock = new();
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(16) };
    List<Zone> fresh = [];
    public Paper(Board b, double w, double h, bool full = true)
    {
        Width = w; Height = h; B = b; ClipToBounds = true; Focusable = true;
        AutomationProperties.SetName(this, "Игровое поле");
        Step = full ? fit : Math.Max(fit, 48); Center();
        timer.Tick += (_, _) => { if (clock.ElapsedMilliseconds >= 520) Stop(); InvalidateVisual(); };
        Unloaded += (_, _) => Stop();
    }
    void Stop() { timer.Stop(); clock.Reset(); fresh.Clear(); }
    public bool Animating => clock.IsRunning;
    public void Show(Board b, bool animate = true)
    {
        Stop();
        if (!Calm && animate)
        {
            fresh = b.Zones.Except(B.Zones).ToList();
            if (fresh.Count > 0) { clock.Start(); timer.Start(); }
        }
        B = b; hover = null; InvalidateVisual();
    }
    void Center() { x = (Width - Step * B.W) / 2; y = (Height - Step * B.H) / 2; Clamp(); }
    public void Preview(P center,double spacing){
        Step=spacing;mapVisible=false;
        x=Width/2-center.X*Step;y=Height/2-center.Y*Step;Clamp();
    }
    public void Fit() { previous = (x, y, Step); Step = fit; Center(); }
    public void Back() { if (previous is { } v) { previous = (x, y, Step); (x, y, Step) = v; Clamp(); } }
    void Clamp()
    {
        double axis(double pos, double size, double extent) => size <= extent - 36 ? (extent - size) / 2 : Math.Clamp(pos, extent - size - 24, 24);
        x = axis(x, Step * B.W, Width); y = axis(y, Step * B.H, Height);
        hover = null; InvalidateVisual();
    }
    public Point At(P p) => new(x + p.X * Step, y + p.Y * Step);
    public P? Hit(Point p)
    {
        if (Step < 12 || HasMap && Map.Contains(p)) return null;
        P q = new((int)Math.Round((p.X - x) / Step), (int)Math.Round((p.Y - y) / Step));
        return B.Legal(q) && (At(q) - p).Length <= Step * .38 ? q : null;
    }
    public void Zoom(Point p, int sign)
    {
        previous = (x, y, Step);
        double next = Math.Clamp(Step * (sign > 0 ? 1.22 : 1 / 1.22), fit, Math.Max(fit, 164));
        x = p.X - (p.X - x) * next / Step; y = p.Y - (p.Y - y) * next / Step; Step = next; Clamp();
    }
    public void Pan(Vector v) { x += v.X; y += v.Y; Clamp(); }
    public void Jump(Point p)
    {
        previous = (x, y, Step);
        x = Width / 2 - (p.X - Mini.X) * Step * B.W / Mini.Width; y = Height / 2 - (p.Y - Mini.Y) * Step * B.H / Mini.Height; Clamp();
    }
    protected override void OnMouseWheel(MouseWheelEventArgs e) => Zoom(e.GetPosition(this), e.Delta);
    protected override void OnMouseDown(MouseButtonEventArgs e)
    {
        Focus(); key = null; InvalidateVisual(); var p = e.GetPosition(this);
        if (e.ChangedButton == MouseButton.Middle && e.ClickCount == 2) { Fit(); return; }
        if (e.ChangedButton == MouseButton.Right) { drag = p; previous = (x, y, Step); CaptureMouse(); return; }
        if (e.ChangedButton != MouseButton.Left || drag != null || Locked || Animating) return;
        if (HasMap && Map.Contains(p)) { Jump(p); return; }
        if (Step < 12) { Notice?.Invoke("Приблизь поле колёсиком"); return; }
        if (Hit(p) is P q) Click?.Invoke(q);
    }
    protected override void OnMouseUp(MouseButtonEventArgs e) { if (e.ChangedButton == MouseButton.Right) { drag = null; ReleaseMouseCapture(); } }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        var p = e.GetPosition(this);
        if (drag is Point d) { Pan(p - d); drag = p; return; }
        var q = Hit(p); if (q != hover) { hover = q; InvalidateVisual(); }
    }
    protected override void OnMouseLeave(MouseEventArgs e) { hover = null; InvalidateVisual(); }
    public static Brush Paint(string hex)
    {
        var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)); b.Freeze(); return b;
    }
    static readonly Brush[] flat = [Brushes.White, Paint("#E33232"), Paint("#1765CB")];
    static Brush Ball(int c)
    {
        var b = new RadialGradientBrush { GradientOrigin = new(.31, .22), Center = new(.38, .31), RadiusX = .72, RadiusY = .72 };
        b.GradientStops.Add(new(Colors.White, 0)); b.GradientStops.Add(new(c == 1 ? Colors.Salmon : Colors.LightSkyBlue, .22));
        b.GradientStops.Add(new(c == 1 ? Colors.Red : Colors.RoyalBlue, .72)); b.GradientStops.Add(new(c == 1 ? Colors.DarkRed : Colors.DarkBlue, 1)); b.Freeze(); return b;
    }
    static readonly Brush[] balls = [Brushes.White, Ball(1), Ball(2)];
    public static void Dot(DrawingContext d, Point pt, double r, int c)
    {
        d.DrawEllipse(shadow, null, pt + new Vector(0, r * .13), r, r);
        d.DrawEllipse(balls[c], null, pt, r, r);
    }
    static readonly Brush shadow = Paint("#20203654");
    static readonly Brush flatText=Paint("#203654");
    static readonly Brush paper = Paint("#FFFDF6"), grid = Paint("#C5D3D9");
    protected override void OnRender(DrawingContext d)
    {
        d.DrawRoundedRectangle(paper, null, new Rect(RenderSize), 28, 28);
        d.PushClip(new RectangleGeometry(new Rect(8, 8, Width - 16, Height - 16), 22, 22));
        var pen = new Pen(grid, Step < 6 ? .65 : 1.35);
        for (int i = 0; i <= B.W; i++) if (x + i * Step >= 0 && x + i * Step <= Width) d.DrawLine(pen, At(new(i, 0)), At(new(i, B.H)));
        for (int j = 0; j <= B.H; j++) if (y + j * Step >= 0 && y + j * Step <= Height) d.DrawLine(pen, At(new(0, j)), At(new(B.W, j)));
        double r = Math.Clamp(Step * .235, 1.3, 19);
        foreach (var z in B.Zones)
        {
            double t = fresh.Contains(z) ? clock.Elapsed.TotalMilliseconds / 520 : 1;
            var pts = z.Path.Select(At).ToArray();
            var g = new StreamGeometry();
            using (var ctx = g.Open())
            {
                ctx.BeginFigure(pts[0], true, true); ctx.PolyLineTo(pts.Skip(1).ToArray(), true, true);
            }
            d.PushOpacity(.18 * Math.Clamp((t - .65) / .35, 0, 1)); d.DrawGeometry(flat[z.Side], null, g); d.Pop();
            var edge = new Pen(flat[z.Side], Math.Max(1, r * .31));
            double n = Math.Min(1, t / .65) * pts.Length;
            for (int i = 0; i < n; i++) d.DrawLine(edge, pts[i], pts[i] + (pts[(i + 1) % pts.Length] - pts[i]) * Math.Min(1, n - i));
        }
        foreach (var (p, c) in B.Stones)
        {
            var v = At(p);
            if (v.X < -r || v.Y < -r || v.X > Width + r || v.Y > Height + r) continue;
            Dot(d, v, r, c);
        }
        if (B.Moves.Count > 0) d.DrawEllipse(null, new Pen(Paint("#203654"), 2.4), At(B.Moves[^1]), r * 1.65, r * 1.65);
        if(Region is P area)d.DrawEllipse(Paint("#20215FD0"),new Pen(Paint("#50215FD0"),2),At(area),Step*1.65,Step*1.65);
        if(Options is {} pair)foreach(var (point,label,color) in new[]{(pair.A,"А","#215FD0"),(pair.B,"Б","#078871")}){
            var v=At(point);var ink=Paint(color);
            double radius=Math.Clamp(Step*.35,7,23);
            d.DrawEllipse(Brushes.White,new Pen(ink,2.7),v,radius,radius);
            var text=new FormattedText(label,System.Globalization.CultureInfo.InvariantCulture,FlowDirection.LeftToRight,
                new Typeface("Segoe UI Bold"),radius*1.27,ink,VisualTreeHelper.GetDpi(this).PixelsPerDip);
            d.DrawText(text,v-new Vector(text.Width/2,text.Height/2));
        }
        if(Numbers)for(int i=0;i<B.Moves.Count;i++){
            var center=At(B.Moves[i])+new Vector(.35*Step,-.32*Step);
            d.DrawEllipse(flatText,null,center,14,14);
            var text=new FormattedText((i+1).ToString(),System.Globalization.CultureInfo.InvariantCulture,FlowDirection.LeftToRight,
                new Typeface("Segoe UI Bold"),17,Brushes.White,VisualTreeHelper.GetDpi(this).PixelsPerDip);
            d.DrawText(text,center-new Vector(text.Width/2,text.Height/2));
        }
        if (key is P focus) d.DrawEllipse(null, new Pen(Paint("#078871"), 3), At(focus), r * 1.94, r * 1.94);
        if (Mark is P m) d.DrawEllipse(null, new Pen(Paint("#215FD0"), 3.2), At(m), r * 1.8, r * 1.8);
        if (hover is P hp && Click != null && !Locked && !Animating && B.Legal(hp))
        {
            d.PushOpacity(.42); Dot(d, At(hp), r, B.Turn); d.Pop();
        }
        if (HasMap)
        {
            d.DrawRoundedRectangle(Brushes.White, new Pen(grid, 2), Map, 12, 12);
            var a = Mini; d.DrawRectangle(paper, new Pen(grid, 1), a);
            double s = a.Width / B.W;
            foreach (var (p, c) in B.Stones) d.DrawEllipse(flat[c], null, new(a.X + p.X * s, a.Y + p.Y * s), 1.6, 1.6);
            a.Intersect(new Rect(a.X - x * s / Step, a.Y - y * s / Step, Width * s / Step, Height * s / Step));
            d.DrawRectangle(Paint("#30215FD0"), new Pen(flat[2], 2), a);
        }
        d.Pop();
    }
    P? key;
    void Enter()
    {
        var p = key ?? new P(B.W / 2, B.H / 2);
        if (!Locked && !Animating && B.Legal(p)) Click?.Invoke(p);
    }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key is Key.Enter or Key.Space) { Enter(); e.Handled = true; return; }
        if (e.Key is not (Key.Left or Key.Right or Key.Up or Key.Down)) return;
        var p = key ?? new P(B.W / 2, B.H / 2);
        var d = e.Key switch { Key.Left => new P(-1, 0), Key.Right => new P(1, 0), Key.Up => new P(0, -1), _ => new P(0, 1) };
        key = new(Math.Clamp(p.X + d.X, 0, B.W), Math.Clamp(p.Y + d.Y, 0, B.H));
        var v = At(key.Value);
        if (v.X < 25 || v.X > Width - 25 || v.Y < 25 || v.Y > Height - 25 || (HasMap && Map.Contains(v))) Pan(new Point(Width / 2, Height / 2) - v);
        e.Handled = true; InvalidateVisual();
    }
    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnGotKeyboardFocus(e); key ??= new P(B.W / 2, B.H / 2); InvalidateVisual();
    }
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e) { base.OnLostKeyboardFocus(e); key = null; InvalidateVisual(); }
    protected override System.Windows.Automation.Peers.AutomationPeer OnCreateAutomationPeer() => new PaperPeer(this);
    class PaperPeer(Paper owner) : System.Windows.Automation.Peers.FrameworkElementAutomationPeer(owner), System.Windows.Automation.Provider.IInvokeProvider
    {
        protected override string GetClassNameCore() => "Paper";
        public override object? GetPattern(System.Windows.Automation.Peers.PatternInterface type) => type == System.Windows.Automation.Peers.PatternInterface.Invoke ? this : base.GetPattern(type);
        public void Invoke() => owner.Dispatcher.InvokeAsync(owner.Enter);
    }
}


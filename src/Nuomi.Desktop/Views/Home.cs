using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Input;
using Avalonia.Automation;
using static Nuomi.Art;
using ShapePath = Avalonia.Controls.Shapes.Path;

namespace Nuomi;

internal sealed class Dial : Control
{
    static readonly string[] data ={
            "M50,16 C6,16 6,116 50,116 C94,116 94,16 50,16 Z",
            "M27,37 L54,17 V115 M27,115 H81",
            "M20,36 C35,5 85,13 77,47 Q74,63 20,112 V115 H82",
            "M20,25 Q38,12 61,18 C84,23 83,54 50,63 C94,60 93,114 53,116 Q32,118 18,105",
            "M68,114 V18 H58 L14,84 H86",
            "M79,18 H29 L23,62 C93,37 99,117 50,116 Q30,116 18,106",
            "M68,16 C16,22 0,110 46,116 C91,122 95,47 46,57 Q25,61 20,77",
            "M16,18 H83 L39,115",
            "M51,63 C10,63 12,16 50,16 C88,16 89,63 51,63 C8,63 7,116 50,116 C93,116 92,63 51,63 Z",
            "M31,116 C83,110 100,22 54,16 C9,10 5,85 54,75 Q75,71 80,55"
        };
    static readonly Geometry[] glyphs = Array.ConvertAll(data, Geometry.Parse);
    readonly IBrush Coffee;
    readonly Pen Stroke;
    public Dial(bool peach)
    {
        Coffee = peach ? Brush("68505F") : Fade("7A3912", "562006");
        Stroke = new Pen(Coffee, peach ? 28 : 32, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
    }
    string value = "";
    public void Set(string next)
    {
        if (value == next)
            return;
        value = next;
        AutomationProperties.SetName(this, value.Contains(':') ? "剩余 " + value : value);
        InvalidateVisual();
    }
    public override void Render(DrawingContext d)
    {
        if (value.Length == 0)
            return;
        double width = value.Length * 105 - (value.Contains(':') ? 62 : 0);
        double k = Math.Min(Bounds.Width / width, Bounds.Height / 132);
        using var origin = d.PushTransform(Matrix.CreateScale(k, k) * Matrix.CreateTranslation((Bounds.Width - width * k) * .5, (Bounds.Height - 132 * k) * .5));
        double x = 0;
        foreach (char ch in value)
        {
            if (ch == ':')
            {
                foreach (int y in new[] { 40, 91 })
                    d.DrawEllipse(Coffee, null, new Point(x + 20, y), 15.5, 15.5);
                x += 43;
                continue;
            }
            using (d.PushTransform(Matrix.CreateTranslation(x, 0)))
                d.DrawGeometry(null, Stroke, glyphs[ch - '0']);
            x += 105;
        }
    }
}

internal sealed partial class Home : Viewbox
{
    internal const int PanelWidth = 295, PanelHeight = 383;
    public Action ToggleReminders, ToggleTimer, Now;
    public Action<int, int> Changed;
    readonly Canvas sheet = new() { Width = 864, Height = 1120, UseLayoutRounding = false };
    readonly Dial dial;
    readonly bool peach;
    readonly PeachSprite sleeper;
    readonly PawProgress progress;
    readonly Button reminders, interval, length, timerCat;
    Phase displayedPhase = Phase.Focus;
    readonly TextBlock status = Text("", 76);
    readonly Border warning;
    TimeEditor editor;
    int minutes, seconds;
    public Home(Action hide, int m, int s, bool peach = false)
    {
        this.peach = peach;
        dial = new Dial(peach);
        minutes = m;
        seconds = s;
        Stretch = Stretch.Uniform;
        Child = sheet;
        if (peach)
        {
            status.Foreground = Brush("70576A");
            (sleeper, progress, interval, length, reminders) = BuildPeach(hide);
        }
        else
        {
            Place(sheet, new Cover { Effect = new DropShadowEffect { BlurRadius = 22, OffsetX = 0, OffsetY = 8, Color = Color.FromArgb(72, 148, 65, 19) } }, 0, 0, 864, 1120);
            Place(sheet, Candy("", 35, null, hide, "收起面板"), 658, 117, 80, 80);
            Place(sheet, dial, 198, 464, 476, 145);
            Place(sheet, Label(status), 198, 480, 476, 120);
            interval = Row(true, 643);
            length = Row(false, 752);
            reminders = Place(sheet, Candy("取消提醒", 44, false, ChangeReminders), 112, 875, 311, 112);
            Place(sheet, Candy("立即提醒", 44, true, () => { CloseEditor(); Now(); }), 438, 875, 311, 112);
        }
        timerCat = BuildTimerCat();
        warning = Place(sheet, Label(Text("设置无法读写，本次修改仅临时生效", 21, "BA352B")), 122, peach ? 1037 : 988, 620, 30);
        warning.IsVisible = false;
        UpdateLabels();
        AddHandler(PointerPressedEvent, (_, e) =>
        {
            if (editor is { Inline: false } && !editor.Bounds.Contains(e.GetPosition(sheet)))
                CloseEditor();
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
    }
    public void Warn() => warning.IsVisible = true;
    public bool CloseEditor(bool animate = true)
    {
        if (editor == null)
            return false;
        bool inline = editor.Inline;
        editor.Stop();
        sheet.Children.Remove(editor);
        editor = null;
        timerCat.IsVisible = true;
        if (inline)
            ShowDashboard(animate);
        return true;
    }
    CandyButton Candy(string text, double size, bool? accent, Action click, string name = null)
        => Art.Candy(text, size, accent, click, name, peach);
    internal static ShapePath Icon(string path, int thickness, string color) => new()
    {
        Data = Geometry.Parse(path),
        Stroke = Brush(color),
        StrokeThickness = thickness,
        StrokeLineCap = PenLineCap.Round,
        StrokeJoin = PenLineJoin.Round,
        IsHitTestVisible = false
    };
    Button Row(bool gap, int y)
    {
        var text = gap ? "提醒间隔" : "休息时长";
        Place(sheet, new Border
        {
            Background = Fade("FFFAF3", "FFEAD6"),
            CornerRadius = new(36),
            BorderThickness = new(2),
            BorderBrush = Fade("FFFFFF", "FBC596"),
            Effect = Shadow(7, 14)
        }, 116, y, 628, 91);
        var path = gap ? "M23,5 C0,5 15,30 4,36 H42 C31,30 46,5 23,5 Z M18,40 Q23,48 28,40 M23,1 V5" :
            "M7,2 H40 M7,45 H40 M10,2 C10,20 20,16 21,24 C20,30 10,30 10,45 M37,2 C37,20 27,16 26,24 C27,30 37,30 37,45";
        Place(sheet, Icon(path, 5, "EF8A12"), 148, y + 22, 48, 51);
        Place(sheet, Label(Text(text, 41)), 203, y + 14, 190, 67);
        Place(sheet, Candy("", 30, null, () => Choose(gap), text), 116, y, 628, 91);
        var button = Place(sheet, Candy("", 39, false, () => Choose(gap), text + "选项"), 458, y + 16, 267, 58);
        Place(sheet, Icon("M2,3 L12,14 L22,3", 5, "582509"), 679, y + 37, 29, 21);
        return button;
    }
    void UpdateLabels()
    {
        interval.Content = minutes + (peach ? " 分钟" : " 分钟   ");
        length.Content = Duration(seconds) + (peach ? "" : "   ");
    }
    public static string Duration(int n) => n % 60 == 0 ? n / 60 + " 分钟" : n + " 秒";
    public static string Format(int n) => $"{n / 60:00}:{n % 60:00}";
    public void Refresh(BreakClock clock, long now)
    {
        bool quiet = clock.State == Phase.Quiet;
        displayedPhase = clock.State;
        reminders.Content = clock.RemindersOff ? "恢复提醒" : "取消提醒";
        dial.IsVisible = !clock.RemindersOff && !quiet;
        status.Text = clock.RemindersOff ? "提醒已取消" : quiet ? "勿扰中" : "";
        UpdateTimerCat();
        if (peach)
        {
            defaultFrame = clock.RemindersOff || clock.TimerPaused || quiet ? 49 : PeachMotion.Dream(now * .001, true);
            DrawKitty();
            progress.Update(quiet ? 1 : clock.RemindersOff ? 0 : clock.Progress(now));
        }
        if (!dial.IsVisible)
            return;
        int n = clock.SecondsLeft(now);
        dial.Set(Format(n));
        var info = clock.TimerPaused ? "计时已暂停，点小猫继续" : DateTime.Now.AddSeconds(n).ToString("HH:mm") + " 提醒";
        if (!Equals(ToolTip.GetTip(dial), info))
            ToolTip.SetTip(dial, info);
    }
    void Choose(bool gap)
    {
        CloseEditor();
        void Commit(int value)
        {
            if (gap)
                minutes = value;
            else
                seconds = value;
            CloseEditor();
            UpdateLabels();
            Changed(minutes, seconds);
            if (peach)
                React(doze: false);
        }
        editor = new TimeEditor(gap, gap ? minutes : seconds, peach, Commit, () => CloseEditor());
        timerCat.IsVisible = false;
        if (peach)
        {
            Place(sheet, editor, 0, 390, 864, 652);
            ShowEditor();
        }
        else
            Place(sheet, editor, 118, gap ? 310 : 418, 626, 316);
        editor.Ready();
    }
}

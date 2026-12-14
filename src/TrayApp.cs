using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace DeskNest
{
    enum TrayStage
    {
        Starting,
        Idle,
        Analyzing,
        Ready,
        Checking,
        Preview,
        Applying,
        Done,
        Restored,
        Undoing,
        Error
    }

    sealed class AnalysisProgress : ProgressBar
    {
        internal AnalysisProgress()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer |
                         ControlStyles.AllPaintingInWmPaint,
                     true);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Color.White);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float radius = (Height - 1) / 2f;
            using (var line = new Pen(Color.FromArgb(228, 236, 248), Height - 1))
            {
                line.StartCap = line.EndCap = LineCap.Round;
                g.DrawLine(line, radius, radius, Width - radius - 1, radius);
                if (Value > 0)
                {
                    line.Color = Color.FromArgb(26, 99, 216);
                    g.DrawLine(line, radius, radius, radius + (Width - Height) * Value / 100f, radius);
                }
            }
        }
    }
    sealed class TrayPopup : Form
    {
        internal readonly Button Primary = new Button();
        internal readonly LinkLabel Details = new LinkLabel();
        internal readonly Button Undo = new Button(), Minimize = new Button();
        internal readonly ProgressBar Progress = new AnalysisProgress();
        internal readonly Label State = new Label(), Percent = new Label();
        readonly Label mode = new Label();
        readonly float scale;
        internal event Action EscapePressed;
        readonly bool testing;
        static readonly Color Blue = Color.FromArgb(26, 99, 216);
        internal TrayPopup(bool qa)
        {
            testing = qa;
            Text = Ui.T("DeskNest · 桌面小窝");
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = Color.White;
            KeyPreview = true;
            Font = new Font("Microsoft YaHei UI", 9.5F);
            ForeColor = Color.FromArgb(27, 37, 56);
            using (var g = CreateGraphics()) scale = g.DpiX / 96f;
            var logo =
                new PictureBox { SizeMode = PictureBoxSizeMode.Zoom,
                                 Image = Icon.ExtractAssociatedIcon(Application.ExecutablePath).ToBitmap() };
            logo.SetBounds(U(20), U(19), U(25), U(25));
            var title = new Label { Text = Ui.Index == 0 ? "桌面小窝" : "DeskNest",
                                    Font = new Font(Font.FontFamily, 12F, FontStyle.Bold),
                                    TextAlign = ContentAlignment.MiddleLeft };
            title.SetBounds(U(52), U(16), U(142), U(30));
            mode.TextAlign = ContentAlignment.MiddleRight;
            mode.Font = new Font(Font.FontFamily, 9F);
            mode.SetBounds(U(190), U(18), U(80), U(26));
            State.TextAlign = ContentAlignment.MiddleLeft;
            State.SetBounds(U(19), U(57), U(196), U(29));
            Details.Text = Ui.T("查看详情");
            Details.TextAlign = ContentAlignment.MiddleRight;
            Details.SetBounds(U(218), U(57), U(82), U(29));
            Percent.TextAlign = ContentAlignment.MiddleRight;
            Percent.ForeColor = Blue;
            Percent.SetBounds(U(227), U(57), U(73), U(29));
            Progress.SetBounds(U(21), U(101), U(278), U(10));
            Progress.AccessibleName = Ui.T("桌面分析进度");
            Progress.Style = ProgressBarStyle.Continuous;
            foreach (var button in new[] { Primary, Undo })
            {
                button.FlatStyle = FlatStyle.Flat;
                button.FlatAppearance.BorderSize = 0;
                button.Cursor = Cursors.Hand;
                button.UseVisualStyleBackColor = false;
                button.Font = new Font(Font.FontFamily, 10.5F, FontStyle.Bold);
            }
            Primary.ForeColor = Color.White;
            Primary.BackColor = Blue;
            Undo.Text = Ui.T("一键恢复");
            Undo.TabIndex = 1;
            Details.LinkBehavior = LinkBehavior.HoverUnderline;
            Details.LinkColor = Blue;
            Details.ActiveLinkColor = Color.Navy;
            Minimize.Text = "−";
            Minimize.AccessibleName = Ui.T("隐藏到托盘");
            Minimize.Cursor = Cursors.Hand;
            Minimize.Font = new Font("Segoe UI", 14F);
            Minimize.FlatStyle = FlatStyle.Flat;
            Minimize.FlatAppearance.BorderSize = 0;
            Minimize.BackColor = Color.White;
            Minimize.ForeColor = Color.FromArgb(86, 99, 122);
            Minimize.SetBounds(U(276), U(15), U(29), U(30));
            Minimize.Click += (s, e) => Hide();
            Controls.AddRange(new Control[] { logo, title, mode, State, Details, Percent, Progress, Primary,
                                              Undo, Minimize });
            KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape && EscapePressed != null)
                {
                    e.SuppressKeyPress = true;
                    EscapePressed();
                }
            };
            FormClosing += (s, e) =>
            {
                if (e.CloseReason == CloseReason.UserClosing)
                {
                    e.Cancel = true;
                    Hide();
                }
            };
        }
        int U(int v)
        {
            return (int)Math.Round(v * scale);
        }
        static Region Rounded(int w, int h, int radius)
        {
            using (var p = new GraphicsPath())
            {
                int d = radius * 2;
                p.AddArc(0, 0, d, d, 180, 90);
                p.AddArc(w - d, 0, d, d, 270, 90);
                p.AddArc(w - d, h - d, d, d, 0, 90);
                p.AddArc(0, h - d, d, d, 90, 90);
                p.CloseFigure();
                return new Region(p);
            }
        }
        protected override bool ShowWithoutActivation
        {
            get {
                return testing;
            }
        }
        protected override CreateParams CreateParams
        {
            get {
                var c = base.CreateParams;
                c.ClassStyle |= 0x20000;
                return c;
            }
        }
        internal void SetPercent(int value)
        {
            Progress.Value = Math.Max(0, Math.Min(100, value));
            Progress.Invalidate();
            Percent.Text = Progress.Value + "%";
        }
        void SizeButton(Button button, int x, int width)
        {
            if (button.Width == U(width) && button.Height == U(43))
                return;
            button.SetBounds(U(x), U(98), U(width), U(43));
            button.Region = Rounded(button.Width, button.Height, U(7));
        }
        internal void Display(string message, string button, bool full, bool details, bool pair, bool apply,
                              bool restore, int percent, bool busy, bool error)
        {
            bool analyzing = percent >= 0;
            var size = new Size(U(320), U(analyzing ? 138 : 161));
            if (ClientSize != size)
            {
                ClientSize = size;
                Region = Rounded(Width, Height, U(12));
            }
            DockCorner();
            mode.Text = full ? Ui.T("全面模式") : Ui.T("保守模式");
            mode.ForeColor = full ? Color.FromArgb(167, 80, 9) : Color.FromArgb(96, 107, 125);
            State.Text = message;
            State.ForeColor = error  ? Color.FromArgb(174, 54, 32)
                              : busy ? ForeColor
                                     : Color.FromArgb(15, 119, 89);
            Details.Visible = details;
            Details.TabIndex = 2;
            if (analyzing)
                SetPercent(percent);
            Progress.Visible = Percent.Visible = analyzing;
            Primary.Text = button;
            Primary.AccessibleName = button;
            Primary.Enabled = !busy && (!pair || apply);
            Primary.Visible = !analyzing;
            SizeButton(Primary, 20, pair ? 135 : 280);
            SizeButton(Undo, 165, 135);
            Primary.BackColor = Primary.Enabled ? Blue : Color.FromArgb(235, 239, 245);
            Undo.Enabled = restore && !busy;
            Undo.Visible = pair;
            Undo.BackColor = Undo.Enabled ? Color.FromArgb(224, 237, 255) : Color.FromArgb(235, 239, 245);
            Undo.ForeColor = Blue;
            AccessibleDescription = message;
        }
        string monitor;
        internal void DockCorner()
        {
            var screen = Screen.AllScreens.FirstOrDefault(s => s.DeviceName == monitor) ?? Screen.PrimaryScreen;
            var work = screen.WorkingArea;
            Location = new Point(Math.Max(work.Left, work.Right - Width - U(12)),
                                 Math.Max(work.Top, work.Bottom - Height - U(12)));
        }
        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if ((m.Msg == 0x007E || m.Msg == 0x001A || m.Msg == 0x02E0) && IsHandleCreated && !IsDisposed)
                BeginInvoke(new Action(() =>
                                       {
                                           if (!IsDisposed)
                                               DockCorner();
                                       }));
        }
        internal void OpenDocked(Screen screen)
        {
            monitor = screen.DeviceName;
            DockCorner();
            Show();
            if (!testing)
                Activate();
        }
        internal void SaveImage(string path)
        {
            using (var b = new Bitmap(Width, Height))
            {
                DrawToBitmap(b, ClientRectangle);
                b.Save(path);
            }
        }
    }

    sealed class DesktopMarks : Form
    {
        const int EscapeId = 0x4D31;
        internal readonly SnapshotRecord Record;
        internal readonly MoveRecord Suggestion;
        readonly int index, total;
        internal bool EscapeRegistered;
        internal event Action Escaped;
        [DllImport("user32.dll")]
        static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);
        [DllImport("user32.dll")]
        static extern bool UnregisterHotKey(IntPtr window, int id);
        [DllImport("user32.dll")]
        static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern int GetClassName(IntPtr window, StringBuilder name, int length);
        internal DesktopMarks(SnapshotRecord record, MoveRecord move, int index, int total)
        {
            Record = record;
            Suggestion = move;
            this.index = index;
            this.total = total;
            Text = Ui.T("桌面小窝 · 临时位置标记");
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Bounds = SystemInformation.VirtualScreen;
            BackColor = Color.Fuchsia;
            TransparencyKey = Color.Fuchsia;
            DoubleBuffered = true;
            Font = new Font("Microsoft YaHei UI", 9F);
        }
        protected override bool ShowWithoutActivation
        {
            get {
                return true;
            }
        }
        protected override CreateParams CreateParams
        {
            get {
                var value = base.CreateParams;
                value.ExStyle |= 0x080800A0;
                return value;
            }
        }
        internal bool IsClickThrough
        {
            get {
                return (CreateParams.ExStyle & 0x08000020) == 0x08000020;
            }
        }
        internal void ArmEscape()
        {
            EscapeRegistered = RegisterHotKey(Handle, EscapeId, 0x4000, 0x1B);
        }
        internal void Disarm()
        {
            if (EscapeRegistered)
            {
                UnregisterHotKey(Handle, EscapeId);
                EscapeRegistered = false;
            }
        }
        protected override void Dispose(bool disposing)
        {
            Disarm();
            base.Dispose(disposing);
        }
        protected override void WndProc(ref Message message)
        {
            if (message.Msg == 0x0312 && message.WParam.ToInt32() == EscapeId)
            {
                if (Escaped != null)
                    Escaped();
                return;
            }
            base.WndProc(ref message);
        }
        internal static bool DesktopIsForeground()
        {
            var name = new StringBuilder(128);
            GetClassName(GetForegroundWindow(), name, name.Capacity);
            return new[] { "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd" }.Contains(
                name.ToString());
        }
        internal Rectangle Cell(int x, int y)
        {
            var screen = Record.Screens.Single(s => s.Number == Suggestion.Screen);
            int offsetX = screen.OriginX - (screen.Left - Record.Screens.Min(s => s.Left));
            int offsetY = screen.OriginY - (screen.Top - Record.Screens.Min(s => s.Top));
            return new Rectangle(x - offsetX, y - offsetY, Record.Native.SpacingX, Record.Native.SpacingY);
        }
        internal Rectangle InformationBox()
        {
            var screen = Record.Screens.Single(s => s.Number == Suggestion.Screen);
            int columns = Math.Min(4, screen.Columns), left = screen.Left - Record.Screens.Min(s => s.Left),
                top = screen.Top - Record.Screens.Min(s => s.Top);
            var starts = Enumerable.Range(1, Math.Max(1, screen.Columns - columns + 1))
                             .OrderBy(c => Math.Abs(c + columns / 2.0 - screen.Columns / 2.0));
            foreach (int row in Enumerable.Range(1, screen.Rows))
                foreach (int col in starts)
                {
                    bool occupied = Record.Items.Any(i => i.Screen == Suggestion.Screen && i.Row == row &&
                                                          i.Column >= col && i.Column < col + columns);
                    if (occupied || (Suggestion.ToRow == row && Suggestion.ToColumn >= col &&
                                     Suggestion.ToColumn < col + columns))
                        continue;
                    return new Rectangle(left + (col - 1) * Record.Native.SpacingX + 8,
                                         top + (row - 1) * Record.Native.SpacingY + 8,
                                         columns * Record.Native.SpacingX - 16, Record.Native.SpacingY - 16);
                }
            return Rectangle.Empty;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            PaintMarks(e.Graphics);
        }
        internal void PaintMarks(Graphics graphics)
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var original = Cell(Suggestion.FromX, Suggestion.FromY);
            var target = Cell(Suggestion.ToX, Suggestion.ToY);
            original.Inflate(-5, -5);
            target.Inflate(-5, -5);
            using (var orange = new Pen(Color.FromArgb(215, 115, 25), 3))
            {
                orange.DashStyle = DashStyle.Dash;
                graphics.DrawRectangle(orange, original);
            }
            using (var blue = new Pen(Color.FromArgb(23, 102, 220), 3)) graphics.DrawRectangle(blue, target);
            var label = target;
            label.Inflate(-5, -5);
            TextRenderer.DrawText(graphics,
                                  Ui.T("建议空格\nR") + Suggestion.ToRow.ToString("D2") + "C" +
                                      Suggestion.ToColumn.ToString("D2"),
                                  Font, label, Color.FromArgb(23, 102, 220), Color.White,
                                  TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                                      TextFormatFlags.WordBreak);
            var box = InformationBox();
            if (box.IsEmpty)
                return;
            using (var brush = new SolidBrush(Color.White)) graphics.FillRectangle(brush, box);
            using (var border = new Pen(Color.FromArgb(195, 206, 220))) graphics.DrawRectangle(border, box);
            box.Inflate(-14, -10);
            string text = Ui.T("第 ") + (index + 1) + " / " + total + Ui.T(" 项 · 只读预览\n") +
                          Suggestion.Name + Ui.T("\n原位 R") + Suggestion.FromRow.ToString("D2") + "C" +
                          Suggestion.FromColumn.ToString("D2") + Ui.T(" → 建议 R") +
                          Suggestion.ToRow.ToString("D2") + "C" + Suggestion.ToColumn.ToString("D2") +
                          Ui.T("\nEsc 清除 · 点击托盘") +
                          (index + 1 == total ? Ui.T("结束预览") : Ui.T("查看下一项"));
            TextRenderer.DrawText(graphics, text, Font, box, Color.FromArgb(40, 49, 65),
                                  TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis);
        }
    }

    sealed class TrayApp : ApplicationContext
    {
        internal bool SwitchLanguage;
        internal readonly ToolStripMenuItem language = new ToolStripMenuItem("Language · 语言");
        internal readonly TrayPopup Popup;
        readonly NotifyIcon tray;
        readonly ContextMenuStrip menu = new ContextMenuStrip();
        readonly CancellationTokenSource cancellation = new CancellationTokenSource();
        readonly System.Windows.Forms.Timer watch = new System.Windows.Forms.Timer { Interval = 900 };
        readonly LayoutEngine engine;
        readonly Func<SnapshotRecord> simulatedCapture;
        List<string> CheckCurrent(SnapshotRecord record)
        {
            if (!testing)
                return Collector.CheckCurrent(record);
            return DesktopLayoutNative.Desktop.Same(record.Native, simulatedCapture().Native)
                       ? new List<string>()
                       : new List<string> { "模拟布局已变化" };
        }
        readonly bool testing;
        readonly ToolStripMenuItem full, conservative, details, exit, again;
        internal TrayStage Stage = TrayStage.Idle;
        internal SnapshotRecord Record;
        internal List<MoveRecord> Plan = new List<MoveRecord>(), Moves = new List<MoveRecord>();
        internal DesktopMarks Marks;
        internal int Index = -1;
        internal Task Pending = Task.FromResult(0);
        internal MainForm Viewer;
        internal string Note = Ui.T("准备就绪");
        internal string ErrorText = "";
        bool checking, exiting, disposed, comprehensive, canUndo;
        int percent;
        internal bool Busy
        {
            get {
                return Stage == TrayStage.Starting || Stage == TrayStage.Analyzing ||
                       Stage == TrayStage.Checking || Stage == TrayStage.Applying || Stage == TrayStage.Undoing;
            }
        }
        bool CanApply
        {
            get {
                return Stage == TrayStage.Ready && Moves.Count > 0 && Record.Native.AutoArrangeHResult == 1 &&
                       Analysis.GridValid(Record);
            }
        }
        internal TrayApp(LayoutEngine simulated = null, Func<SnapshotRecord> read = null)
        {
            simulatedCapture = read;
            testing = simulated != null;
            engine = simulated ?? new LayoutEngine();
            Popup = new TrayPopup(testing);
            Popup.Primary.Click += (s, e) =>
            {
                if (!Busy)
                    Pending = Advance();
            };
            Popup.Details.LinkClicked += (s, e) => OpenDetails();
            Popup.Undo.Click += (s, e) =>
            {
                if (!Busy && canUndo)
                    Pending = Change(true);
            };
            Popup.EscapePressed += EndPreview;
            details = new ToolStripMenuItem(Ui.T("查看详情"), null, (s, e) => OpenDetails());
            again = new ToolStripMenuItem(Ui.T("重新分析"), null,
                                          (s, e) =>
                                          {
                                              if (!Busy)
                                              {
                                                  OpenPopup();
                                                  Pending = Analyze();
                                              }
                                          });
            conservative = new ToolStripMenuItem(Ui.T("保守优化"), null, (s, e) => SetMode(false));
            full = new ToolStripMenuItem(Ui.T("全面优化（统计首层文件类型）"), null, (s, e) => SetMode(true));
            exit = new ToolStripMenuItem(Ui.T("退出"), null, (s, e) => ExitThread());
            menu.Font = Popup.Font;
            for (int k = 0; k < Ui.Labels.Length; k++)
            {
                int locale = k;
                var option = new ToolStripMenuItem(Ui.Labels[k]) { Checked = Ui.Index == k };
                option.Click += (s, e) =>
                {
                    if (Busy || locale == Ui.Index)
                        return;
                    try
                    {
                        Ui.Save(locale);
                        SwitchLanguage = true;
                        ExitThread();
                    }
                    catch (Exception ex)
                    {
                        Fail(Ui.T("无法打开记录"), ex);
                    }
                };
                language.DropDownItems.Add(option);
            }
            menu.Items.AddRange(new ToolStripItem[] {
                details, again, new ToolStripSeparator(), conservative, full, language,
                new ToolStripSeparator(),
                new ToolStripMenuItem(Ui.T("打开记录目录"), null, (s, e) => OpenRecords()),
                new ToolStripMenuItem(Ui.T("关于 DeskNest"), null, (s, e) => About()), exit
            });
            tray = new NotifyIcon { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath),
                                    Text = Ui.T("DeskNest · 桌面小窝"), ContextMenuStrip = menu,
                                    Visible = !testing };
            tray.MouseClick += (s, e) =>
            {
                if (e.Button == MouseButtons.Left)
                    OpenPopup();
            };
            watch.Tick += async (s, e) => await Watch();
            Stage = TrayStage.Starting;
            Render();
            Popup.Shown += (s, e) =>
            { Pending = Initialize(); };
            if (!testing)
                Popup.OpenDocked(Screen.PrimaryScreen);
        }
        async Task Initialize()
        {
            try
            {
                await Task.Run(() => engine.Remember(testing ? simulatedCapture() : Collector.Capture()));
                if (exiting)
                    return;
                Stage = TrayStage.Idle;
                Render();
            }
            catch (Exception ex)
            {
                Fail(Ui.T("初始记录未完成"), ex);
            }
        }
        void RefreshHistory()
        {
            canUndo = engine.CanUndo && (Record == null || Record.Native.AutoArrangeHResult == 1);
        }
        internal void SetMode(bool value)
        {
            if (Busy)
                return;
            if (value != comprehensive)
            {
                ClearMarks();
                CloseViewer();
                Record = null;
                Plan.Clear();
                Moves.Clear();
                comprehensive = value;
                Stage = TrayStage.Idle;
                Note = Ui.T("模式已切换");
                ErrorText = "";
            }
            OpenPopup();
        }
        internal void OpenPopup()
        {
            Render();
            Popup.OpenDocked(Screen.FromPoint(Cursor.Position));
        }
        void Render()
        {
            bool show = Record != null || ErrorText.Length > 0;
            bool error = Stage == TrayStage.Error;
            string status = Note, button = error ? Ui.T("重新分析") : Ui.T("开始分析");
            switch (Stage)
            {
            case TrayStage.Starting:
                status = Ui.T("正在记录当前布局");
                break;
            case TrayStage.Analyzing:
                status = Ui.T("正在分析桌面");
                button = "";
                break;
            case TrayStage.Ready:
                status = CanApply                                ? Ui.T("分析完成")
                         : !Analysis.GridValid(Record)           ? Ui.T("格子未对齐，已保留原位")
                         : Record.Native.AutoArrangeHResult != 1 ? Ui.T("自动排列已开启")
                                                                 : Ui.T("暂无调整建议");
                button = Ui.T("一键优化");
                break;
            case TrayStage.Checking:
                status = Ui.T("复核桌面位置");
                button = Ui.T("正在检查…");
                break;
            case TrayStage.Preview:
                status = Ui.T("桌面预览 ") + (Index + 1) + " / " + Moves.Count;
                button = Index + 1 < Moves.Count ? Ui.T("查看下一项") : Ui.T("结束预览");
                break;
            case TrayStage.Applying:
                status = Ui.T("正在备份并调整图标");
                button = Ui.T("正在优化…");
                break;
            case TrayStage.Undoing:
                status = Ui.T("正在核对上次布局");
                button = Ui.T("正在恢复…");
                break;
            case TrayStage.Done:
                status = Ui.T("优化完成");
                button = Ui.T("开始分析");
                break;
            case TrayStage.Restored:
                status = Ui.T("已恢复上次布局");
                button = Ui.T("开始分析");
                break;
            }
            details.Enabled = show && !Busy && Stage != TrayStage.Preview;
            conservative.Checked = !comprehensive;
            full.Checked = comprehensive;
            language.Enabled = again.Enabled = conservative.Enabled = full.Enabled = !Busy;
            exit.Enabled = Stage != TrayStage.Applying && Stage != TrayStage.Undoing;
            bool pair = Stage == TrayStage.Ready || Stage == TrayStage.Done || Stage == TrayStage.Restored;
            Popup.Display(status, button, comprehensive, details.Enabled, pair,
                          Stage != TrayStage.Ready || CanApply, canUndo,
                          Stage == TrayStage.Analyzing ? percent : -1, Busy, error);
        }
        internal Task Advance()
        {
            if (exiting || Busy)
                return Task.FromResult(0);
            if (CanApply)
                return Change(false);
            if (Stage == TrayStage.Preview)
                return PreviewNext();
            return Analyze();
        }
        internal async Task Analyze()
        {
            if (Busy)
                return;
            ClearMarks();
            CloseViewer();
            Record = null;
            Moves.Clear();
            Plan.Clear();
            ErrorText = "";
            Stage = TrayStage.Analyzing;
            percent = 0;
            Render();
            var progress = new Progress<int>(value =>
                                             {
                                                 if (exiting || Stage != TrayStage.Analyzing || value < percent)
                                                     return;
                                                 percent = value;
                                                 Popup.SetPercent(value);
                                             });
            Action<int> report = ((IProgress<int>)progress).Report;
            var token = cancellation.Token;
            try
            {
                var r = await Task.Run(() => testing ? simulatedCapture()
                                                     : Collector.Capture(report, comprehensive));
                if (exiting)
                    return;
                await Task.Run(() =>
                               {
                                   engine.Remember(r);
                                   if (testing)
                                       Collector.Analyze(r, report);
                                   else
                                       Collector.Enrich(r, report, token);
                               });
                if (exiting)
                    return;
                var result = await Task.Run(() =>
                                            {
                                                var all = Analysis.Plan(r);
                                                report(94);
                                                var issues = CheckCurrent(r);
                                                if (!r.PositionsStable || issues.Count > 0)
                                                    throw new InvalidOperationException(
                                                        Ui.T("分析期间桌面发生了变化，请重新分析。"));
                                                report(98);
                                                return all;
                                            });
                if (exiting)
                    return;
                Popup.SetPercent(100);
                LoadReady(r, result);
            }
            catch (Exception ex)
            {
                Fail(Ui.T("分析未完成"), ex);
            }
        }
        internal void LoadReady(SnapshotRecord r, List<MoveRecord> all)
        {
            Record = r;
            Plan = all;
            Moves = all.Where(m => m.Selected && !m.Locked).ToList();
            Index = -1;
            Stage = TrayStage.Ready;
            RefreshHistory();
            Render();
        }
        internal async Task Change(bool undo)
        {
            if (Busy || exiting || (undo ? !canUndo : !CanApply))
                return;
            CloseViewer();
            ClearMarks();
            ErrorText = "";
            Stage = undo ? TrayStage.Undoing : TrayStage.Applying;
            Render();
            try
            {
                if (undo)
                    await Task.Run(() => engine.Undo());
                else
                    await Task.Run(() => engine.Optimize(Record, Plan));
                if (exiting)
                    return;
                if (undo)
                {
                    Record = null;
                    Moves.Clear();
                    Plan.Clear();
                    Stage = TrayStage.Restored;
                    Note = Ui.T("已恢复上次布局");
                }
                else
                    Stage = TrayStage.Done;
            }
            catch (Exception ex)
            {
                Fail(undo ? Ui.T("恢复已暂停") : Ui.T("优化未完成"), ex);
            }
            if (!exiting)
            {
                RefreshHistory();
                Render();
            }
        }
        internal async Task PreviewNext()
        {
            if (Busy || exiting || !(CanApply || Stage == TrayStage.Preview))
                return;
            if (Index + 1 >= Moves.Count)
            {
                EndPreview();
                return;
            }
            Stage = TrayStage.Checking;
            Render();
            try
            {
                var issues = await Task.Run(() => CheckCurrent(Record));
                if (exiting)
                    return;
                if (issues.Count != 0)
                    throw new InvalidOperationException(issues[0]);
                int next = Index + 1;
                ClearMarks();
                Index = next;
                Marks = new DesktopMarks(Record, Moves[Index], Index, Moves.Count);
                Marks.Escaped += EndPreview;
                Stage = TrayStage.Preview;
                RefreshMarksVisibility();
                Render();
                if (!testing)
                    watch.Start();
            }
            catch (Exception ex)
            {
                Fail(Ui.T("请重新分析"), ex);
            }
        }
        internal async Task Watch()
        {
            if (exiting || checking || Stage != TrayStage.Preview || Record == null)
                return;
            checking = true;
            var current = Marks;
            try
            {
                var snapshot = await Task.Run(() => testing ? simulatedCapture().Native
                                                            : DesktopLayoutNative.Desktop.Capture());
                if (exiting || Stage != TrayStage.Preview || current != Marks)
                    return;
                if (!DesktopLayoutNative.Desktop.Same(snapshot, Record.Native) ||
                    (!testing && !Collector.ScreensMatch(Record.Screens)))
                    throw new InvalidOperationException(Ui.T("图标或屏幕发生变化，旧方案已失效。"));
                RefreshMarksVisibility();
            }
            catch (Exception ex)
            {
                if (current == Marks)
                    Fail(Ui.T("请重新分析"), ex);
            }
            finally
            {
                checking = false;
            }
        }
        void RefreshMarksVisibility()
        {
            if (Marks == null)
                return;
            if (!testing && DesktopMarks.DesktopIsForeground())
            {
                if (!Marks.Visible)
                {
                    Marks.Show();
                    Marks.ArmEscape();
                    if (!Marks.EscapeRegistered)
                        tray.ShowBalloonTip(4000, Ui.T("结束预览"),
                                            Ui.T("Esc 已被占用。点击托盘可继续或结束预览。"), ToolTipIcon.Info);
                }
            }
            else
            {
                Marks.Disarm();
                Marks.Hide();
            }
        }
        void ClearMarks()
        {
            watch.Stop();
            Index = -1;
            if (Marks != null)
            {
                Marks.Dispose();
                Marks = null;
            }
        }
        internal void EndPreview()
        {
            if (Stage == TrayStage.Preview)
            {
                ClearMarks();
                Stage = TrayStage.Ready;
                Render();
            }
        }
        void Fail(string message, Exception ex)
        {
            if (exiting)
                return;
            ClearMarks();
            Stage = TrayStage.Error;
            Note = message;
            ErrorText = ex.Message;
            if (ex.InnerException != null)
                ErrorText += Environment.NewLine + ex.InnerException.Message;
            Render();
        }
        void CloseViewer()
        {
            if (Viewer != null && !Viewer.IsDisposed)
                Viewer.Close();
            Viewer = null;
        }
        internal void OpenDetails()
        {
            if (Busy || Stage == TrayStage.Preview)
                return;
            if (ErrorText.Length > 0)
            {
                if (!testing)
                    MessageBox.Show(Popup, ErrorText, Ui.T("桌面小窝 · 详情"), MessageBoxButtons.OK,
                                    MessageBoxIcon.Information);
                return;
            }
            if (Record == null)
                return;
            if (Viewer != null && !Viewer.IsDisposed)
            {
                Viewer.WindowState = FormWindowState.Normal;
                Viewer.Activate();
                return;
            }
            Viewer = new MainForm(testing);
            if (testing)
            {
                Viewer.ShowInTaskbar = false;
                Viewer.Opacity = 0;
            }
            Viewer.LoadRecord(Record, Plan, Stage == TrayStage.Done);
            Viewer.Optimize.Visible = Viewer.PreviewLink.Visible = CanApply;
            Viewer.Optimize.Click += (s, e) =>
            {
                if (CanApply)
                    Pending = Change(false);
            };
            Viewer.PreviewLink.Click += (s, e) =>
            {
                CloseViewer();
                Pending = PreviewNext();
            };
            Viewer.Show();
            if (!testing)
                Viewer.Activate();
        }
        static string ReadResource(string name)
        {
            using (var reader = new StreamReader(typeof(TrayApp).Assembly.GetManifestResourceStream(name)))
                return reader.ReadToEnd();
        }
        internal static string AboutText()
        {
            return ("DeskNest  " + Application.ProductVersion + Ui.T("\n创始人  @DENGYaqi\n\n") +
                ReadResource("NOTICE") + "\n" + ReadResource("LICENSE")).Replace("\r", "").Replace("\n", "\r\n");
        }
        void About()
        {
            using (var dialog = new Form {
                Text = Ui.T("关于 DeskNest"), Width = 720, Height = 480,
                StartPosition = FormStartPosition.CenterScreen, TopMost = true
            })
            {
                var terms = new TextBox { Dock = DockStyle.Fill, ReadOnly = true, Multiline = true,
                    ScrollBars = ScrollBars.Vertical, Text = AboutText() };
                dialog.Controls.Add(terms);
                terms.Select(0, 0);
                dialog.ShowDialog();
            }
        }
        void OpenRecords()
        {
            try
            {
                string path = Records.Root;
                Directory.CreateDirectory(path);
                Process.Start("explorer.exe", "\"" + path + "\"");
            }
            catch (Exception ex)
            {
                Fail(Ui.T("无法打开记录"), ex);
                OpenPopup();
            }
        }
        protected override void ExitThreadCore()
        {
            exiting = true;
            cancellation.Cancel();
            ClearMarks();
            CloseViewer();
            Popup.Hide();
            tray.Visible = false;
            base.ExitThreadCore();
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing && !disposed)
            {
                disposed = true;
                exiting = true;
                cancellation.Cancel();
                ClearMarks();
                CloseViewer();
                watch.Dispose();
                tray.Visible = false;
                tray.Dispose();
                menu.Dispose();
                Popup.Dispose();
                cancellation.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}

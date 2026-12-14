using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using DesktopLayoutNative;

namespace DeskNest
{
    public class DesktopBoard : Control
    {
        public SnapshotRecord Record;
        public List<MoveRecord> Moves;
        public bool Proposed;
        public int ScreenNumber = 1;
        public event Action<ItemRecord> ItemChosen;
        readonly ToolTip tips = new ToolTip();
        readonly Dictionary<string, Bitmap> icons = new Dictionary<string, Bitmap>();
        RectangleF area;
        float cellWidth, cellHeight;
        ScreenRecord screen;
        public DesktopBoard()
        {
            DoubleBuffered = true;
            BackColor = SystemColors.Window;
            Dock = DockStyle.Fill;
            AccessibleName = Ui.T("桌面格子预览");
            TabStop = true;
        }
        public void ResetImages()
        {
            foreach (var image in icons.Values)
                image.Dispose();
            icons.Clear();
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ResetImages();
                tips.Dispose();
            }
            base.Dispose(disposing);
        }
        MoveRecord DisplayedMove(ItemRecord item)
        {
            return Proposed && Moves != null
                       ? Moves.FirstOrDefault(m => m.Id == item.Id && m.Selected && !m.Locked &&
                                                   m.Status != Ui.T("保持原位"))
                       : null;
        }
        RectangleF Cell(int row, int column)
        {
            return new RectangleF(area.X + (column - 1) * cellWidth, area.Y + (row - 1) * cellHeight, cellWidth,
                                  cellHeight);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (Record == null)
            {
                TextRenderer.DrawText(g, Ui.T("先记录当前桌面，格子会在这里显示。"), Font, ClientRectangle,
                                      SystemColors.GrayText,
                                      TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }
            screen = Record.Screens.FirstOrDefault(s => s.Number == ScreenNumber) ?? Record.Screens.First();
            cellWidth = Math.Max(10, Math.Min((ClientSize.Width - 60f) / screen.Columns,
                                              (ClientSize.Height - 46f) / screen.Rows * Record.Native.SpacingX /
                                                  Record.Native.SpacingY));
            cellHeight = cellWidth * Record.Native.SpacingY / Record.Native.SpacingX;
            area = new RectangleF(46, 30, cellWidth * screen.Columns, cellHeight * screen.Rows);
            using (
                var small = new Font(
                    "Microsoft YaHei UI", 11, FontStyle.Regular,
                    GraphicsUnit.Pixel)) using (var textBrush =
                                                    new SolidBrush(
                                                        SystemColors
                                                            .ControlText)) using (var gridPen =
                                                                                      new Pen(Color.FromArgb(
                                                                                          80, 120, 130, 140)))
            {
                for (int col = 1; col <= screen.Columns; col++)
                    g.DrawString(col.ToString(), small, textBrush,
                                 area.X + (col - 1) * cellWidth + cellWidth / 2 - 6, 6);
                for (int row = 1; row <= screen.Rows; row++)
                    g.DrawString(row.ToString(), small, textBrush, 12,
                                 area.Y + (row - 1) * cellHeight + cellHeight / 2 - 6);
                for (int row = 1; row <= screen.Rows; row++)
                    for (int col = 1; col <= screen.Columns; col++)
                    {
                        var cell = Cell(row, col);
                        g.DrawRectangle(gridPen, cell.X, cell.Y, cell.Width, cell.Height);
                    }
                foreach (var item in Record.Items.Where(i => i.Screen == screen.Number))
                {
                    var move = DisplayedMove(item);
                    int row = move == null ? item.Row : move.ToRow,
                        column = move == null ? item.Column : move.ToColumn;
                    var box = Cell(row, column);
                    box.Inflate(-3, -3);
                    using (var fill = new SolidBrush(Color.FromArgb(216, SystemColors.Window)))
                        g.FillRectangle(fill, box);
                    if (move != null)
                        using (var pen = new Pen(Color.RoyalBlue, 2))
                        {
                            g.DrawRectangle(pen, box.X, box.Y, box.Width, box.Height);
                            var original = Cell(item.Row, item.Column);
                            pen.DashStyle = DashStyle.Dash;
                            g.DrawRectangle(pen, original.X + 3, original.Y + 3, original.Width - 6,
                                            original.Height - 6);
                        }
                    g.DrawString("R" + row + "C" + column, small, textBrush, box.X + 3, box.Y + 2);
                    Bitmap icon = null;
                    if (!icons.TryGetValue(item.Id, out icon))
                    {
                        if (!string.IsNullOrEmpty(item.IconPng))
                            try
                            {
                                using (var stream = new MemoryStream(Convert.FromBase64String(
                                           item.IconPng))) using (var image = Image.FromStream(stream)) icon =
                                    new Bitmap(image);
                            }
                            catch
                            {
                            }
                        if (icon == null)
                            icon = SystemIcons.Application.ToBitmap();
                        icons[item.Id] = icon;
                    }
                    float size = Math.Max(14, Math.Min(40, cellHeight * 0.36f));
                    g.DrawImage(icon, box.X + (box.Width - size) / 2, box.Y + 18, size, size);
                    var label = new RectangleF(box.X + 2, box.Y + 20 + size, box.Width - 4,
                                               Math.Max(15, box.Height - size - 22));
                    using (var format = new StringFormat { Alignment = StringAlignment.Center,
                                                           LineAlignment = StringAlignment.Near,
                                                           Trimming = StringTrimming.EllipsisCharacter })
                        g.DrawString(item.Name, small, textBrush, label, format);
                }
            }
        }
        ItemRecord Hit(System.Drawing.Point point)
        {
            if (Record == null || screen == null || !area.Contains(point))
                return null;
            int row = (int)((point.Y - area.Y) / cellHeight) + 1,
                col = (int)((point.X - area.X) / cellWidth) + 1;
            return Record.Items.FirstOrDefault(i =>
                                               {
                                                   var move = DisplayedMove(i);
                                                   return i.Screen == screen.Number &&
                                                          (move == null ? i.Row : move.ToRow) == row &&
                                                          (move == null ? i.Column : move.ToColumn) == col;
                                               });
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            var item = Hit(e.Location);
            string value = item == null ? Ui.T("空格") : item.Name + Environment.NewLine + item.Cell();
            if (item != null)
            {
                var move = DisplayedMove(item);
                if (move != null)
                    value += " → " + move.To + Environment.NewLine + move.Reason;
            }
            if (tips.GetToolTip(this) != value)
                tips.SetToolTip(this, value);
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            var item = Hit(e.Location);
            if (item != null && ItemChosen != null)
                ItemChosen(item);
        }
    }
    public class MainForm : Form
    {
        readonly TabControl tabs = new TabControl { Dock = DockStyle.Fill };
        readonly DataGridView content = Grid(), attributes = Grid(), habits = Grid(), preview = Grid();
        readonly DesktopBoard originalBoard = new DesktopBoard(),
                              previewBoard = new DesktopBoard { Proposed = true };
        readonly TextBox detail = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true,
                                                ScrollBars = ScrollBars.Both, WordWrap = false };
        readonly Label summary =
            new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
        readonly ComboBox screens =
            new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Right };
        internal readonly Button PreviewLink = new Button { Text = Ui.T("在桌面预览"), Dock = DockStyle.Right };
        internal readonly Button Optimize = new Button { Text = Ui.T("一键优化"), Dock = DockStyle.Right };
        readonly bool qaMode;
        readonly SplitContainer split;
        SnapshotRecord record;
        public MainForm(bool qa)
        {
            qaMode = qa;
            Text = Ui.T("桌面小窝 · 查看详情");
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            Font = new Font("Microsoft YaHei UI", 9F);
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.CenterScreen;
            var work = Screen.PrimaryScreen.WorkingArea;
            ClientSize = new Size(Math.Min(1690, work.Width - 80), Math.Min(1110, work.Height - 120));
            MinimumSize = new Size(760, 510);
            BackColor = Color.White;
            var header = new Panel { Dock = DockStyle.Top, Height = Font.Height * 3,
                                     Padding = new Padding(12, 10, 12, 10) };
            PreviewLink.Width = Font.Height * 7;
            screens.Width = Font.Height * 7;
            Optimize.Width = Font.Height * 6;
            Optimize.BackColor = Color.FromArgb(26, 99, 216);
            Optimize.ForeColor = Color.White;
            Optimize.FlatStyle = FlatStyle.Flat;
            Optimize.FlatAppearance.BorderSize = 0;
            header.Controls.Add(summary);
            header.Controls.Add(screens);
            header.Controls.Add(PreviewLink);
            header.Controls.Add(Optimize);
            Controls.Add(tabs);
            Controls.Add(header);
            foreach (string title in new[] { Ui.T("优化方案"), Ui.T("排列习惯"), Ui.T("格子记录"),
                                             Ui.T("项目属性"), Ui.T("原始清单") })
                tabs.TabPages.Add(new TabPage(title) { Padding = new Padding(8), BackColor = Color.White });
            Configure(preview,
                      new[] { Ui.T("名称"), Ui.T("原格子"), Ui.T("目标格子"), Ui.T("状态"), Ui.T("依据") });
            Configure(habits,
                      new[] { Ui.T("候选规律"), Ui.T("样本与占比"), Ui.T("解释和反例"), Ui.T("证据状态") });
            Configure(content, new[] { Ui.T("完整名称"), Ui.T("类型"), Ui.T("原格子"), Ui.T("原始路径") });
            Configure(attributes, new[] { Ui.T("名称"), Ui.T("类型") });
            foreach (var grid in new[] { preview, habits, content, attributes })
            {
                grid.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
                grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
                grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
                grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(239, 244, 251);
                grid.EnableHeadersVisualStyles = false;
                grid.GridColor = Color.FromArgb(222, 230, 240);
                grid.DefaultCellStyle.Padding = new Padding(5);
            }
            preview.Columns[0].FillWeight = 185;
            preview.Columns[4].FillWeight = 250;
            habits.Columns[2].FillWeight = 180;
            content.Columns[3].FillWeight = 240;
            attributes.Columns[0].FillWeight = 210;
            split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal };
            var comparison = new TableLayoutPanel { ColumnCount = 2, RowCount = 2, Dock = DockStyle.Fill };
            comparison.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            comparison.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            comparison.RowStyles.Add(new RowStyle(SizeType.Absolute, Font.Height + 10));
            comparison.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            var before = new DesktopBoard();
            comparison.Controls.Add(new Label { Text = Ui.T("原始布局"), Dock = DockStyle.Fill,
                                                TextAlign = ContentAlignment.MiddleCenter },
                                    0, 0);
            comparison.Controls.Add(new Label { Text = Ui.T("计划布局"), Dock = DockStyle.Fill,
                                                TextAlign = ContentAlignment.MiddleCenter },
                                    1, 0);
            comparison.Controls.Add(before, 0, 1);
            comparison.Controls.Add(previewBoard, 1, 1);
            before.ItemChosen += Choose;
            split.Panel1.Controls.Add(comparison);
            split.Panel2.Controls.Add(preview);
            tabs.TabPages[0].Controls.Add(split);
            tabs.TabPages[1].Controls.Add(habits);
            tabs.TabPages[2].Controls.Add(originalBoard);
            var properties = new SplitContainer { Dock = DockStyle.Fill };
            properties.Panel1.Controls.Add(attributes);
            properties.Panel2.Controls.Add(detail);
            tabs.TabPages[3].Controls.Add(properties);
            tabs.TabPages[4].Controls.Add(content);
            screens.SelectedIndexChanged += (s, e) =>
            {
                if (screens.SelectedIndex < 0)
                    return;
                before.Record = record;
                before.ScreenNumber = originalBoard.ScreenNumber = previewBoard.ScreenNumber =
                    record.Screens[screens.SelectedIndex].Number;
                before.Invalidate();
                originalBoard.Invalidate();
                previewBoard.Invalidate();
            };
            attributes.SelectionChanged += (s, e) =>
            {
                if (attributes.SelectedRows.Count > 0)
                    ShowDetail((ItemRecord)attributes.SelectedRows[0].Tag);
            };
            originalBoard.ItemChosen += Choose;
            previewBoard.ItemChosen += Choose;
            Shown += (s, e) =>
            {
                split.SplitterDistance = (int)(split.Height * 0.58);
                properties.SplitterDistance = properties.Width / 3;
            };
        }
        internal void LoadRecord(SnapshotRecord value, List<MoveRecord> plan, bool done)
        {
            record = value;
            int count = plan.Count(m => m.Selected);
            summary.Text =
                string.Format(Ui.T("{0} · {1} 个图标 · {2} {3} 项 · 保留 {4} 项"),
                              record.Comprehensive ? Ui.T("全面模式") : Ui.T("保守模式"), record.Items.Count,
                              done ? Ui.T("已调整") : Ui.T("计划调整"), count, record.Items.Count - count);
            if (!Analysis.GridValid(value))
                summary.Text = Ui.T("格子未对齐或重叠，已保留原布局");
            else if (value.Native.AutoArrangeHResult != 1)
                summary.Text = Ui.T("请先在 Windows 桌面关闭自动排列，再重新分析。");
            foreach (var item in record.Items)
            {
                content.Rows.Add(item.Name, item.TypeLabel(), item.Cell(), item.Path);
                int n = attributes.Rows.Add(item.Name, item.TypeLabel());
                attributes.Rows[n].Tag = item;
            }
            foreach (var h in record.Habits)
                habits.Rows.Add(h.Title, h.Evidence, h.Interpretation, h.Confidence);
            foreach (var move in plan.OrderByDescending(m => m.Selected))
            {
                int row = preview.Rows.Add(
                    move.Name, move.From, move.To,
                    move.Selected ? (done ? Ui.T("已调整") : Ui.T("计划调整"))
                                  : (move.Locked ? Ui.T("锁定原位") : Ui.T("保持原位")),
                    move.Reason + (string.IsNullOrEmpty(move.Evidence) ? "" : " · " + move.Evidence));
                if (move.Selected)
                    preview.Rows[row].DefaultCellStyle.BackColor = Color.FromArgb(232, 242, 253);
            }
            originalBoard.Record = previewBoard.Record = record;
            previewBoard.Moves = plan;
            foreach (var screen in value.Screens)
                screens.Items.Add(Ui.T("屏 ") + screen.Number + " · " + screen.Columns + " × " + screen.Rows);
            if (screens.Items.Count > 0)
                screens.SelectedIndex = 0;
            screens.Visible = screens.Items.Count > 1;
            Optimize.Visible = PreviewLink.Visible = count > 0 && !done && value.Native.AutoArrangeHResult == 1;
        }
        protected override bool ShowWithoutActivation
        {
            get {
                return qaMode;
            }
        }
        static DataGridView Grid()
        {
            return new DataGridView { Dock = DockStyle.Fill,
                                      ReadOnly = true,
                                      AllowUserToAddRows = false,
                                      AllowUserToDeleteRows = false,
                                      AllowUserToResizeRows = false,
                                      AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                                      SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                                      MultiSelect = false,
                                      BackgroundColor = SystemColors.Window,
                                      BorderStyle = BorderStyle.None,
                                      RowHeadersVisible = false,
                                      RowTemplate = { Height = 42 },
                                      ColumnHeadersHeight = 48 };
        }
        static void Configure(DataGridView grid, string[] columns)
        {
            foreach (var title in columns)
                grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = title, MinimumWidth = 90 });
            grid.CellToolTipTextNeeded += (s, e) =>
            {
                if (e.RowIndex >= 0 && e.ColumnIndex >= 0)
                    e.ToolTipText = Convert.ToString(grid.Rows[e.RowIndex].Cells[e.ColumnIndex].Value);
            };
        }
        void Choose(ItemRecord item)
        {
            tabs.SelectedIndex = 3;
            foreach (DataGridViewRow row in attributes.Rows)
                if (((ItemRecord)row.Tag).Id == item.Id)
                {
                    row.Selected = true;
                    attributes.FirstDisplayedScrollingRowIndex = row.Index;
                    break;
                }
            ShowDetail(item);
        }
        void ShowDetail(ItemRecord item)
        {
            if (item == null)
                return;
            var text = new StringBuilder();
            text.AppendLine(item.Name);
            text.AppendLine(Ui.T("原始格子：") + item.Cell() + Ui.T("；实时坐标：(") + item.X + ", " + item.Y +
                            ")");
            text.AppendLine(Ui.T("原始路径：") + item.Path);
            text.AppendLine(Ui.T("类型：") + item.TypeLabel() + Ui.T("；标记：") + item.Attributes);
            text.AppendLine(Ui.T("大小：") + item.Bytes + Ui.T(" 字节；创建 UTC：") + item.Created +
                            Ui.T("；修改 UTC：") + item.Modified);
            text.AppendLine(Ui.T("名称主题线索：") + string.Join(Ui.T("、"), item.Topics));
            text.AppendLine(
                Ui.T("图标主要颜色（不独立计为习惯）：") +
                string.Join(Ui.T("；"), item.IconColors.Select(c => c.Attribute + " " + c.Percent + "%")));
            text.AppendLine(Ui.T("颜色来自 Shell 图标，内容缩略图可能不同；真实图标不变。"));
            if (item.Kind == "文件夹")
            {
                if (record.Comprehensive)
                    text.AppendLine(
                        Ui.T("首层可见文件类型：") +
                        string.Join(Ui.T("、"), item.ChildTypes.Select(c => c.Attribute + " × " + c.Count)));
                else
                    text.AppendLine(Ui.T("保守模式下不枚举子项"));
            }
            if (item.Issues.Count > 0)
            {
                text.AppendLine();
                text.AppendLine(Ui.T("未取得或跳过："));
                foreach (string issue in item.Issues)
                    text.AppendLine(issue);
            }
            detail.Text = text.ToString();
            detail.SelectionStart = 0;
            detail.SelectionLength = 0;
        }
    }
    static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            if (args.Length != 0)
                return 2;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try
            {
                Ui.Load();
                bool first;
                using (var mutex = new Mutex(true, "Local\\DeskNest.Tray", out first))
                {
                    if (!first)
                    {
                        MessageBox.Show(Ui.T("DeskNest 已在运行。请点击右下角的蓝色四格托盘图标。"),
                                        Ui.T("桌面小窝"));
                        return 0;
                    }
                    while (true)
                        using (var app = new TrayApp())
                        {
                            Application.Run(app);
                            if (!app.SwitchLanguage)
                                break;
                        }
                }
                return 0;
            }
            catch (Exception e)
            {
                MessageBox.Show(Ui.T("启动未完成。") + e.Message, "DeskNest", MessageBoxButtons.OK,
                                MessageBoxIcon.Warning);
                return 1;
            }
        }
    }
}

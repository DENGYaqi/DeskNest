using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using DesktopLayoutNative;

namespace DeskNest
{
    public class ScreenRecord
    {
        public int Number, Left, Top, Width, Height, WorkLeft, WorkTop, WorkWidth, WorkHeight, Columns, Rows,
            OriginX, OriginY;
        public string Name;
        public bool Primary;
        public int Dpi;
    }
    public class CountRecord
    {
        public string Attribute;
        public int Count, DesktopCount;
        public double Percent, DesktopShare;
        public string Evidence;
    }
    public class ItemRecord
    {
        public string Id, Name, Path, Kind, Extension, Created, Modified, Attributes, IconPng, Family;
        public int X, Y, Screen, Row, Column, FileCount, DirectoryCount;
        public long Bytes;
        public bool Aligned, AllowSuggestion;
        public List<string> Topics = new List<string>(), Issues = new List<string>();
        public List<CountRecord> ChildTypes = new List<CountRecord>(), IconColors = new List<CountRecord>();
        public string Cell()
        {
            return Ui.T("屏") + Screen + " R" + Row.ToString("D2") + "C" + Column.ToString("D2");
        }
        public string TypeLabel()
        {
            return Kind == "普通文件" ? Extension : Ui.T(Kind);
        }
    }
    public class RegionRecord
    {
        public string Name;
        public int Screen, MinRow, MaxRow, MinColumn, MaxColumn;
        public List<string> ItemIds = new List<string>();
        public List<CountRecord> Types = new List<CountRecord>(), Themes = new List<CountRecord>(),
                                 VisualColors = new List<CountRecord>(),
                                 FolderContents = new List<CountRecord>(),
                                 ModifiedMonths = new List<CountRecord>();
    }
    public class HabitRecord
    {
        public string Title, Evidence, Interpretation, Confidence;
    }
    public class SnapshotRecord
    {
        public string Id;
        public Snapshot Native;
        public List<ScreenRecord> Screens = new List<ScreenRecord>();
        public List<ItemRecord> Items = new List<ItemRecord>();
        public List<RegionRecord> Regions = new List<RegionRecord>();
        public List<HabitRecord> Habits = new List<HabitRecord>();
        public bool PropertiesComplete, PositionsStable, Comprehensive;
    }
    public class MoveRecord
    {
        public string Id, Name, From, To, Reason, Evidence, Status;
        public int Screen, FromRow, FromColumn, ToRow, ToColumn, FromX, FromY, ToX, ToY;
        public bool Selected, Locked;
    }
    public static class Records
    {
        public static string Root = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DeskNest", "History");
        public static JavaScriptSerializer Serializer()
        {
            return new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 120 };
        }
        public static string Json(object value)
        {
            return Serializer().Serialize(value);
        }
    }
    public static class Collector
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct ShellFileInfo
        {
            public IntPtr Icon;
            public int Index;
            public uint Attributes;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string Display;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
            public string Type;
        }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr SHGetFileInfo(string path, uint attributes, out ShellFileInfo info, uint size,
                                           uint flags);
        [DllImport("user32.dll")]
        static extern bool DestroyIcon(IntPtr icon);
        static string ColorName(Color color)
        {
            if (color.GetSaturation() < 0.18f)
                return color.GetBrightness() < 0.25f  ? Ui.T("深灰/黑色")
                       : color.GetBrightness() > 0.8f ? Ui.T("浅灰/白色")
                                                      : Ui.T("灰色");
            float hue = color.GetHue();
            return hue < 20 || hue >= 345 ? Ui.T("红色")
                   : hue < 45             ? Ui.T("橙色")
                   : hue < 75             ? Ui.T("黄色")
                   : hue < 165            ? Ui.T("绿色")
                   : hue < 200            ? Ui.T("青色")
                   : hue < 265            ? Ui.T("蓝色")
                                          : Ui.T("紫色");
        }
        static void ReadIcon(ItemRecord item)
        {
            ShellFileInfo info;
            if (SHGetFileInfo(item.Path, 0, out info, (uint)Marshal.SizeOf(typeof(ShellFileInfo)), 0x100) ==
                IntPtr.Zero)
                return;
            try
            {
                using (var image = Icon.FromHandle(info.Icon).ToBitmap()) using (var stream =
                                                                                     new MemoryStream())
                {
                    image.Save(stream, ImageFormat.Png);
                    item.IconPng = Convert.ToBase64String(stream.ToArray());
                    var colors = new List<string>();
                    for (int y = 0; y < image.Height; y++)
                        for (int x = 0; x < image.Width; x++)
                        {
                            Color color = image.GetPixel(x, y);
                            if (color.A > 96)
                                colors.Add(ColorName(color));
                        }
                    item.IconColors =
                        colors.GroupBy(c => c)
                            .OrderByDescending(g => g.Count())
                            .Take(3)
                            .Select(g => new CountRecord {
                                Attribute = g.Key, Count = g.Count(),
                                Percent = Math.Round(100.0 * g.Count() / Math.Max(1, colors.Count), 1)
                            })
                            .ToList();
                }
            }
            finally
            {
                if (info.Icon != IntPtr.Zero)
                    DestroyIcon(info.Icon);
            }
        }
        [DllImport("user32.dll")]
        static extern IntPtr MonitorFromPoint(System.Drawing.Point point, uint flags);
        [DllImport("Shcore.dll")]
        static extern int GetDpiForMonitor(IntPtr monitor, int kind, out uint x, out uint y);
        static int MonitorDpi(Screen screen)
        {
            uint x, y;
            try
            {
                var handle = MonitorFromPoint(screen.Bounds.Location, 2);
                if (GetDpiForMonitor(handle, 0, out x, out y) == 0)
                    return (int)x;
            }
            catch (EntryPointNotFoundException)
            {
            }
            catch (DllNotFoundException)
            {
            }
            using (var g = Graphics.FromHwnd(IntPtr.Zero)) return (int)g.DpiX;
        }
        // Startup needs positions and stable file identities only. Full analysis is user-initiated.
        public static SnapshotRecord Capture(Action<int> percent = null, bool comprehensive = false)
        {
            var record = new SnapshotRecord { Id = Guid.NewGuid().ToString("N"), Native = Desktop.Capture(),
                                              Comprehensive = comprehensive };
            if (percent != null)
                percent(10);
            int number = 0;
            foreach (var screen in Screen.AllScreens)
            {
                var b = screen.Bounds;
                var w = screen.WorkingArea;
                record.Screens.Add(new ScreenRecord { Number = ++number, Name = screen.DeviceName,
                                                      Dpi = MonitorDpi(screen), Primary = screen.Primary,
                                                      Left = b.Left, Top = b.Top, Width = b.Width,
                                                      Height = b.Height, WorkLeft = w.Left, WorkTop = w.Top,
                                                      WorkWidth = w.Width, WorkHeight = w.Height });
            }
            if (record.Native.SpacingX <= 0 || record.Native.SpacingY <= 0)
                throw new InvalidOperationException(Ui.T("桌面间距不可用；请检查桌面设置。"));
            foreach (var entry in record.Native.Items)
            {
                bool directory = Directory.Exists(entry.ParsingName), file = File.Exists(entry.ParsingName);
                var item = new ItemRecord {
                    Id = entry.ParsingName,
                    Path = entry.ParsingName,
                    Name = directory || file ? System.IO.Path.GetFileName(entry.ParsingName) : entry.Name,
                    X = entry.X,
                    Y = entry.Y,
                    Kind = directory ? "文件夹"
                           : file    ? (System.IO.Path.GetExtension(entry.ParsingName)
                                                .Equals(".lnk", StringComparison.OrdinalIgnoreCase)
                                            ? "快捷方式"
                                            : "普通文件")
                                     : "系统图标",
                    Extension = file ? System.IO.Path.GetExtension(entry.ParsingName).ToLowerInvariant() : ""
                };
                var screen = record.Screens.FirstOrDefault(
                    s => entry.X + record.Screens.Min(v => v.Left) >= s.Left &&
                         entry.X + record.Screens.Min(v => v.Left) < s.Left + s.Width &&
                         entry.Y + record.Screens.Min(v => v.Top) >= s.Top &&
                         entry.Y + record.Screens.Min(v => v.Top) < s.Top + s.Height);
                item.Screen = screen == null ? record.Screens.First(s => s.Primary).Number : screen.Number;
                ReadBasic(item);
                record.Items.Add(item);
                if (percent != null)
                    percent(10 + 14 * record.Items.Count / record.Native.Items.Length);
            }
            foreach (var screen in record.Screens)
            {
                var members = record.Items.Where(i => i.Screen == screen.Number).ToList();
                int nativeLeft = screen.Left - record.Screens.Min(s => s.Left),
                    nativeTop = screen.Top - record.Screens.Min(s => s.Top);
                int minX = members.Count > 0 ? members.Min(i => i.X) : nativeLeft,
                    minY = members.Count > 0 ? members.Min(i => i.Y) : nativeTop;
                screen.OriginX = nativeLeft + PositiveMod(minX - nativeLeft, record.Native.SpacingX);
                screen.OriginY = nativeTop + PositiveMod(minY - nativeTop, record.Native.SpacingY);
                screen.Columns = Math.Max(1, screen.WorkWidth / record.Native.SpacingX);
                screen.Rows = Math.Max(1, screen.WorkHeight / record.Native.SpacingY);
                foreach (var item in members)
                {
                    double col = (item.X - screen.OriginX) / (double)record.Native.SpacingX,
                           row = (item.Y - screen.OriginY) / (double)record.Native.SpacingY;
                    item.Column = (int)Math.Round(col) + 1;
                    item.Row = (int)Math.Round(row) + 1;
                    item.Aligned = Math.Abs(col - Math.Round(col)) < 0.025 &&
                                   Math.Abs(row - Math.Round(row)) < 0.025 && item.Row > 0 && item.Column > 0 &&
                                   item.Row <= screen.Rows && item.Column <= screen.Columns;
                }
            }
            record.PositionsStable =
                Desktop.Same(record.Native, Desktop.Capture()) && ScreensMatch(record.Screens);
            if (percent != null)
                percent(25);
            return record;
        }
        static int PositiveMod(int value, int divisor)
        {
            return (value % divisor + divisor) % divisor;
        }
        static void ReadBasic(ItemRecord item)
        {
            if (item.Kind == "系统图标")
                return;
            try
            {
                FileSystemInfo info = item.Kind == "文件夹" ? (FileSystemInfo) new DirectoryInfo(item.Path)
                                                            : new FileInfo(item.Path);
                item.Created = info.CreationTimeUtc.ToString("o");
                item.Modified = info.LastWriteTimeUtc.ToString("o");
                item.Attributes = info.Attributes.ToString();
                if (info is FileInfo)
                    item.Bytes = ((FileInfo)info).Length;
            }
            catch (Exception e)
            {
                item.Issues.Add(Ui.T("基础属性：") + e.Message);
            }
            item.Family = Analysis.Family(item.Name);
            item.Topics = Analysis.Topics(item.Name);
        }
        // Full mode only counts extensions of direct, visible files. Do not follow junctions.
        internal static void CountTypes(ItemRecord item, CancellationToken cancel)
        {
            var folder = new DirectoryInfo(item.Path);
            if ((folder.Attributes & FileAttributes.ReparsePoint) != 0)
                return;
            var counts = new Dictionary<string, int>();
            foreach (var entry in folder.EnumerateFileSystemInfos())
            {
                cancel.ThrowIfCancellationRequested();
                if ((entry.Attributes &
                     (FileAttributes.Hidden | FileAttributes.System | FileAttributes.ReparsePoint)) != 0)
                    continue;
                if ((entry.Attributes & FileAttributes.Directory) != 0)
                {
                    item.DirectoryCount++;
                    continue;
                }
                var ext = entry.Extension.ToLowerInvariant();
                if (ext == "")
                    ext = "(—)";
                if (!counts.ContainsKey(ext))
                    counts[ext] = 0;
                counts[ext]++;
                item.FileCount++;
            }
            item.ChildTypes = counts.OrderByDescending(c => c.Value)
                                  .ThenBy(c => c.Key)
                                  .Select(c => new CountRecord { Attribute = c.Key, Count = c.Value,
                                                                 Percent = 100d * c.Value / item.FileCount })
                                  .ToList();
        }
        public static void Enrich(SnapshotRecord record, Action<int> progress, CancellationToken cancel)
        {
            int processed = 0;
            foreach (var item in record.Items)
            {
                cancel.ThrowIfCancellationRequested();
                if (item.Kind != "系统图标")
                {
                    try
                    {
                        ReadIcon(item);
                    }
                    catch (Exception e)
                    {
                        item.Issues.Add(Ui.T("图标外观未取得：") + e.Message);
                    }
                    if (record.Comprehensive && item.Kind == "文件夹")
                        try
                        {
                            CountTypes(item, cancel);
                        }
                        catch (OperationCanceledException)
                        {
                            throw;
                        }
                        catch (Exception e)
                        {
                            item.Issues.Add(Ui.T("类型统计不可用：") + e.Message);
                        }
                }
                progress(25 + 45 * ++processed / record.Items.Count);
            }
            Analyze(record, progress);
        }
        internal static void Analyze(SnapshotRecord record, Action<int> progress)
        {
            record.PropertiesComplete = true;
            record.Regions = Analysis.Regions(record);
            progress(80);
            record.Habits = Analysis.Habits(record);
            Analysis.Scope(record);
            progress(90);
        }
        internal static bool ScreensMatch(ICollection<ScreenRecord> screens)
        {
            var liveScreens = Screen.AllScreens;
            return liveScreens.Length == screens.Count &&
                   screens.All(
                       s => liveScreens.Any(l => l.DeviceName == s.Name && l.Primary == s.Primary &&
                                                 (s.Dpi == 0 || s.Dpi == MonitorDpi(l)) &&
                                                 l.Bounds == new Rectangle(s.Left, s.Top, s.Width, s.Height) &&
                                                 l.WorkingArea == new Rectangle(s.WorkLeft, s.WorkTop,
                                                                                s.WorkWidth, s.WorkHeight)));
        }
        public static List<string> CheckCurrent(SnapshotRecord record)
        {
            var issues = new List<string>();
            if (!Desktop.Same(record.Native, Desktop.Capture()))
                issues.Add(Ui.T("当前图标或坐标已变化，请重新记录。"));
            if (!ScreensMatch(record.Screens))
                issues.Add(Ui.T("屏幕或工作区已变化，请重新记录。"));
            foreach (var item in record.Items.Where(i => i.Kind != "系统图标"))
                try
                {
                    FileSystemInfo info = item.Kind == "文件夹" ? (FileSystemInfo) new DirectoryInfo(item.Path)
                                                                : new FileInfo(item.Path);
                    if (!info.Exists || info.CreationTimeUtc.ToString("o") != item.Created ||
                        info.LastWriteTimeUtc.ToString("o") != item.Modified)
                        issues.Add(Ui.T("项目已变化：") + item.Name);
                }
                catch
                {
                    issues.Add(Ui.T("项目无法复核：") + item.Name);
                }
            return issues;
        }
    }
    public static class Analysis
    {
        public static string Family(string name)
        {
            string stem = Path.GetFileNameWithoutExtension(name);
            return Regex.Replace(
                stem,
                @"[ _.-]+(?:v(?:er)?\d+(?:[.]\d+)*|copy|draft|final|backup|副本|草稿|终稿|备份|最終版)(?:[ " +
                    @"_-]*\d+)?$",
                "", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }
        // Build the vocabulary from the user's filenames. No bundled category list or per-user exceptions.
        public static List<string> Topics(string name)
        {
            return Regex.Matches(Family(name).ToLowerInvariant(), @"[\p{L}]{2,}")
                .Cast<Match>()
                .Select(m => m.Value)
                .Distinct()
                .ToList();
        }
        static string Key(int screen, int row, int column)
        {
            return screen + ":" + row + ":" + column;
        }
        public static bool GridValid(SnapshotRecord record)
        {
            return record.Items.All(i => i.Aligned) &&
                   record.Items.GroupBy(i => Key(i.Screen, i.Row, i.Column)).All(g => g.Count() == 1);
        }
        public static List<CountRecord> Counts(List<ItemRecord> members, List<ItemRecord> all,
                                               Func<ItemRecord, IEnumerable<string>> getter)
        {
            return members
                .SelectMany(item => getter(item).Distinct().Select(value => new { Value = value, Item = item }))
                .GroupBy(v => v.Value)
                .Select(g => new CountRecord {
                    Attribute = g.Key, Count = g.Count(),
                    Percent = Math.Round(100.0 * g.Count() / Math.Max(1, members.Count), 1),
                    DesktopCount = all.Count(i => getter(i).Contains(g.Key)),
                    DesktopShare = Math.Round(
                        100.0 * g.Count() / Math.Max(1, all.Count(i => getter(i).Contains(g.Key))), 1),
                    Evidence = string.Join(Ui.T("；"), g.Select(v => v.Item.Cell()))
                })
                .OrderByDescending(s => s.Count)
                .ThenBy(s => s.Attribute, StringComparer.Ordinal)
                .ToList();
        }
        public static List<RegionRecord> Regions(SnapshotRecord record)
        {
            var regions = new List<RegionRecord>();
            if (!GridValid(record))
                return regions;
            var remaining = record.Items.ToDictionary(i => Key(i.Screen, i.Row, i.Column));
            // Only four-connected cells form a region. Empty rows keep sections apart.
            while (remaining.Count > 0)
            {
                var first = remaining.First();
                remaining.Remove(first.Key);
                var members = new List<ItemRecord> { first.Value };
                for (int n = 0; n < members.Count; n++)
                {
                    var item = members[n];
                    foreach (var offset in new[] { new[] { -1, 0 }, new[] { 1, 0 }, new[] { 0, -1 },
                                                   new[] { 0, 1 } })
                    {
                        string key = Key(item.Screen, item.Row + offset[0], item.Column + offset[1]);
                        ItemRecord next;
                        if (remaining.TryGetValue(key, out next))
                        {
                            members.Add(next);
                            remaining.Remove(key);
                        }
                    }
                }
                var region = new RegionRecord { Screen = first.Value.Screen,
                                                MinRow = members.Min(i => i.Row),
                                                MaxRow = members.Max(i => i.Row),
                                                MinColumn = members.Min(i => i.Column),
                                                MaxColumn = members.Max(i => i.Column),
                                                ItemIds = members.Select(i => i.Id).ToList() };
                region.Name = Ui.T("屏") + region.Screen + Ui.T(" · 列") + region.MinColumn + "～" +
                              region.MaxColumn + " · " + members.Count + Ui.T("项");
                region.Types =
                    Counts(members, record.Items, i => new[] { i.Kind == "普通文件" ? i.Extension : i.Kind });
                region.Themes = Counts(members, record.Items, i => i.Topics);
                region.VisualColors =
                    Counts(members, record.Items, i => i.IconColors.Take(1).Select(c => c.Attribute));
                region.FolderContents =
                    Counts(members, record.Items,
                           i => i.ChildTypes.Take(1).Select(c => Ui.T("子项主要类型 ") + c.Attribute));
                region.ModifiedMonths =
                    Counts(members, record.Items,
                           i => string.IsNullOrEmpty(i.Modified) ? new string[0]
                                                                 : new[] { i.Modified.Substring(0, 7) });
                regions.Add(region);
            }
            return regions.OrderBy(r => r.Screen).ThenBy(r => r.MinColumn).ToList();
        }
        public static List<HabitRecord> Habits(SnapshotRecord record)
        {
            var habits = new List<HabitRecord>();
            foreach (var region in record.Regions)
            {
                var members = record.Items.Where(i => region.ItemIds.Contains(i.Id)).ToList();
                string top = string.Join(
                    Ui.T("；"),
                    region.Types.Take(3).Select(
                        c => (c.Attribute.StartsWith(".") || c.Attribute == "" ? c.Attribute
                                                                               : Ui.T(c.Attribute)) +
                             " " + c.Count + "/" + members.Count + "（" + c.Percent + "%）"));
                habits.Add(
                    new HabitRecord { Title = region.Name + Ui.T(" 的主要属性"), Evidence = top,
                                      Interpretation = Ui.T("格子证据：") +
                                                       string.Join(Ui.T("；"), members.Select(i => i.Cell())) +
                                                       Ui.T("。颜色和日期仅供参考，文件夹统计限全面模式。"),
                                      Confidence = members.Count < 3
                                                       ? Ui.T("证据不足：独立项目，不推断习惯")
                                                       : Ui.T("候选：当前集中摆放，长期习惯待确认") });
            }
            foreach (var screen in record.Screens)
            {
                var bands = record.Regions.Where(r => r.Screen == screen.Number && r.ItemIds.Count >= 3)
                                .OrderBy(r => r.MinColumn)
                                .ToList();
                if (bands.Count >= 2)
                {
                    int from = bands.First().MaxColumn + 1, to = bands.Last().MinColumn - 1;
                    if (to >= from)
                    {
                        int total = (to - from + 1) * screen.Rows,
                            occupied = record.Items.Count(i => i.Screen == screen.Number && i.Column >= from &&
                                                               i.Column <= to);
                        habits.Add(new HabitRecord { Title = Ui.T("屏") + screen.Number + Ui.T(" 中央留白"),
                                                     Evidence = Ui.T("第") + from + "～" + to + Ui.T("列：") +
                                                                (total - occupied) + "/" + total +
                                                                Ui.T("格为空"),
                                                     Interpretation =
                                                         Ui.T("仅在同屏存在明确关联且目标唯一时建议调整。"),
                                                     Confidence = Ui.T("空间事实；摆放意图待确认") });
                    }
                }
            }
            foreach (var family in record.Items.Where(i => i.Kind == "普通文件")
                         .GroupBy(i => i.Extension + "|" + i.Family)
                         .Where(g => g.Count() >= 3))
                habits.Add(
                    new HabitRecord { Title = Ui.T("同文件族集中：") + family.First().Family,
                                      Evidence =
                                          string.Join(Ui.T("；"), family.Select(i => i.Cell() + " " + i.Name)),
                                      Interpretation = Ui.T("保留已有版本的相对位置，不自行规定版本排序。"),
                                      Confidence = Ui.T("候选：") + family.Count() + Ui.T("个样本") });
            habits.Add(new HabitRecord {
                Title = Ui.T("不直接认定的规律"),
                Evidence = Ui.T("默认图标颜色、全桌面扩展名排序、使用频率和版本先后顺序"),
                Interpretation = Ui.T("默认颜色与类型相关，不重复加分；名称主题为线索，不代表已读取正文。"),
                Confidence = Ui.T("尚未确认")
            });
            return habits;
        }
        // Conservative mode proposes isolated files and the outlier of a clear three-version sequence.
        public static void Scope(SnapshotRecord record)
        {
            var isolated =
                new HashSet<string>(record.Regions.Where(r => r.ItemIds.Count == 1).SelectMany(r => r.ItemIds));
            foreach (var item in record.Items)
            {
                item.AllowSuggestion =
                    record.Comprehensive ? item.Kind != "系统图标"
                                         : item.Kind == "普通文件" && item.Extension != "" &&
                                               (isolated.Contains(item.Id) || FindGapPeers(record, item).Any());
            }
        }
        static IEnumerable<ItemRecord[]> FindGapPeers(SnapshotRecord record, ItemRecord item)
        {
            if (item.Kind != "普通文件" || string.IsNullOrEmpty(item.Family))
                yield break;
            var family =
                record.Items
                    .Where(i => i.Id != item.Id && i.Screen == item.Screen && i.Kind == item.Kind &&
                                i.Extension == item.Extension &&
                                string.Equals(i.Family, item.Family, StringComparison.OrdinalIgnoreCase))
                    .ToArray();
            if (family.Length != 2 || family.Any(i => Distance(i, item) == 1))
                yield break;
            var a = family[0];
            var b = family[1];
            if (Distance(a, b) == 2 && (a.Row == b.Row || a.Column == b.Column) &&
                Distance(a, item) + Distance(b, item) > 4)
                yield return family;
        }
        public static List<MoveRecord> Plan(SnapshotRecord record)
        {
            return Preview(record,
                           new HashSet<string>(record.Items.Where(i => i.AllowSuggestion).Select(i => i.Id)));
        }

        static int Distance(ItemRecord a, ItemRecord b)
        {
            return Math.Abs(a.Row - b.Row) + Math.Abs(a.Column - b.Column);
        }
        static readonly int[][] Directions = { new[] { -1, 0 }, new[] { 1, 0 }, new[] { 0, -1 },
                                               new[] { 0, 1 } };
        static string MainContent(ItemRecord i)
        {
            return i.ChildTypes.Count == 0 || i.ChildTypes[0].Percent <= 50 ? "" : i.ChildTypes[0].Attribute;
        }

        public static List<MoveRecord> Preview(SnapshotRecord record, HashSet<string> allowed)
        {
            var moves = record.Items
                            .Select(i => new MoveRecord {
                                Id = i.Id, Name = i.Name, Screen = i.Screen, From = i.Cell(), To = i.Cell(),
                                FromRow = i.Row, FromColumn = i.Column, ToRow = i.Row, ToColumn = i.Column,
                                FromX = i.X, FromY = i.Y, ToX = i.X, ToY = i.Y,
                                Locked = i.Kind == "系统图标" || !allowed.Contains(i.Id),
                                Status = Ui.T("保持原位"), Evidence = "", Reason = Ui.T("原有布局，锁定原位")
                            })
                            .ToList();
            if (!record.PropertiesComplete || !record.PositionsStable ||
                record.Native.AutoArrangeHResult != 1 || !GridValid(record))
                return moves;
            var occupied = new HashSet<string>(record.Items.Select(i => Key(i.Screen, i.Row, i.Column)));
            var regionsById = new Dictionary<string, RegionRecord>();
            foreach (var region in record.Regions.Where(r => r.ItemIds.Count >= 3))
                foreach (var id in region.ItemIds)
                    regionsById[id] = region;
            var proposals = new Dictionary<string, List<Action>>();
            foreach (var item in record.Items.Where(i => allowed.Contains(i.Id) && i.Kind != "系统图标"))
            {
                var move = moves.Single(m => m.Id == item.Id);
                move.Reason = Ui.T("没有足够依据，保留原位");
                var screen = record.Screens.Single(s => s.Number == item.Screen);
                var peers = record.Items
                                .Where(i => i.Id != item.Id && i.Screen == item.Screen && i.Kind == item.Kind &&
                                            i.Extension == item.Extension)
                                .ToList();

                var cells = new Dictionary<string, Tuple<int, int, int, string, string>>();
                Action<int, int, int, string, string> offer = (row, col, score, why, proof) =>
                {
                    var cellKey = Key(item.Screen, row, col);
                    if (row < 1 || row > screen.Rows || col < 1 || col > screen.Columns ||
                        occupied.Contains(cellKey))
                        return;
                    if (!cells.ContainsKey(cellKey) || score > cells[cellKey].Item3)
                        cells[cellKey] = Tuple.Create(row, col, score, why, proof);
                };
                foreach (var pair in FindGapPeers(record, item))
                {
                    var a = pair[0];
                    var b = pair[1];
                    offer((a.Row + b.Row) / 2, (a.Column + b.Column) / 2, 100,
                          Ui.T("填入同名系列的空格，保留已有版本顺序"), a.Cell() + Ui.T("、") + b.Cell());
                }
                if (cells.Count == 0)
                {
                    // Already beside a matching peer: do not chase the next empty cell on another run.
                    if (peers.Any(a => Distance(a, item) == 1))
                        continue;
                    foreach (var a in peers)
                    {
                        RegionRecord region;
                        regionsById.TryGetValue(a.Id, out region);
                        if (region == null || region.ItemIds.Contains(item.Id))
                            continue;
                        var shared = a.Topics.Intersect(item.Topics).ToArray();
                        bool children = item.Kind == "文件夹" && MainContent(a) != "" &&
                                        MainContent(a) == MainContent(item);
                        bool matchingFamily =
                            item.Kind == "普通文件" && !string.IsNullOrEmpty(item.Family) &&
                            string.Equals(item.Family, a.Family, StringComparison.OrdinalIgnoreCase);
                        if (shared.Length == 0 && !children && !matchingFamily)
                            continue;
                        if (!record.Comprehensive && !matchingFamily &&
                            !peers.Any(b => b != a && region.ItemIds.Contains(b.Id) &&
                                            b.Topics.Intersect(shared).Any()))
                            continue;
                        if (item.Kind == "文件夹" && !children)
                            continue;
                        int score = shared.Length * 4 + (children ? 4 : 0) + (matchingFamily ? 8 : 0);
                        if (region.Types.Take(3).Any(
                                t => t.Attribute == (item.Kind == "普通文件" ? item.Extension : item.Kind)))
                            score++;
                        if (region.Themes.Take(3).Any(t => shared.Contains(t.Attribute)))
                            score++;
                        foreach (var delta in Directions)
                        {
                            int row = a.Row + delta[0], col = a.Column + delta[1];
                            if (row < region.MinRow || row > region.MaxRow || col < region.MinColumn ||
                                col > region.MaxColumn)
                                continue;
                            offer(row, col, score, Ui.T("靠近原分类区中类型及主题或内容相近的项目"),
                                  a.Cell() + " " + a.Name + " · " +
                                      (children ? MainContent(a) : string.Join(Ui.T("、"), shared)));
                        }
                    }
                }
                if (cells.Count == 0)
                    continue;
                int bestScore = cells.Values.Max(v => v.Item3);
                var best = cells.Values.Where(c => c.Item3 == bestScore).ToList();
                if (best.Count != 1)
                {
                    move.Reason = Ui.T("多个同等候选空格，保留原位");
                    continue;
                }
                var target = best[0];
                string key = Key(item.Screen, target.Item1, target.Item2);
                if (!proposals.ContainsKey(key))
                    proposals[key] = new List<Action>();
                move.Reason = Ui.T("多个项目需要同一空格，保留原位");
                proposals[key].Add(() =>
                                   {
                                       move.ToRow = target.Item1;
                                       move.ToColumn = target.Item2;
                                       move.ToX = screen.OriginX + (move.ToColumn - 1) * record.Native.SpacingX;
                                       move.ToY = screen.OriginY + (move.ToRow - 1) * record.Native.SpacingY;
                                       move.To = Ui.T("屏") + move.Screen + " R" + move.ToRow.ToString("D2") +
                                                 "C" + move.ToColumn.ToString("D2");
                                       move.Reason = target.Item4;
                                       move.Evidence = target.Item5;
                                       move.Status = Ui.T("计划调整");
                                       move.Selected = true;
                                   });
            }
            foreach (var group in proposals.Values)
                if (group.Count == 1)
                    group[0]();
            return moves;
        }
    }
}

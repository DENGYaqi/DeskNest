using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using DesktopLayoutNative;

namespace DeskNest
{
    static class SelfChecks
    {
        internal static SnapshotRecord Fixture()
        {
            var r = new SnapshotRecord { Id = "mock", PositionsStable = true,
                                         Native = new Snapshot { SpacingX = 150, SpacingY = 206, ViewMode = 1,
                                                                 AutoArrangeHResult = 1 } };
            r.Screens.Add(new ScreenRecord { Number = 1, Name = "Synthetic", Width = 1800, Height = 1300,
                                             WorkWidth = 1800, WorkHeight = 1240, Columns = 12, Rows = 6,
                                             OriginX = 27, OriginY = 2 });
            Add(r, "Atlas July.pdf", 5, 6);
            Add(r, "Budget v2.xlsx", 5, 8);
            Add(r, "Budget v1.xlsx", 1, 10);
            Add(r, "Budget v3.xlsx", 3, 10);
            Add(r, "Inbox", 1, 11);
            Add(r, "Notes.md", 2, 11);
            Add(r, "Photos", 3, 11);
            Add(r, "Atlas May.pdf", 1, 12);
            Add(r, "Atlas June.pdf", 3, 12);
            Add(r, "::System", 1, 1);
            Add(r, "Projects", 2, 1);
            Add(r, "Studio.lnk", 3, 1);
            r.Native.Items =
                r.Items.Select(i => new Entry { ParsingName = i.Id, Name = i.Name, X = i.X, Y = i.Y })
                    .ToArray();
            Collector.Analyze(r, p =>
                                 {});
            return r;
        }
        static ItemRecord Add(SnapshotRecord r, string name, int row, int col)
        {
            var ext = Path.GetExtension(name);
            var item =
                new ItemRecord { Id = name.StartsWith("::") ? name : Path.Combine(@"C:\Fixture\Desktop", name),
                                 Name = name,
                                 Kind = name.StartsWith("::") ? "系统图标"
                                        : ext == ""           ? "文件夹"
                                        : ext == ".lnk"       ? "快捷方式"
                                                              : "普通文件",
                                 Created = "2026-01-02T03:04:05.0000000Z",
                                 Extension = ext,
                                 Family = Analysis.Family(name),
                                 Topics = Analysis.Topics(name),
                                 Screen = 1,
                                 Row = row,
                                 Column = col,
                                 Aligned = true,
                                 X = 27 + 150 * (col - 1),
                                 Y = 2 + 206 * (row - 1) };
            item.Path = item.Id;
            r.Items.Add(item);
            return item;
        }
        static void Run(string output)
        {
            var checks = new List<string>();
            Action<bool, string> check = (ok, why) =>
            {
                if (!ok)
                    throw new InvalidOperationException(why);
                checks.Add("通过：" + why);
            };
            var r = Fixture();
            var original = Records.Json(r.Native);
            var plan = Analysis.Plan(r);
            check(plan.Count == 12 && plan.Count(m => m.Selected) == 2 && plan.Count(m => m.Locked) == 10,
                  "仅识别两处明确的空格");
            check(plan[0].FromRow == 5 && plan[0].FromColumn == 6 && plan[0].ToRow == 2 &&
                      plan[0].ToColumn == 12,
                  "同一主题的 PDF 归入原分区");
            check(plan[1].ToRow == 2 && plan[1].ToColumn == 10, "表格系列填入中间缺口");
            check(Records.Json(r.Native) == original && plan.Where(m => m.Locked).All(m => m.From == m.To),
                  "预览保持原始快照");
            check(Analysis.Preview(r, new HashSet<string>()).All(m => !m.Selected), "锁定全部图标时不调整");
            check(r.Regions.Select(v => v.ItemIds.Count).OrderBy(n => n).SequenceEqual(new[] { 1, 1, 3, 7 }),
                  "按邻接关系统计分区");
            r.PositionsStable = false;
            check(!Analysis.Plan(r).Any(m => m.Selected), "拒绝过期预览");
            r.PositionsStable = true;
            r.Items[0].Aligned = false;
            check(!Analysis.Plan(r).Any(m => m.Selected), "拒绝未对齐的格子");
            r = Fixture();
            Add(r, "Reserved", 2, 12);
            Collector.Analyze(r, p =>
                                 {});
            check(!Analysis.Plan(r)[0].Selected, "不覆盖已有图标");
            r = Fixture();
            Add(r, "Atlas Aug.pdf", 5, 3);
            Collector.Analyze(r, p =>
                                 {});
            check(!Analysis.Plan(r).Any(m => m.Selected && m.Name.EndsWith(".pdf")),
                  "多个文件争抢同一空格时保留原位");
            r = Fixture();
            r.Items[0].Screen = 2;
            r.Screens.Add(new ScreenRecord { Number = 2, Rows = 6, Columns = 12 });
            Collector.Analyze(r, p =>
                                 {});
            check(!Analysis.Plan(r)[0].Selected, "不跨屏建议");
            r = Fixture();
            r.Items[0].Topics = Analysis.Topics("Other.pdf");
            Collector.Analyze(r, p =>
                                 {});
            check(!Analysis.Plan(r)[0].Selected, "相同扩展名不足以触发移动");
            r = Fixture();
            r.Comprehensive = true;
            Collector.Analyze(r, p =>
                                 {});
            check(!r.Items.Single(i => i.Kind == "系统图标").AllowSuggestion, "全面模式仍锁定系统图标");
            check(Analysis.Family("季报_副本.xlsx") == Analysis.Family("季报.xlsx") &&
                      Analysis.Family("Budget v1.2.xlsx") == "Budget",
                  "识别通用版本后缀");
            var folder = Directory.CreateDirectory(Path.Combine(output, "types"));
            File.WriteAllText(Path.Combine(folder.FullName, "A.txt"), "sample");
            var inner = folder.CreateSubdirectory("sub");
            File.WriteAllText(Path.Combine(inner.FullName, "B.pdf"), "sample");
            var testFolder = new ItemRecord { Path = folder.FullName };
            Collector.CountTypes(testFolder, System.Threading.CancellationToken.None);
            check(testFolder.ChildTypes.Single().Attribute == ".txt" && testFolder.DirectoryCount == 1,
                  "仅统计首层文件类型");
            r = Fixture();
            r.Native.AutoArrangeHResult = 0;
            check(!Analysis.Plan(r).Any(m => m.Selected), "自动排列时不建议移动");
            r = Fixture();
            foreach (var it in r.Items.Where(it => it.Extension == ".pdf"))
            {
                it.Name = it.Name.Replace("Atlas", "旅行计划");
                it.Topics = Analysis.Topics(it.Name);
                it.Family = Analysis.Family(it.Name);
            }
            Collector.Analyze(r, p =>
                                 {});
            check(Analysis.Plan(r)[0].Selected, "替换为中文主题后规则仍适用");
            r = Fixture();
            Add(r, "Folder", 4, 11);
            Collector.Analyze(r, p =>
                                 {});
            check(!Analysis.Plan(r)[0].Selected, "没有明确唯一目标时不建议移动");
            r = Fixture();
            r.Items[1].Kind = "系统图标";
            Collector.Analyze(r, p =>
                                 {});
            check(!Analysis.Plan(r)[1].Selected, "同名系统图标不作调整");
            SimulatedDesktop.Run(Fixture(), output, checks);
            File.WriteAllLines(Path.Combine(output, "checks.txt"), checks, Encoding.UTF8);
            Console.WriteLine("Layout checks passed: " + checks.Count);
        }
        [STAThread]
        public static int Main(string[] args)
        {
            try
            {
                if (args.Length != 1)
                    return 2;
                string dir = args[0];
                Directory.CreateDirectory(dir);
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Run(dir);
                int total = 0;
                for (int l = 0; l < Ui.Labels.Length; l++)
                {
                    var path = Path.Combine(dir, new[] { "zh", "en", "ja", "fr" }[l]);
                    Records.Root = Path.Combine(path, "History");
                    Ui.Save(l);
                    Ui.Index = -1;
                    Ui.Load();
                    if (Ui.Index != l)
                        throw new Exception("Locale persistence failed.");
                    TrayChecks.Run(path);
                    int n = File.ReadAllLines(Path.Combine(path, "托盘界面核对.txt")).Length;
                    Console.WriteLine(Ui.Labels[l] + " UI checks passed: " + n);
                    total += n;
                }
                Console.WriteLine("Total UI checks passed: " + total);
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
                return 1;
            }
        }
    }
}

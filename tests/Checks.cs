using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using DesktopLayoutNative;

namespace DeskNest
{
    // These tests use detached copies. The Windows position method also refuses command-line runs.
    sealed class SimulatedDesktop
    {
        internal Snapshot State;
        internal int Calls;
        internal bool Interrupt;
        internal bool ChangedBeforeWrite;
        internal static Snapshot Copy(Snapshot value)
        {
            return Records.Serializer().Deserialize<Snapshot>(Records.Json(value));
        }
        internal LayoutEngine Engine(string root)
        {
            return new LayoutEngine(root, () => Copy(State),
                                    (before, changes, submitting) =>
                                    {
                                        if (ChangedBeforeWrite)
                                        {
                                            ChangedBeforeWrite = false;
                                            var moved = State.Items.Single(i => i.ParsingName ==
                                                                                changes[0].ParsingName);
                                            moved.X = changes[0].X;
                                            moved.Y = changes[0].Y;
                                        }
                                        if (!Desktop.Same(State, before))
                                            throw new InvalidOperationException("过期的模拟桌面。");
                                        if (!File.Exists(Path.Combine(root, "布局历史.json")))
                                            throw new InvalidOperationException("没有先保存备份。");
                                        submitting();
                                        Calls++;
                                        foreach (var t in changes)
                                        {
                                            var item = State.Items.Single(i => i.ParsingName == t.ParsingName);
                                            item.X = t.X;
                                            item.Y = t.Y;
                                            if (Interrupt)
                                            {
                                                Interrupt = false;
                                                throw new IOException("模拟部分成功后中断");
                                            }
                                        }
                                    });
        }
        internal static bool Blocked(Action action)
        {
            try
            {
                action();
                return false;
            }
            catch (InvalidOperationException)
            {
                return true;
            }
        }
        internal static void Run(SnapshotRecord r, string dir, List<string> log)
        {
            Action<bool, string> check = (ok, t) =>
            {
                if (!ok)
                    throw new InvalidOperationException(t);
                log.Add("通过：" + t);
            };
            Analysis.Scope(r);
            var plan = Analysis.Plan(r);
            var selected = plan.Where(m => m.Selected).ToList();
            check(selected.Count == 2 && plan.Count(m => m.Locked) == r.Items.Count - 2,
                  "首次保守模式只涉及两项");
            var fake = new SimulatedDesktop { State = Copy(r.Native) };
            var engine = fake.Engine(dir);
            var m1 = selected[0];
            var m2 = selected[1];
            Func<Entry> first = () => fake.State.Items.Single(i => i.ParsingName == m1.Id);
            Func<Entry> other = () =>
                fake.State.Items.First(i => i.ParsingName != m1.Id && i.ParsingName != m2.Id);
            fake.State.AutoArrangeHResult = 0;
            check(Blocked(() => engine.Optimize(r, plan)) && fake.Calls == 0, "自动排列开启时不写入");
            fake.State.AutoArrangeHResult = 1;
            other().X += 150;
            check(Blocked(() => engine.Optimize(r, plan)) && fake.Calls == 0, "分析后位置变化时拒绝执行");
            fake.State = Copy(r.Native);
            m1.Locked = true;
            check(Blocked(() => engine.Optimize(r, plan)) && fake.Calls == 0, "不能执行锁定项目");
            m1.Locked = false;
            int x = m1.ToX, y = m1.ToY;
            m1.ToX = m2.ToX;
            m1.ToY = m2.ToY;
            check(Blocked(() => engine.Optimize(r, plan)) && fake.Calls == 0, "拒绝重复目标");
            m1.ToX = m2.FromX;
            m1.ToY = m2.FromY;
            check(Blocked(() => engine.Optimize(r, plan)) && fake.Calls == 0, "不覆盖占用格");
            m1.ToX = x;
            m1.ToY = y;
            var a = Copy(r.Native);
            a.Items.Single(i => i.ParsingName == m1.Id).X += 150;
            Func<Snapshot, SnapshotRecord> snapshot = s =>
                new SnapshotRecord { Native = Copy(s), PositionsStable = true, Screens = r.Screens,
                                     Items = r.Items, Id = "history" };
            engine.Remember(snapshot(a));
            engine.Remember(snapshot(a));
            check(engine.Depth == 1 && !engine.CanUndo, "首次记录两次仍只有一份，恢复不可用");
            engine.Remember(r);
            engine.Remember(r);
            check(engine.Depth == 2 && engine.CanUndo, "手动布局 A 变成 B，重复分析 B 不覆盖 A");
            fake.ChangedBeforeWrite = true;
            check(Blocked(() => engine.Optimize(r, plan)) && fake.Calls == 0 && first().X == x &&
                      first().Y == y && engine.Depth == 2,
                  "提交前手动改位，禁止回退用户操作");
            fake.State = Copy(r.Native);
            fake.Interrupt = true;
            check(Blocked(() => engine.Optimize(r, plan)) && fake.Calls == 2 &&
                      Desktop.Same(r.Native, fake.State) && engine.Depth == 2,
                  "优化中断只恢复已经移动的图标，历史不变");
            engine.Optimize(r, plan);
            check(selected.All(
                      m => fake.State.Items.Any(i => i.ParsingName == m.Id && i.X == m.ToX && i.Y == m.ToY)) &&
                      plan.Where(m => m.Locked)
                          .All(m => fake.State.Items.Any(i => i.ParsingName == m.Id && i.X == m.FromX &&
                                                              i.Y == m.FromY)),
                  "仅两项目标格发生变化");
            var c = Copy(fake.State);
            engine = fake.Engine(dir);
            engine.Remember(snapshot(c));
            engine.Remember(snapshot(c));
            check(engine.CanUndo && engine.Depth == 3, "重载磁盘历史，重启和重复分析 C 不会覆盖 B");
            int count = fake.Calls;
            first().X += 150;
            check(Blocked(engine.Undo) && fake.Calls == count, "分析后发生手动调整时停止恢复");
            fake.State = Copy(c);
            fake.Interrupt = true;
            check(Blocked(engine.Undo) && Desktop.Same(fake.State, c) && engine.Depth == 3,
                  "恢复中断回退到 C，B 仍可恢复");
            engine.Undo();
            check(engine.Depth == 2 && Desktop.Same(fake.State, r.Native), "从优化结果 C 回到 B");
            engine = fake.Engine(dir);
            engine.Remember(snapshot(fake.State));
            engine.Undo();
            check(Desktop.Same(fake.State, a) && engine.Depth == 1 && !engine.CanUndo, "重启后从 B 继续回到 A");
            engine.Remember(snapshot(a));
            check(Blocked(engine.Undo) && engine.Depth == 1, "不会从 A 反跳到 B 或 C");
            var redirected = Copy(r.Native);
            var f1 = redirected.Items.Single(i => i.ParsingName == m1.Id);
            var f2 = redirected.Items.Single(i => i.ParsingName == m2.Id);
            f1.X = m2.FromX;
            f1.Y = m2.FromY;
            f2.X = m1.FromX;
            f2.Y = m1.FromY;
            engine.Remember(r);
            engine.Remember(snapshot(redirected));
            fake.State = redirected;
            engine.Undo();
            check(Desktop.Same(fake.State, r.Native), "可还原互换格子的两个原有项目");
            var extra = new Entry { ParsingName = @"C:\Fixture\Desktop\new.md", Name = "new.md", X = m1.FromX,
                                    Y = m1.FromY };
            fake.State = Copy(c);
            fake.State.Items = fake.State.Items.Concat(new[] { extra }).ToArray();
            engine.Remember(snapshot(fake.State));
            count = fake.Calls;
            check(Blocked(engine.Undo) && fake.Calls == count, "原位置被新增文件占用，停止恢复");
            extra.X = 777;
            extra.Y = 600;
            engine.Remember(snapshot(fake.State));
            engine.Undo();
            check(first().X == m1.FromX &&
                      fake.State.Items.Any(i => i.ParsingName == extra.ParsingName && i.X == 777 && i.Y == 600),
                  "新增图标原位保留，恢复跳过仅新增项目造成的重复布局");
            for (int n = 0; n < 55; n++)
            {
                var shifted = Copy(r.Native);
                shifted.Items[0].X = n;
                engine.Remember(snapshot(shifted));
            }
            check(engine.Depth == 50, "只保留最近 50 次不同布局");
        }
    }
    static class TrayChecks
    {
        internal static void Run(string directory)
        {
            Directory.CreateDirectory(directory);
            Exception failure = null;
            Control.CheckForIllegalCrossThreadCalls = true;
            Records.Root = Path.Combine(directory, "按钮流程记录");
            var fake = new SimulatedDesktop();
            fake.State = SimulatedDesktop.Copy(SelfChecks.Fixture().Native);
            using (var app = new TrayApp(fake.Engine(Records.Root), () => SelfChecks.Fixture())) using (
                var starter = new System.Windows.Forms.Timer { Interval = 50 })
            {
                app.Popup.Opacity = 0;
                app.OpenPopup();
                starter.Tick += async (s, e) =>
                {
                    starter.Stop();
                    try
                    {
                        await Steps(app, fake, directory);
                    }
                    catch (Exception error)
                    {
                        failure = error;
                    }
                    finally
                    {
                        app.ExitThread();
                    }
                };
                starter.Start();
                Application.Run(app);
            }
            if (failure != null)
                throw failure;
        }
        static async Task Wait(Task task)
        {
            if (await Task.WhenAny(task, Task.Delay(90000)) != task)
                throw new TimeoutException("托盘操作未完成");
            await task;
        }
        static async Task Steps(TrayApp app, SimulatedDesktop fake, string directory)
        {
            var checks = new List<string>();
            Action<bool, string> check = (ok, text) =>
            {
                if (!ok)
                    throw new InvalidOperationException(text + " " + app.ErrorText);
                checks.Add("通过：" + text);
            };
            var record = SelfChecks.Fixture();
            var p = app.Popup;
            var about = TrayApp.AboutText();
            check(about.Contains("@DENGYaqi") && about.Contains("Apache License") &&
                  about.Contains("https://github.com/DENGYaqi/DeskNest"), "关于页面包含创始人、项目归属和许可");
            check(app.language.DropDownItems.Count == 4 &&
                      ((ToolStripMenuItem)app.language.DropDownItems[Ui.Index]).Checked,
                  "当前语言菜单");

            Action<string> save = name => p.SaveImage(Path.Combine(directory, name + ".png"));
            await Wait(app.Pending);
            check(app.Stage == TrayStage.Idle && p.Primary.Text == Ui.T("开始分析") && p.Primary.Enabled &&
                      !p.Undo.Visible && !p.Details.Visible,
                  "启动时仅有开始分析，隐藏恢复和结果");
            string historyPath = Path.Combine(Records.Root, "布局历史.json");
            check(File.Exists(historyPath) &&
                      Desktop.Same(Records.Serializer()
                                       .Deserialize<List<LayoutBackup>>(File.ReadAllText(historyPath))
                                       .Last()
                                       .Original,
                                   record.Native),
                  "未点击任何按钮已经记录模拟坐标");
            var work = Screen.FromControl(p).WorkingArea;
            int gap = work.Right - p.Right;
            check(gap > 0 && gap == work.Bottom - p.Bottom && gap <= 48, "面板固定在工作区右下，避开任务栏");
            save("01_待分析");
            p.Primary.PerformClick();
            check(!p.Primary.Visible && !p.Details.Visible && p.Progress.Visible,
                  "分析时只显示进度，不展示结果");
            check(p.Right == work.Right - gap && p.Bottom == work.Bottom - gap, "进度条状态仍停靠在右下角");
            p.SetPercent(67);
            save("02_分析中");
            p.Minimize.PerformClick();
            check(!p.Visible, "点击减号隐藏面板，进度回调不会重新打开");
            app.OpenPopup();
            await Wait(app.Pending);
            check(p.Progress.Value == 100 && app.Stage == TrayStage.Ready && app.Record.PropertiesComplete,
                  "收起和重新打开时继续分析，完成后进度达 100%");
            check(Directory.GetFiles(Records.Root).Length == 1, "只保存布局历史");
            check(p.Details.Visible && app.Viewer == null && !p.Progress.Visible && fake.Calls == 0,
                  "不自动展开结果或调整布局");
            check(app.Moves.Count == 2 && app.Moves[0].ToColumn == 12 && app.Moves[1].ToColumn == 10 &&
                      app.Moves.All(m => m.ToRow == 2),
                  "按钮流程与独立采集生成同一数量的建议");
            var history = Records.Serializer().Deserialize<List<LayoutBackup>>(File.ReadAllText(historyPath));
            check(p.Undo.Visible &&
                      p.Undo.Enabled == (history.Count > 1 && record.Native.AutoArrangeHResult == 1) &&
                      p.Primary.Text == Ui.T("一键优化") && p.Undo.Text == Ui.T("一键恢复") &&
                      p.Right == work.Right - gap && p.Bottom == work.Bottom - gap,
                  "分析后双按钮固定在右下，恢复状态对应可用历史");
            save("03_已分析");
            app.OpenDetails();
            check(app.Viewer != null && app.Viewer.Visible && p.Visible, "仅通过详情显示分析结果");
            if (app.Viewer.PreviewLink.Visible)
            {
                app.Viewer.PreviewLink.PerformClick();
                await Wait(app.Pending);
                check(app.Marks != null && app.Marks.IsClickThrough && p.Visible && fake.Calls == 0,
                      "桌面标记可穿透，不触发移动");
                app.OpenPopup();
                if (app.Moves.Count > 1)
                {
                    p.Primary.PerformClick();
                    await Wait(app.Pending);
                    check(app.Index == 1, "下一个标记与优化按钮互相独立");
                }
                app.EndPreview();
                app.OpenPopup();
                check(app.Stage == TrayStage.Ready && app.Marks == null, "清除预览返回方案");
                await app.PreviewNext();
                app.Record.Native.Items[0].X++;
                await app.Watch();
                app.Record.Native.Items[0].X--;
                check(app.Stage == TrayStage.Error && app.Marks == null && fake.Calls == 0, "过期预览自动失效");
            }
            else
                app.Viewer.Close();
            var fixture = SelfChecks.Fixture();
            fake.State = SimulatedDesktop.Copy(fixture.Native);
            if (app.Viewer != null && !app.Viewer.IsDisposed)
                app.Viewer.Close();
            app.LoadReady(fixture, Analysis.Plan(fixture));
            app.OpenPopup();
            check(p.Primary.Text == Ui.T("一键优化") && p.State.Text == Ui.T("分析完成") && p.Details.Visible,
                  "完成后主按钮为一键优化，隐藏分析结果");
            save("04_模拟可优化");
            p.Primary.PerformClick();
            await Wait(app.Pending);
            check(app.Stage == TrayStage.Done && fake.Calls == 1 && p.Undo.Visible && p.Undo.Enabled &&
                      p.Primary.Text == Ui.T("开始分析"),
                  "优化后可以立即一键恢复");
            save("05_模拟优化完成");
            p.Undo.PerformClick();
            await Wait(app.Pending);
            check(Desktop.Same(fake.State, fixture.Native) && !p.Undo.Enabled,
                  "模拟恢复还原全部格子，无更早记录时按钮置灰");
            save("06_模拟已恢复");
            app.LoadReady(fixture, Analysis.Plan(fixture));
            app.OpenPopup();
            app.OpenDetails();
            app.Viewer.Optimize.PerformClick();
            await Wait(app.Pending);
            check(app.Stage == TrayStage.Done && p.Visible && p.Undo.Visible && fake.Calls == 3,
                  "详情中的一键优化沿用同一方案并返回托盘");
            p.Undo.PerformClick();
            await Wait(app.Pending);
            app.SetMode(true);
            check(app.Stage == TrayStage.Idle && app.Record == null && p.Primary.Text == Ui.T("开始分析"),
                  "切换模式后须重新分析");
            app.SetMode(false);
            app.LoadReady(fixture, Analysis.Preview(fixture, new HashSet<string>()));
            check(p.State.Text == Ui.T("暂无调整建议") && p.Primary.Text == Ui.T("一键优化") &&
                      !p.Primary.Enabled,
                  "无有效候选时不会执行优化");
            check(Desktop.Same(fake.State, record.Native), "恢复后模拟桌面坐标未变");
            File.WriteAllLines(Path.Combine(directory, "托盘界面核对.txt"), checks, new UTF8Encoding(true));
        }
    }
}

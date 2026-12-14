using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Collections.Generic;
using DesktopLayoutNative;

namespace DeskNest
{
    // Keep only verified frames, with just enough information to restore icon positions.
    sealed class LayoutBackup
    {
        public Snapshot Original;

        public ScreenRecord[] Screens;
        public Dictionary<string, string> Created;
        public string RecordId;
    }

    sealed class LayoutEngine
    {
        readonly Func<Snapshot> capture;
        readonly Action<Snapshot, Entry[], Action> position;
        readonly bool real;

        readonly string historyFile;
        List<LayoutBackup> history;
        internal LayoutEngine(string root, Func<Snapshot> read, Action<Snapshot, Entry[], Action> write)
        {
            capture = read;
            position = write;
            historyFile = Path.Combine(root, "布局历史.json");
        }
        internal LayoutEngine() : this(Records.Root, Desktop.Capture, Desktop.Position)
        {
            real = true;
        }

        static LayoutBackup Frame(SnapshotRecord record, Snapshot snapshot)
        {
            return new LayoutBackup {
                Original = snapshot, Screens = record.Screens.ToArray(), RecordId = record.Id,
                Created = record.Items.Where(i => i.Kind != "系统图标").ToDictionary(i => i.Id, i => i.Created)
            };
        }
        void Commit(List<LayoutBackup> next)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(historyFile));
            if (next.Count > 50)
                next = next.Skip(next.Count - 50).ToList();
            string tmp = historyFile + "." + Guid.NewGuid().ToString("N") + ".tmp";
            byte[] bytes = Encoding.UTF8.GetBytes(Records.Json(next));
            using (var stream = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }
            Require(File.ReadAllBytes(tmp).SequenceEqual(bytes), Ui.T("布局记录校验未通过。"));
            if (File.Exists(historyFile))
                File.Replace(tmp, historyFile, null);
            else
                File.Move(tmp, historyFile);
            history = next;
        }
        static bool Identical(LayoutBackup a, LayoutBackup b)
        {
            return Desktop.Same(a.Original, b.Original) && Records.Json(a.Screens) == Records.Json(b.Screens) &&
                   a.Created.Count == b.Created.Count &&
                   a.Created.All(i => b.Created.ContainsKey(i.Key) && b.Created[i.Key] == i.Value);
        }
        internal void Remember(SnapshotRecord record)
        {
            Require(record.PositionsStable && record.Native != null, Ui.T("记录时桌面已变化，请重新分析。"));
            var current = Frame(record, record.Native);
            if (history == null)
            {
                if (File.Exists(historyFile))
                {
                    var saved = Records.Serializer().Deserialize<List<LayoutBackup>>(
                        File.ReadAllText(historyFile, Encoding.UTF8));
                    Require(saved != null && saved.Count > 0 &&
                                saved.All(f => f != null && f.Screens != null && f.Original != null &&
                                               f.Created != null),
                            Ui.T("布局历史不完整，已保留原记录。"));
                    history = saved;
                }
                else
                {
                    Commit(new List<LayoutBackup> { current });
                    return;
                }
            }
            if (!Identical(history.Last(), current))
                Commit(new List<LayoutBackup>(history) { current });
        }
        internal int Depth
        {
            get {
                return history == null ? 0 : history.Count;
            }
        }
        static Entry[] Difference(LayoutBackup current, LayoutBackup previous)
        {
            var live = current.Original.Items.ToDictionary(i => i.ParsingName);
            return previous.Original.Items
                .Where(i =>
                       {
                           string id = i.ParsingName;
                           return live.ContainsKey(id) && current.Created.ContainsKey(id) &&
                                  previous.Created.ContainsKey(id) &&
                                  !string.IsNullOrEmpty(current.Created[id]) &&
                                  current.Created[id] == previous.Created[id] && !At(live[id], i);
                       })
                .ToArray();
        }
        int PreviousIndex()
        {
            for (int i = Depth - 2; i >= 0; i--)
                if (Difference(history.Last(), history[i]).Length != 0)
                    return i;
            return -1;
        }
        internal bool CanUndo
        {
            get {
                return PreviousIndex() >= 0;
            }
        }
        static bool At(Entry a, Entry b)
        {
            return a.X == b.X && a.Y == b.Y;
        }
        static bool SameGrid(Snapshot a, Snapshot b)
        {
            return a.AutoArrangeHResult == 1 && b.AutoArrangeHResult == 1 && a.ViewMode == b.ViewMode &&
                   a.SpacingX > 0 && a.SpacingY > 0 && a.SpacingX == b.SpacingX && a.SpacingY == b.SpacingY;
        }
        static Snapshot Expected(Snapshot original, Entry[] targets)
        {
            var map = targets.ToDictionary(t => t.ParsingName);
            return new Snapshot {
                AutoArrangeHResult = original.AutoArrangeHResult, SpacingX = original.SpacingX,
                SpacingY = original.SpacingY, ViewMode = original.ViewMode,
                Items = original.Items.Select(i => map.ContainsKey(i.ParsingName) ? map[i.ParsingName] : i)
                            .ToArray()
            };
        }
        static void Require(bool ok, string reason)
        {
            if (!ok)
                throw new InvalidOperationException(reason);
        }
        static void ValidateTargets(Snapshot state, Entry[] changes, ScreenRecord[] screens,
                                    bool restoring = false)
        {
            Require(state.AutoArrangeHResult == 1, Ui.T("请先在桌面关闭自动排列，助手不会修改此设置。"));
            Require(changes.Length > 0 &&
                        changes.Select(c => c.ParsingName).Distinct().Count() == changes.Length,
                    Ui.T("没有有效的调整方案。"));
            var relocating = new HashSet<string>(changes.Select(c => c.ParsingName));
            var known = state.Items.ToDictionary(i => i.ParsingName);
            int left = screens.Min(s => s.Left), top = screens.Min(s => s.Top);
            foreach (var c in changes)
            {
                Require(known.ContainsKey(c.ParsingName) && !c.ParsingName.StartsWith("::"),
                        Ui.T("图标缺失或属于系统项目。"));
                var src = known[c.ParsingName];
                var screen =
                    screens.FirstOrDefault(s => src.X + left >= s.Left && src.X + left < s.Left + s.Width &&
                                                src.Y + top >= s.Top && src.Y + top < s.Top + s.Height);
                Require(screen != null && c.X + left >= screen.WorkLeft &&
                            c.X + left < screen.WorkLeft + screen.WorkWidth && c.Y + top >= screen.WorkTop &&
                            c.Y + top < screen.WorkTop + screen.WorkHeight && c.X >= screen.OriginX &&
                            c.Y >= screen.OriginY && c.X - screen.OriginX < screen.Columns * state.SpacingX &&
                            c.Y - screen.OriginY < screen.Rows * state.SpacingY &&
                            (c.X - screen.OriginX) % state.SpacingX == 0 &&
                            (c.Y - screen.OriginY) % state.SpacingY == 0 &&
                            (src.X - screen.OriginX) % state.SpacingX == 0 &&
                            (src.Y - screen.OriginY) % state.SpacingY == 0,
                        Ui.T("格子超出原屏幕或未对齐。"));
                Require(!state.Items.Any(i => (!restoring || !relocating.Contains(i.ParsingName)) &&
                                              Math.Abs((long)i.X - c.X) < state.SpacingX * 0.95 &&
                                              Math.Abs((long)i.Y - c.Y) < state.SpacingY * 0.95),
                        Ui.T("目标格子已被占用，请重新分析。"));
            }
            Require(changes.GroupBy(t => new { t.X, t.Y }).All(g => g.Count() == 1), Ui.T("目标格子冲突。"));
        }
        void ApplyAndCheck(Snapshot before, Entry[] changes, Action submitting)
        {
            var expected = Expected(before, changes);
            position(before, changes, submitting);
            for (int i = 0; i < 5; i++)
            {
                if (i > 0 && real)
                    Thread.Sleep(100);
                if (Desktop.Same(expected, capture()))
                    return;
            }
            throw new InvalidOperationException(Ui.T("调整后的图标与方案不一致。"));
        }

        internal void Optimize(SnapshotRecord record, List<MoveRecord> plan)
        {
            Require(record.PropertiesComplete && record.PositionsStable && Analysis.GridValid(record),
                    Ui.T("原始布局不可用。"));
            if (real)
                Require(Collector.CheckCurrent(record).Count == 0, Ui.T("桌面已变化，请重新分析。"));
            var before = capture();
            Require(Desktop.Same(before, record.Native) && SameGrid(before, record.Native),
                    Ui.T("桌面已变化或自动排列已开启。"));
            var items = record.Items.ToDictionary(i => i.Id);
            var selected = plan.Where(m => m.Selected).ToArray();
            Require(selected.All(m => !m.Locked && items.ContainsKey(m.Id) && items[m.Id].Kind != "系统图标" &&
                                      items[m.Id].AllowSuggestion && items[m.Id].X == m.FromX &&
                                      items[m.Id].Y == m.FromY),
                    Ui.T("方案包含锁定项目。"));
            var targets =
                selected.Select(m => new Entry { Name = m.Name, ParsingName = m.Id, X = m.ToX, Y = m.ToY })
                    .ToArray();
            var screens = record.Screens.ToArray();
            ValidateTargets(before, targets, screens);
            Remember(record);
            var after = Expected(before, targets);
            var next = new List<LayoutBackup>(history) { Frame(record, after) };
            Execute(before, targets, screens, history.Last().Created, next);
        }

        // Pop the current frame only after Shell confirmed every position. Never push a restored frame.
        internal void Undo()
        {
            int index = PreviousIndex();
            Require(index >= 0, Ui.T("没有可恢复的上次布局。"));
            var current = history.Last();
            var prior = history[index];
            var now = capture();
            Require(Desktop.Same(now, current.Original), Ui.T("桌面已变化，请先重新分析。"));
            Require(SameGrid(now, prior.Original) && (!real || (Collector.ScreensMatch(current.Screens) &&
                                                                Collector.ScreensMatch(prior.Screens))),
                    Ui.T("屏幕、缩放或图标间距已变化，已暂停恢复。"));
            var targets = Difference(current, prior);
            ValidateTargets(now, targets, prior.Screens, true);
            var result = Expected(now, targets);
            var next = history.Take(index).ToList();
            next.Add(new LayoutBackup { Original = result, RecordId = prior.RecordId, Created = current.Created,
                                        Screens = current.Screens });
            Execute(now, targets, current.Screens, current.Created, next);
        }

        void Execute(Snapshot before, Entry[] targets, ScreenRecord[] screens,
                     Dictionary<string, string> created, List<LayoutBackup> next)
        {
            // The durable stack already contains the complete before-image for both actions.
            bool submitted = false;
            try
            {
                if (real)
                {
                    Require(Collector.ScreensMatch(screens), Ui.T("显示区域已变化。"));
                    foreach (var t in targets)
                        Require(SameFile(t.ParsingName, created), Ui.T("文件身份已变化，请重新分析。"));
                }
                ApplyAndCheck(before, targets, () => submitted = true);
                Commit(next);
            }
            catch (Exception error)
            {
                if (!submitted)
                    throw;
                try
                {
                    Rollback(before, targets, screens, created);
                }
                catch (Exception recovery)
                {
                    throw new InvalidOperationException(Ui.T("未能完整回退，原始记录已保留，请重新分析。"),
                                                        new AggregateException(error, recovery));
                }
                throw new InvalidOperationException(Ui.T("未能完成，已核对原位。"), error);
            }
        }
        static bool SameFile(string id, Dictionary<string, string> created)
        {
            return created.ContainsKey(id) && !string.IsNullOrEmpty(created[id]) &&
                   (File.Exists(id) || Directory.Exists(id)) &&
                   File.GetCreationTimeUtc(id).ToString("o") == created[id];
        }
        void Rollback(Snapshot before, Entry[] targets, ScreenRecord[] screens,
                      Dictionary<string, string> created)
        {
            var now = capture();
            Require(SameGrid(now, before) && (!real || Collector.ScreensMatch(screens)),
                    Ui.T("显示区域已变化，暂停回退。"));
            var original = before.Items.ToDictionary(i => i.ParsingName);
            var live = now.Items.ToDictionary(i => i.ParsingName);
            var changes = new List<Entry>();
            foreach (var target in targets)
            {
                string id = target.ParsingName;
                Require(live.ContainsKey(id) && original.ContainsKey(id), Ui.T("图标已被移除或更名。"));
                if (At(live[id], original[id]))
                    continue;
                Require(At(live[id], target) && (!real || SameFile(id, created)),
                        Ui.T("有图标被手动调整，已暂停回退。"));
                changes.Add(original[id]);
            }
            if (changes.Count == 0)
                return;
            var reverse = changes.ToArray();
            ValidateTargets(now, reverse, screens, true);
            ApplyAndCheck(now, reverse,
                          () =>
                          {});
        }
    }
}

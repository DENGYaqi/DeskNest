using System;
using System.IO;
using System.Linq;
using System.Threading;
using DesktopLayoutNative;

namespace DeskNest
{
    // Separate from SelfChecks. Only a disposable hosted VM may run this test.
    internal static class ExplorerCheck
    {
        static void Expect(bool ok, string reason)
        {
            if (!ok) throw new InvalidOperationException(reason);
        }

        [STAThread]
        static int Main()
        {
            try
            {
                Expect(Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true" &&
                       Environment.GetEnvironmentVariable("DESKNEST_TEST_MACHINE") == "github-hosted" &&
                       Environment.GetEnvironmentVariable("GITHUB_REPOSITORY_ID") == "1495799579" &&
                       Environment.GetEnvironmentVariable("GITHUB_REF") == "refs/heads/main",
                       "Requires the upstream hosted Windows runner.");
                Ui.Index = 1;
                var group = "Fixture" + Guid.NewGuid().ToString("N").Substring(0, 8);
                Records.Root = Path.Combine(Path.GetTempPath(), group);
                var folder = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                var ids = Enumerable.Range(1, 3).Select(i => Path.Combine(folder, group + " v" + i + ".txt")).ToArray();
                Expect(Desktop.Capture().AutoArrangeHResult == 1, "Explorer auto-arrange must be off.");
                foreach (var id in ids)
                    using (File.CreateText(id)) { }

                SnapshotRecord initial = null;
                for (int i = 0; i < 20; i++)
                {
                    Thread.Sleep(500);
                    initial = Collector.Capture();
                    if (initial.PositionsStable && ids.All(id => initial.Items.Any(t => t.Id == id))) break;
                }
                Expect(initial.PositionsStable && ids.All(id => initial.Items.Any(t => t.Id == id)),
                       "Explorer did not detect test files.");
                var screen = initial.Screens.Single();
                var state = initial.Native;
                int col = screen.Columns - 1;
                Expect(col >= 6 && screen.Rows >= 4, "Insufficient space.");
                Func<int,int,int,Entry> target = (i, x, y) => new Entry {
                    ParsingName = ids[i], X = screen.OriginX + (x-1)*state.SpacingX,
                    Y = screen.OriginY + (y-1)*state.SpacingY
                };
                var placement = new[] { target(0,col,1), target(1,col-3,3), target(2,col,3) };
                var gap = target(1,col,2);
                Expect(!placement.Concat(new[] {gap}).Any(t => state.Items.Any(o =>
                    Math.Abs(t.X-o.X) < state.SpacingX && Math.Abs(t.Y-o.Y) < state.SpacingY)), "Fixture area busy.");
                Desktop.Position(state, placement, () => { });
                Thread.Sleep(900);
                var record = Collector.Capture();
                Expect(placement.All(t => record.Items.Any(o => t.ParsingName==o.Id && t.X==o.X && t.Y==o.Y)),
                       "Explorer did not accept the fixture.");
                var engine = new LayoutEngine();
                engine.Remember(record);
                Collector.Enrich(record, n => { }, CancellationToken.None);
                var plan = Analysis.Plan(record);
                var move = plan.Single(m => m.Selected);
                Expect(move.Id == ids[1] && move.ToX == gap.X && move.ToY == gap.Y, "Unexpected suggestion.");
                Expect(Desktop.Same(record.Native, Desktop.Capture()), "Analysis changed positions.");
                engine.Optimize(record, plan);
                Expect(Desktop.Capture().Items.Any(o => o.ParsingName == ids[1] && o.X == gap.X && o.Y == gap.Y),
                       "Expected icon not moved.");
                engine = new LayoutEngine();
                engine.Remember(Collector.Capture());
                engine.Undo();
                Expect(Desktop.Same(record.Native, Desktop.Capture()) && !engine.CanUndo, "Restore mismatch.");
                Console.WriteLine("Explorer: one test icon moved, history reopened, all positions restored.");
                return 0;
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error);
                return 1;
            }
        }
    }
}

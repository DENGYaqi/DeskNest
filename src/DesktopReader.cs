using DeskNest;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

namespace DesktopLayoutNative
{
    [StructLayout(LayoutKind.Sequential)]
    public struct Point
    {
        public int X;
        public int Y;
    }
    public class Entry
    {
        public string Name;
        public string ParsingName;
        public int X;
        public int Y;
    }
    public class Snapshot
    {
        public int SpacingX;
        public int SpacingY;
        public uint ViewMode;
        public int AutoArrangeHResult;
        public Entry[] Items;
    }

    [ComImport, Guid("6D5140C1-7436-11CE-8034-00AA006009FA"),
     InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IServiceProvider
    {
        [PreserveSig]
        int QueryService(ref Guid service, ref Guid iid, out IntPtr result);
    }
    [ComImport, Guid("000214E2-0000-0000-C000-000000000046"),
     InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellBrowser
    {
        [PreserveSig]
        int GetWindow(out IntPtr window);
        [PreserveSig]
        int ContextSensitiveHelp([MarshalAs(UnmanagedType.Bool)] bool enter);
        [PreserveSig]
        int InsertMenusSB(IntPtr menu, IntPtr widths);
        [PreserveSig]
        int SetMenuSB(IntPtr menu, IntPtr oleMenu, IntPtr active);
        [PreserveSig]
        int RemoveMenusSB(IntPtr menu);
        [PreserveSig]
        int SetStatusTextSB([MarshalAs(UnmanagedType.LPWStr)] string text);
        [PreserveSig]
        int EnableModelessSB([MarshalAs(UnmanagedType.Bool)] bool enable);
        [PreserveSig]
        int TranslateAcceleratorSB(IntPtr message, ushort id);
        [PreserveSig]
        int BrowseObject(IntPtr pidl, uint flags);
        [PreserveSig]
        int GetViewStateStream(uint mode, out IntPtr stream);
        [PreserveSig]
        int GetControlWindow(uint id, out IntPtr window);
        [PreserveSig]
        int SendControlMsg(uint id, uint message, IntPtr wparam, IntPtr lparam, out IntPtr result);
        [PreserveSig]
        int QueryActiveShellView(out IntPtr view);
        [PreserveSig]
        int OnViewWindowActive(IntPtr view);
        [PreserveSig]
        int SetToolbarItems(IntPtr buttons, uint count, uint flags);
    }
    [ComImport, Guid("cde725b0-ccc9-4519-917e-325d72fab4ce"),
     InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IFolderView
    {
        [PreserveSig]
        int GetCurrentViewMode(out uint mode);
        [PreserveSig]
        int SetCurrentViewMode(uint mode);
        [PreserveSig]
        int GetFolder(ref Guid iid, out IntPtr folder);
        [PreserveSig]
        int Item(int index, out IntPtr pidl);
        [PreserveSig]
        int ItemCount(uint flags, out int count);
        [PreserveSig]
        int Items(uint flags, ref Guid iid, out IntPtr items);
        [PreserveSig]
        int GetSelectionMarkedItem(out int index);
        [PreserveSig]
        int GetFocusedItem(out int index);
        [PreserveSig]
        int GetItemPosition(IntPtr pidl, out Point position);
        [PreserveSig]
        int GetSpacing(out Point spacing);
        [PreserveSig]
        int GetDefaultSpacing(out Point spacing);
        [PreserveSig]
        int GetAutoArrange();
        [PreserveSig]
        int SelectItem(int index, uint flags);
        [PreserveSig]
        int SelectAndPositionItems(uint count,
                                   [In, MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 0)] IntPtr[] items,
                                   [In, MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 0)] Point[] positions,
                                   uint flags);
    }
    [ComImport, Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe"),
     InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItem
    {
        [PreserveSig]
        int BindToHandler(IntPtr context, ref Guid handler, ref Guid iid, out IntPtr result);
        [PreserveSig]
        int GetParent(out IntPtr parent);
        [PreserveSig]
        int GetDisplayName(uint format, out IntPtr name);
        [PreserveSig]
        int GetAttributes(uint mask, out uint attributes);
        [PreserveSig]
        int Compare(IntPtr other, uint hint, out int order);
    }

    public static class Desktop
    {
        [DllImport("shell32.dll", PreserveSig = true)]
        static extern int SHCreateItemWithParent(IntPtr parentPidl, IntPtr folder, IntPtr childPidl,
                                                 ref Guid iid,
                                                 [MarshalAs(UnmanagedType.Interface)] out IShellItem item);
        static void Check(int hr)
        {
            if (hr < 0)
                Marshal.ThrowExceptionForHR(hr);
        }
        static T Sta<T>(Func<T> action)
        {
            T result = default(T);
            Exception failure = null;
            var thread = new Thread(() =>
                                    {
                                        try
                                        {
                                            result = action();
                                        }
                                        catch (Exception e)
                                        {
                                            failure = e;
                                        }
                                    });
            thread.IsBackground = true;
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
            if (failure != null)
                throw new InvalidOperationException("Windows desktop Shell call failed", failure);
            return result;
        }
        sealed class Connection : IDisposable
        {
            public IFolderView View;
            public Dictionary<string, IntPtr> Pidls =
                new Dictionary<string, IntPtr>(StringComparer.OrdinalIgnoreCase);
            public Snapshot State;
            IntPtr folder;
            object windows, desktopWindow, browserObject, viewObject;
            string DisplayName(IShellItem item, uint format)
            {
                IntPtr text;
                Check(item.GetDisplayName(format, out text));
                try
                {
                    return Marshal.PtrToStringUni(text);
                }
                finally
                {
                    Marshal.FreeCoTaskMem(text);
                }
            }
            public Connection()
            {
                try
                {
                    Connect();
                }
                catch
                {
                    Dispose();
                    throw;
                }
            }
            void Connect()
            {
                windows = Activator.CreateInstance(
                    Type.GetTypeFromCLSID(new Guid("9BA05972-F6A8-11CF-A442-00A0C90A8F39")));
                object location = 0, root = null;
                int window;
                desktopWindow = ((dynamic)windows).FindWindowSW(ref location, ref root, 8, out window, 1);
                if (desktopWindow == null)
                    throw new InvalidOperationException(Ui.T("真实桌面 Shell 未找到。"));
                var service = new Guid("4C96BE40-915C-11CF-99D3-00AA004AE837");
                var browserId = new Guid("000214E2-0000-0000-C000-000000000046");
                IntPtr browserPointer;
                Check(((IServiceProvider)desktopWindow)
                          .QueryService(ref service, ref browserId, out browserPointer));
                try
                {
                    browserObject = Marshal.GetObjectForIUnknown(browserPointer);
                }
                finally
                {
                    Marshal.Release(browserPointer);
                }
                IntPtr viewPointer;
                Check(((IShellBrowser)browserObject).QueryActiveShellView(out viewPointer));
                try
                {
                    viewObject = Marshal.GetObjectForIUnknown(viewPointer);
                }
                finally
                {
                    Marshal.Release(viewPointer);
                }
                View = (IFolderView)viewObject;
                var folderId = new Guid("000214E6-0000-0000-C000-000000000046");
                Check(View.GetFolder(ref folderId, out folder));
                Point spacing;
                uint mode;
                int count;
                Check(View.GetSpacing(out spacing));
                Check(View.GetCurrentViewMode(out mode));
                Check(View.ItemCount(2, out count));
                var entries = new List<Entry>();
                for (int index = 0; index < count; index++)
                {
                    IntPtr pidl;
                    Check(View.Item(index, out pidl));
                    bool retained = false;
                    try
                    {
                        var itemId = new Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe");
                        IShellItem item;
                        Check(SHCreateItemWithParent(IntPtr.Zero, folder, pidl, ref itemId, out item));
                        try
                        {
                            string name = DisplayName(item, 0), parsing = DisplayName(item, 0x80028000);
                            Point position;
                            Check(View.GetItemPosition(pidl, out position));
                            Pidls.Add(parsing, pidl);
                            retained = true;
                            entries.Add(new Entry { Name = name, ParsingName = parsing, X = position.X,
                                                    Y = position.Y });
                        }
                        finally
                        {
                            Marshal.ReleaseComObject(item);
                        }
                    }
                    finally
                    {
                        if (!retained)
                            Marshal.FreeCoTaskMem(pidl);
                    }
                }
                State = new Snapshot { SpacingX = spacing.X, SpacingY = spacing.Y, ViewMode = mode,
                                       AutoArrangeHResult = View.GetAutoArrange(), Items = entries.ToArray() };
            }
            public void Dispose()
            {
                foreach (var pidl in Pidls.Values)
                    Marshal.FreeCoTaskMem(pidl);
                if (folder != IntPtr.Zero)
                    Marshal.Release(folder);
                // 接口可能共享 RCW；保持引用至 STA 线程结束，避免重复释放同一 COM 对象。
                GC.KeepAlive(windows);
                GC.KeepAlive(desktopWindow);
                GC.KeepAlive(browserObject);
                GC.KeepAlive(viewObject);
            }
        }
        public static Snapshot Capture()
        {
#if SIMULATION
            throw new InvalidOperationException("Shell capture disabled in tests.");
#else
            return Sta(() =>
                       { using (var c = new Connection()) return c.State; });
#endif
        }
        public static bool Same(Snapshot a, Snapshot b)
        {
            if (a.SpacingX != b.SpacingX || a.SpacingY != b.SpacingY || a.ViewMode != b.ViewMode ||
                a.AutoArrangeHResult != b.AutoArrangeHResult || a.Items.Length != b.Items.Length)
                return false;
            var index = a.Items.ToDictionary(i => i.ParsingName);
            return b.Items.All(i => index.ContainsKey(i.ParsingName) && index[i.ParsingName].X == i.X &&
                                    index[i.ParsingName].Y == i.Y);
        }
        internal static void Position(Snapshot expected, Entry[] changes, Action submitting)
        {
#if SIMULATION
            throw new InvalidOperationException("Positioning disabled in tests.");
#else
            if (Environment.GetCommandLineArgs().Length != 1)
                throw new InvalidOperationException(Ui.T("命令行模式不允许调整桌面。"));
            Sta(() =>
                {
                    using (var c = new Connection())
                    {
                        if (c.State.AutoArrangeHResult != 1 || !Same(expected, c.State))
                            throw new InvalidOperationException(Ui.T("桌面已变化或自动排列已开启。"));
                        if (changes.Length == 0 ||
                            changes.Select(t => t.ParsingName).Distinct().Count() != changes.Length ||
                            changes.Any(t => !c.Pidls.ContainsKey(t.ParsingName) || t.X < 0 || t.Y < 0))
                            throw new InvalidOperationException(Ui.T("目标坐标或图标无效。"));
                        var ids = changes.Select(t => c.Pidls[t.ParsingName]).ToArray();
                        var points = changes.Select(t => new Point { X = t.X, Y = t.Y }).ToArray();
                        // Only position the supplied PIDLs. Do not select items or alter folder flags.
                        submitting();
                        Check(c.View.SelectAndPositionItems((uint)changes.Length, ids, points, 0x80000080));
                    }
                    return true;
                });
#endif
        }
    }
}

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RobloxAccountManager.Services
{
    public static class MultiInstanceService
    {
        private const int ProcessHandleInformation = 51;
        private const int ObjectNameInformation = 1;
        private const uint STATUS_INFO_LENGTH_MISMATCH = 0xC0000004;
        private const uint PROCESS_DUP_HANDLE = 0x0040;
        private const uint PROCESS_QUERY_INFORMATION = 0x0400;
        private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;
        private const uint DUPLICATE_CLOSE_SOURCE = 0x00000001;
        private const int SW_RESTORE = 9;
        private const uint WM_SYSCOMMAND = 0x0112;
        private const int SC_MINIMIZE = 0xF020;

        [StructLayout(LayoutKind.Sequential)]
        private struct PROCESS_HANDLE_TABLE_ENTRY_INFO
        {
            public IntPtr HandleValue;
            public UIntPtr HandleCount;
            public UIntPtr PointerCount;
            public uint GrantedAccess;
            public uint ObjectTypeIndex;
            public uint HandleAttributes;
            public uint Reserved;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct UNICODE_STRING
        {
            public ushort Length;
            public ushort MaximumLength;
            public IntPtr Buffer;
        }

        [DllImport("ntdll.dll")]
        private static extern uint NtQueryInformationProcess(
            IntPtr ProcessHandle,
            int ProcessInformationClass,
            IntPtr ProcessInformation,
            uint ProcessInformationLength,
            out uint ReturnLength);

        [DllImport("ntdll.dll")]
        private static extern uint NtQueryObject(
            IntPtr Handle,
            int ObjectInformationClass,
            IntPtr ObjectInformation,
            uint ObjectInformationLength,
            out uint ReturnLength);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, uint dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool DuplicateHandle(
            IntPtr hSourceProcessHandle,
            IntPtr hSourceHandle,
            IntPtr hTargetProcessHandle,
            out IntPtr lpTargetHandle,
            uint dwDesiredAccess,
            bool bInheritHandle,
            uint dwOptions);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetCurrentProcess();

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool MoveWindow(IntPtr hWnd, int X, int Y, int nWidth, int nHeight, bool bRepaint);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr hWnd, uint Msg, int wParam, int lParam);

        private static readonly object SyncLock = new object();
        private static readonly object TypeIndexLock = new object();
        private static readonly HashSet<int> UnlockedPids = new HashSet<int>();

        private static int EventObjectTypeIndex = -1;
        private static int MutantObjectTypeIndex = -1;

        private static Mutex SingletonMutex;
        private static bool OwnsSingletonMutex;
        private static FileStream CookiesLockStream;
        private static System.Timers.Timer MonitorTimer;
        private static bool ShouldLockCookies = true;
        private static volatile bool CookiesLockPaused = false;

        public static bool IsEnabled { get; private set; }
        public static bool IsCookiesLocked => CookiesLockStream != null;
        public static bool IsMutexOwned => OwnsSingletonMutex;
        public static int TotalHandlesClosed { get; private set; }

        public static void Initialize(bool enableMultiRoblox, bool lockCookies)
        {
            ShouldLockCookies = lockCookies;
            if (lockCookies)
                AcquireCookiesLock();

            EnsureKernelTypeIndices();

            if (MonitorTimer == null)
            {
                MonitorTimer = new System.Timers.Timer(2000) { AutoReset = true };
                MonitorTimer.Elapsed += (s, e) => BackgroundSweep();
            }

            SetEnabled(enableMultiRoblox);
        }

        public static void SetLockCookiesPreference(bool lockCookies)
        {
            ShouldLockCookies = lockCookies;
            if (lockCookies)
                AcquireCookiesLock();
            else
                ReleaseCookiesLock();
        }

        public static bool SetEnabled(bool enabled)
        {
            IsEnabled = enabled;

            if (enabled)
            {
                if (ShouldLockCookies && !CookiesLockPaused)
                    AcquireCookiesLock();

                bool acquired = TryAcquireSingletonMutex();
                int closed = UnlockAllRobloxProcesses(closeMutexToo: !acquired, bypassGracePeriod: true);
                if (!acquired)
                    acquired = TryAcquireSingletonMutex();

                if (MonitorTimer != null)
                    MonitorTimer.Enabled = true;

                return acquired || closed > 0 || GetActiveTabCount() == 0;
            }
            else
            {
                if (MonitorTimer != null)
                    MonitorTimer.Enabled = false;

                ReleaseSingletonMutex();
                lock (SyncLock)
                    UnlockedPids.Clear();

                return true;
            }
        }

        public static void AcquireCookiesLock()
        {
            lock (SyncLock)
            {
                if (CookiesLockPaused || CookiesLockStream != null) return;

                try
                {
                    string dir = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                        @"Roblox\LocalStorage");
                    if (!Directory.Exists(dir))
                        Directory.CreateDirectory(dir);

                    string file = Path.Combine(dir, "RobloxCookies.dat");
                    CookiesLockStream = new FileStream(file, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
                }
                catch { }
            }
        }

        public static void PauseCookiesLock()
        {
            CookiesLockPaused = true;
            ReleaseCookiesLock();
        }

        public static void ResumeCookiesLock()
        {
            CookiesLockPaused = false;
            if (ShouldLockCookies)
                AcquireCookiesLock();
        }

        public static void ReleaseCookiesLock()
        {
            lock (SyncLock)
            {
                try { CookiesLockStream?.Dispose(); }
                catch { }
                finally { CookiesLockStream = null; }
            }
        }

        public static void RestoreCookiesLockPreference()
        {
            if (ShouldLockCookies && !CookiesLockPaused)
                AcquireCookiesLock();
        }

        private static bool TryAcquireSingletonMutex()
        {
            lock (SyncLock)
            {
                if (OwnsSingletonMutex && SingletonMutex != null)
                    return true;

                try
                {
                    ReleaseSingletonMutexInternal();
                    SingletonMutex = new Mutex(true, "ROBLOX_singletonMutex", out bool createdNew);
                    if (createdNew || SingletonMutex.WaitOne(TimeSpan.Zero, true))
                    {
                        OwnsSingletonMutex = true;
                        return true;
                    }
                }
                catch (AbandonedMutexException)
                {
                    OwnsSingletonMutex = true;
                    return true;
                }
                catch { }

                ReleaseSingletonMutexInternal();
                return false;
            }
        }

        private static void ReleaseSingletonMutex()
        {
            lock (SyncLock)
                ReleaseSingletonMutexInternal();
        }

        private static void ReleaseSingletonMutexInternal()
        {
            try
            {
                if (SingletonMutex != null)
                {
                    if (OwnsSingletonMutex)
                    {
                        try { SingletonMutex.ReleaseMutex(); } catch { }
                    }
                    SingletonMutex.Close();
                    SingletonMutex.Dispose();
                }
            }
            catch { }
            finally
            {
                SingletonMutex = null;
                OwnsSingletonMutex = false;
            }
        }

        private static void BackgroundSweep()
        {
            if (!IsEnabled) return;

            if (ShouldLockCookies && !CookiesLockPaused && CookiesLockStream == null)
                AcquireCookiesLock();

            if (!OwnsSingletonMutex)
                TryAcquireSingletonMutex();

            UnlockAllRobloxProcesses(closeMutexToo: !OwnsSingletonMutex, bypassGracePeriod: false);

            if (!OwnsSingletonMutex)
                TryAcquireSingletonMutex();
        }

        private static void EnsureKernelTypeIndices()
        {
            lock (TypeIndexLock)
            {
                if (EventObjectTypeIndex >= 0 && MutantObjectTypeIndex >= 0)
                    return;

                using var probeEvent = new ManualResetEvent(false);
                using var probeMutex = new Mutex(false);
                IntPtr evHandle = probeEvent.SafeWaitHandle.DangerousGetHandle();
                IntPtr mxHandle = probeMutex.SafeWaitHandle.DangerousGetHandle();

                uint size = 65536;
                IntPtr buf = Marshal.AllocHGlobal((int)size);
                try
                {
                    uint ret;
                    uint st;
                    while ((st = NtQueryInformationProcess(GetCurrentProcess(), ProcessHandleInformation, buf, size, out ret)) == STATUS_INFO_LENGTH_MISMATCH)
                    {
                        Marshal.FreeHGlobal(buf);
                        size = Math.Max(size * 2, ret + 16384);
                        buf = Marshal.AllocHGlobal((int)size);
                    }

                    if (st != 0) return;

                    long count = IntPtr.Size == 8 ? Marshal.ReadInt64(buf, 0) : Marshal.ReadInt32(buf, 0);
                    int header = IntPtr.Size * 2;
                    int entrySize = Marshal.SizeOf(typeof(PROCESS_HANDLE_TABLE_ENTRY_INFO));

                    for (long i = 0; i < count; i++)
                    {
                        IntPtr p = new IntPtr(buf.ToInt64() + header + (i * entrySize));
                        var entry = (PROCESS_HANDLE_TABLE_ENTRY_INFO)Marshal.PtrToStructure(p, typeof(PROCESS_HANDLE_TABLE_ENTRY_INFO));
                        if (entry.HandleValue == evHandle)
                            EventObjectTypeIndex = (int)entry.ObjectTypeIndex;
                        else if (entry.HandleValue == mxHandle)
                            MutantObjectTypeIndex = (int)entry.ObjectTypeIndex;
                    }
                }
                finally
                {
                    Marshal.FreeHGlobal(buf);
                }
            }
        }

        public static int UnlockProcessHandles(int pid, bool closeMutexToo)
        {
            EnsureKernelTypeIndices();
            if (EventObjectTypeIndex < 0)
                return 0;

            IntPtr hProc = OpenProcess(PROCESS_QUERY_INFORMATION | PROCESS_DUP_HANDLE, false, (uint)pid);
            if (hProc == IntPtr.Zero)
                hProc = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION | PROCESS_DUP_HANDLE, false, (uint)pid);
            if (hProc == IntPtr.Zero)
                return 0;

            uint size = 65536;
            IntPtr buf = Marshal.AllocHGlobal((int)size);
            IntPtr nameBuf = Marshal.AllocHGlobal(8192);
            int closed = 0;

            try
            {
                uint ret;
                uint st;
                while ((st = NtQueryInformationProcess(hProc, ProcessHandleInformation, buf, size, out ret)) == STATUS_INFO_LENGTH_MISMATCH)
                {
                    Marshal.FreeHGlobal(buf);
                    size = Math.Max(size * 2, ret + 16384);
                    buf = Marshal.AllocHGlobal((int)size);
                }

                if (st != 0)
                    return 0;

                long count = IntPtr.Size == 8 ? Marshal.ReadInt64(buf, 0) : Marshal.ReadInt32(buf, 0);
                int header = IntPtr.Size * 2;
                int entrySize = Marshal.SizeOf(typeof(PROCESS_HANDLE_TABLE_ENTRY_INFO));
                IntPtr currentProc = GetCurrentProcess();

                for (long i = 0; i < count; i++)
                {
                    IntPtr p = new IntPtr(buf.ToInt64() + header + (i * entrySize));
                    var entry = (PROCESS_HANDLE_TABLE_ENTRY_INFO)Marshal.PtrToStructure(p, typeof(PROCESS_HANDLE_TABLE_ENTRY_INFO));

                    bool isEvent = (int)entry.ObjectTypeIndex == EventObjectTypeIndex;
                    bool isMutant = closeMutexToo && MutantObjectTypeIndex >= 0 && (int)entry.ObjectTypeIndex == MutantObjectTypeIndex;
                    if (!isEvent && !isMutant)
                        continue;

                    if (!DuplicateHandle(hProc, entry.HandleValue, currentProc, out IntPtr hDup, 0, false, 0) || hDup == IntPtr.Zero)
                        continue;

                    string objName = null;
                    try
                    {
                        if (NtQueryObject(hDup, ObjectNameInformation, nameBuf, 8192, out _) == 0)
                        {
                            var ustr = (UNICODE_STRING)Marshal.PtrToStructure(nameBuf, typeof(UNICODE_STRING));
                            if (ustr.Length > 0 && ustr.Buffer != IntPtr.Zero)
                                objName = Marshal.PtrToStringUni(ustr.Buffer, ustr.Length / 2);
                        }
                    }
                    finally
                    {
                        CloseHandle(hDup);
                    }

                    if (string.IsNullOrEmpty(objName))
                        continue;

                    bool shouldClose = objName.EndsWith(@"\ROBLOX_singletonEvent", StringComparison.OrdinalIgnoreCase)
                        || (closeMutexToo && objName.EndsWith(@"\ROBLOX_singletonMutex", StringComparison.OrdinalIgnoreCase));

                    if (shouldClose)
                    {
                        if (DuplicateHandle(hProc, entry.HandleValue, currentProc, out IntPtr hClose, 0, false, DUPLICATE_CLOSE_SOURCE))
                        {
                            if (hClose != IntPtr.Zero)
                                CloseHandle(hClose);
                            closed++;
                        }
                    }
                }
            }
            catch { }
            finally
            {
                Marshal.FreeHGlobal(nameBuf);
                Marshal.FreeHGlobal(buf);
                CloseHandle(hProc);
            }

            if (closed > 0)
                TotalHandlesClosed += closed;

            return closed;
        }

        public static int UnlockAllRobloxProcesses(bool closeMutexToo = false, bool bypassGracePeriod = false)
        {
            int totalClosed = 0;
            var alivePids = new HashSet<int>();

            foreach (Process proc in Process.GetProcessesByName("RobloxPlayerBeta"))
            {
                try
                {
                    int pid = proc.Id;
                    alivePids.Add(pid);

                    if (!bypassGracePeriod)
                    {
                        lock (SyncLock)
                        {
                            if (UnlockedPids.Contains(pid))
                                continue;
                        }

                        double age = 10.0;
                        try { age = (DateTime.Now - proc.StartTime).TotalSeconds; } catch { }
                        bool ready = (proc.MainWindowHandle != IntPtr.Zero && age >= 2.5) || age >= 4.5;
                        if (!ready)
                            continue;
                    }

                    totalClosed += UnlockProcessHandles(pid, closeMutexToo);
                    lock (SyncLock)
                        UnlockedPids.Add(pid);
                }
                catch { }
                finally { proc.Dispose(); }
            }

            lock (SyncLock)
                UnlockedPids.RemoveWhere(p => !alivePids.Contains(p));

            return totalClosed;
        }

        public static HashSet<int> SnapshotRobloxPids()
        {
            var pids = new HashSet<int>();
            foreach (Process proc in Process.GetProcessesByName("RobloxPlayerBeta"))
            {
                try { pids.Add(proc.Id); }
                catch { }
                finally { proc.Dispose(); }
            }
            return pids;
        }

        public static async Task PrepareForLaunchAsync(CancellationToken token = default)
        {
            if (!IsEnabled) return;

            if (ShouldLockCookies && !CookiesLockPaused)
                AcquireCookiesLock();

            DateTime deadline = DateTime.UtcNow.AddSeconds(8);
            while (DateTime.UtcNow < deadline && !token.IsCancellationRequested)
            {
                bool anyBootstrapping = false;
                foreach (Process proc in Process.GetProcessesByName("RobloxPlayerBeta"))
                {
                    try
                    {
                        double age = (DateTime.Now - proc.StartTime).TotalSeconds;
                        if (age < 3.5 && proc.MainWindowHandle == IntPtr.Zero)
                        {
                            anyBootstrapping = true;
                            break;
                        }
                    }
                    catch { }
                    finally { proc.Dispose(); }
                }

                if (!anyBootstrapping) break;
                await Task.Delay(350, token);
            }

            UnlockAllRobloxProcesses(closeMutexToo: !OwnsSingletonMutex, bypassGracePeriod: false);
            if (!OwnsSingletonMutex)
                TryAcquireSingletonMutex();
        }

        public static async Task WaitForNewInstanceAndUnlockAsync(HashSet<int> previousPids, int maxWaitSeconds = 18, CancellationToken token = default)
        {
            DateTime deadline = DateTime.UtcNow.AddSeconds(Math.Max(maxWaitSeconds, 5));
            bool foundNew = false;

            while (DateTime.UtcNow < deadline && !token.IsCancellationRequested)
            {
                foreach (Process proc in Process.GetProcessesByName("RobloxPlayerBeta"))
                {
                    try
                    {
                        if (!previousPids.Contains(proc.Id))
                        {
                            double age = (DateTime.Now - proc.StartTime).TotalSeconds;
                            if ((proc.MainWindowHandle != IntPtr.Zero && age >= 3.0) || age >= 5.5)
                            {
                                foundNew = true;
                                break;
                            }
                        }
                    }
                    catch { }
                    finally { proc.Dispose(); }
                }

                if (foundNew) break;
                await Task.Delay(350, token);
            }

            if (IsEnabled)
            {
                UnlockAllRobloxProcesses(closeMutexToo: !OwnsSingletonMutex, bypassGracePeriod: true);
                if (!OwnsSingletonMutex)
                    TryAcquireSingletonMutex();
            }
        }

        public static List<Process> GetActiveRobloxWindows()
        {
            var list = new List<Process>();
            foreach (Process proc in Process.GetProcessesByName("RobloxPlayerBeta"))
            {
                try
                {
                    if (proc.MainWindowHandle != IntPtr.Zero && IsWindowVisible(proc.MainWindowHandle))
                    {
                        list.Add(proc);
                        continue;
                    }
                }
                catch { }
                proc.Dispose();
            }

            return list.OrderBy(p =>
            {
                try { return p.StartTime; }
                catch { return DateTime.MaxValue; }
            }).ToList();
        }

        public static int GetActiveTabCount()
        {
            var list = GetActiveRobloxWindows();
            int count = list.Count;
            foreach (var p in list) p.Dispose();
            return count;
        }

        public static int ArrangeWindowsGrid(Screen targetScreen = null)
        {
            var windows = GetActiveRobloxWindows();
            try
            {
                int count = windows.Count;
                if (count == 0) return 0;

                GameOptimizerService.RestoreWindowBorders();

                Rectangle area = (targetScreen ?? Screen.PrimaryScreen).WorkingArea;
                int cols = (int)Math.Ceiling(Math.Sqrt(count));
                int rows = (int)Math.Ceiling((double)count / cols);
                int cellW = Math.Max(area.Width / cols, 160);
                int cellH = Math.Max(area.Height / rows, 120);

                for (int i = 0; i < count; i++)
                {
                    IntPtr hWnd = windows[i].MainWindowHandle;
                    if (hWnd == IntPtr.Zero) continue;

                    int col = i % cols;
                    int row = i / cols;
                    GameOptimizerService.ForceResizeWindow(
                        hWnd,
                        area.Left + col * cellW,
                        area.Top + row * cellH,
                        cellW,
                        cellH,
                        forceBorderless: false,
                        autoBorderlessIfClamped: true);
                }

                return count;
            }
            finally
            {
                foreach (var p in windows) p.Dispose();
            }
        }

        public static int ArrangeWindowsCascade(Screen targetScreen = null)
        {
            var windows = GetActiveRobloxWindows();
            try
            {
                int count = windows.Count;
                if (count == 0) return 0;

                GameOptimizerService.RestoreWindowBorders();

                Rectangle area = (targetScreen ?? Screen.PrimaryScreen).WorkingArea;
                int winW = Math.Max((int)(area.Width * 0.65), 640);
                int winH = Math.Max((int)(area.Height * 0.70), 480);
                int step = 34;

                for (int i = 0; i < count; i++)
                {
                    IntPtr hWnd = windows[i].MainWindowHandle;
                    if (hWnd == IntPtr.Zero) continue;
                    if (IsIconic(hWnd)) ShowWindow(hWnd, SW_RESTORE);

                    int offset = (i * step) % Math.Max(Math.Min(area.Width - winW, area.Height - winH), step);
                    MoveWindow(hWnd, area.Left + offset, area.Top + offset, winW, winH, true);
                    SetForegroundWindow(hWnd);
                }

                return count;
            }
            finally
            {
                foreach (var p in windows) p.Dispose();
            }
        }

        public static int MinimizeAllWindows()
        {
            var windows = GetActiveRobloxWindows();
            try
            {
                foreach (var p in windows)
                {
                    try { PostMessage(p.MainWindowHandle, WM_SYSCOMMAND, SC_MINIMIZE, 0); }
                    catch { }
                }
                return windows.Count;
            }
            finally
            {
                foreach (var p in windows) p.Dispose();
            }
        }

        public static int CloseAllRobloxWindows()
        {
            int closed = 0;
            foreach (Process proc in Process.GetProcessesByName("RobloxPlayerBeta"))
            {
                try
                {
                    if (proc.MainWindowHandle != IntPtr.Zero) closed++;
                    proc.Kill();
                }
                catch { }
                finally { proc.Dispose(); }
            }

            lock (SyncLock)
                UnlockedPids.Clear();

            return closed;
        }

        public static void Shutdown()
        {
            try { MonitorTimer?.Stop(); MonitorTimer?.Dispose(); } catch { }
            MonitorTimer = null;
            ReleaseSingletonMutex();
            ReleaseCookiesLock();
        }
    }
}

using RobloxAccountManager.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using System.Xml.Linq;

namespace RobloxAccountManager.Services
{
    public static class GameOptimizerService
    {
        private const uint PROCESS_SET_QUOTA = 0x0100;
        private const uint PROCESS_SET_INFORMATION = 0x0200;
        private const uint PROCESS_QUERY_INFORMATION = 0x0400;
        private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;
        private const int ProcessMemoryPriority = 0;
        private const int ProcessPowerThrottling = 4;
        private const uint MEMORY_PRIORITY_VERY_LOW = 1;
        private const uint MEMORY_PRIORITY_NORMAL = 5;
        private const uint PROCESS_POWER_THROTTLING_CURRENT_VERSION = 1;
        private const uint PROCESS_POWER_THROTTLING_EXECUTION_SPEED = 0x1;
        private const uint QUOTA_LIMITS_HARDWS_MIN_DISABLE = 0x00000002;
        private const uint QUOTA_LIMITS_HARDWS_MAX_ENABLE = 0x00000004;
        private const uint QUOTA_LIMITS_HARDWS_MAX_DISABLE = 0x00000008;
        private const int SystemMemoryListInformation = 80;
        private const int MemoryEmptyWorkingSets = 2;
        private const int MemoryFlushModifiedList = 3;
        private const int MemoryPurgeStandbyList = 4;
        private const int MemoryPurgeLowPriorityStandbyList = 5;
        private const uint TOKEN_ADJUST_PRIVILEGES = 0x0020;
        private const uint TOKEN_QUERY = 0x0008;
        private const uint SE_PRIVILEGE_ENABLED = 0x00000002;
        private const int SW_RESTORE = 9;
        private const int GWL_STYLE = -16;
        private const long WS_CAPTION = 0x00C00000L;
        private const long WS_THICKFRAME = 0x00040000L;
        private const long WS_SYSMENU = 0x00080000L;
        private const long WS_MINIMIZEBOX = 0x00020000L;
        private const long WS_MAXIMIZEBOX = 0x00010000L;
        private const int DWMWA_EXTENDED_FRAME_BOUNDS = 9;
        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOZORDER = 0x0004;
        private const uint SWP_NOACTIVATE = 0x0010;
        private const uint SWP_FRAMECHANGED = 0x0020;
        private const uint SWP_SHOWWINDOW = 0x0040;
        private const uint SWP_NOSENDCHANGING = 0x0400;

        [StructLayout(LayoutKind.Sequential)]
        private struct PROCESS_POWER_THROTTLING_STATE
        {
            public uint Version;
            public uint ControlMask;
            public uint StateMask;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MEMORY_PRIORITY_INFORMATION
        {
            public uint MemoryPriority;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct LUID
        {
            public uint LowPart;
            public int HighPart;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct TOKEN_PRIVILEGES
        {
            public uint PrivilegeCount;
            public LUID Luid;
            public uint Attributes;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
            public int Width => Right - Left;
            public int Height => Bottom - Top;
        }

        [DllImport("psapi.dll", SetLastError = true)]
        private static extern bool EmptyWorkingSet(IntPtr hProcess);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, uint dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetProcessInformation(IntPtr hProcess, int processInformationClass, ref PROCESS_POWER_THROTTLING_STATE processInformation, int processInformationSize);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetProcessInformation(IntPtr hProcess, int processInformationClass, ref MEMORY_PRIORITY_INFORMATION processInformation, int processInformationSize);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetProcessWorkingSetSizeEx(IntPtr hProcess, UIntPtr dwMinimumWorkingSetSize, UIntPtr dwMaximumWorkingSetSize, uint Flags);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetCurrentProcess();

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetSystemFileCacheSize(IntPtr min, IntPtr max, uint flags);

        [DllImport("ntdll.dll")]
        private static extern int NtSetSystemInformation(int SystemInformationClass, ref int SystemInformation, int SystemInformationLength);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool OpenProcessToken(IntPtr ProcessHandle, uint DesiredAccess, out IntPtr TokenHandle);

        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool LookupPrivilegeValue(string lpSystemName, string lpName, out LUID lpLuid);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool AdjustTokenPrivileges(IntPtr TokenHandle, bool DisableAllPrivileges, ref TOKEN_PRIVILEGES NewState, uint BufferLength, IntPtr PreviousState, IntPtr ReturnLength);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsZoomed(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool MoveWindow(IntPtr hWnd, int X, int Y, int nWidth, int nHeight, bool bRepaint);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
        private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongW", SetLastError = true)]
        private static extern int GetWindowLong32(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
        private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongW", SetLastError = true)]
        private static extern int SetWindowLong32(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("dwmapi.dll")]
        private static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out RECT pvAttribute, int cbAttribute);

        private static IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex)
        {
            return IntPtr.Size == 8 ? GetWindowLongPtr64(hWnd, nIndex) : new IntPtr(GetWindowLong32(hWnd, nIndex));
        }

        private static IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong)
        {
            return IntPtr.Size == 8 ? SetWindowLongPtr64(hWnd, nIndex, dwNewLong) : new IntPtr(SetWindowLong32(hWnd, nIndex, dwNewLong.ToInt32()));
        }

        private static readonly object StyleLock = new object();
        private static readonly Dictionary<IntPtr, IntPtr> SavedWindowStyles = new Dictionary<IntPtr, IntPtr>();
        private static readonly object MemLimitLock = new object();
        private static readonly Dictionary<int, int> AppliedRamCaps = new Dictionary<int, int>();
        private static readonly HashSet<int> AppliedVeryLowPids = new HashSet<int>();

        private static readonly object SyncLock = new object();
        private static AppSettings _settings;
        private static System.Timers.Timer _timer;
        private static DateTime _lastTrimUtc = DateTime.MinValue;
        private static bool _wasMaxAltsActive;

        public static void Initialize(AppSettings settings)
        {
            lock (SyncLock)
            {
                _settings = settings ?? new AppSettings();
                if (_timer == null)
                {
                    _timer = new System.Timers.Timer(2500) { AutoReset = true };
                    _timer.Elapsed += (s, e) => BackgroundTick();
                }
                _timer.Enabled = true;
            }
        }

        public static void UpdateSettings(AppSettings settings)
        {
            lock (SyncLock)
            {
                _settings = settings ?? new AppSettings();
            }
        }

        public static void Shutdown()
        {
            lock (SyncLock)
            {
                try
                {
                    _timer?.Stop();
                    _timer?.Dispose();
                }
                catch { }
                _timer = null;
            }
            ResetMemoryLimitsAll();
        }

        private static void BackgroundTick()
        {
            AppSettings s;
            lock (SyncLock) s = _settings;
            if (s == null) return;

            Process[] robloxProcs = Process.GetProcessesByName("RobloxPlayerBeta");
            if (robloxProcs.Length == 0)
            {
                lock (MemLimitLock)
                {
                    AppliedRamCaps.Clear();
                    AppliedVeryLowPids.Clear();
                }
                return;
            }

            try
            {
                if (s.EnableMaxAlts)
                {
                    _wasMaxAltsActive = true;
                    ApplyMaxAltsTick(s);
                }
                else
                {
                    if (_wasMaxAltsActive)
                    {
                        _wasMaxAltsActive = false;
                        ResetEfficiencyModeAll(s.CpuPriorityMode);
                    }
                    else if (!string.Equals(s.CpuPriorityMode, "Normal", StringComparison.OrdinalIgnoreCase))
                    {
                        ApplyCpuPriorityToRunningTabs(s.CpuPriorityMode);
                    }
                }

                if (s.MaxRamPerTabMb >= 250 || s.VeryLowMemoryPriority || s.EnableMaxAlts)
                    ApplyMemoryLimitsTick(s);
                else
                    ResetMemoryLimitsAll();

                if (s.AutoTrimRam)
                {
                    int intervalSec = Math.Max(15, Math.Min(s.RamTrimIntervalSeconds, 600));
                    if ((DateTime.UtcNow - _lastTrimUtc).TotalSeconds >= intervalSec)
                    {
                        _lastTrimUtc = DateTime.UtcNow;
                        int skipPid = s.EnableMaxAlts ? GetForegroundRobloxPid() : 0;
                        TrimRobloxRamNow(skipPid);
                    }
                }
            }
            finally
            {
                foreach (var p in robloxProcs) p.Dispose();
            }
        }

        public static bool SetProcessHardRamCap(int pid, int maxMb)
        {
            IntPtr hProc = OpenProcess(PROCESS_SET_QUOTA | PROCESS_QUERY_INFORMATION, false, (uint)pid);
            if (hProc == IntPtr.Zero)
                hProc = OpenProcess(PROCESS_SET_QUOTA | PROCESS_QUERY_LIMITED_INFORMATION, false, (uint)pid);
            if (hProc == IntPtr.Zero)
                return false;

            try
            {
                if (maxMb <= 0)
                {
                    var defMin = new UIntPtr(32UL * 1024UL * 1024UL);
                    var defMax = new UIntPtr(4096UL * 1024UL * 1024UL);
                    uint disableFlags = QUOTA_LIMITS_HARDWS_MAX_DISABLE | QUOTA_LIMITS_HARDWS_MIN_DISABLE;
                    if (SetProcessWorkingSetSizeEx(hProc, defMin, defMax, disableFlags))
                        return true;
                    var negOne = new UIntPtr(ulong.MaxValue);
                    return SetProcessWorkingSetSizeEx(hProc, negOne, negOne, disableFlags);
                }

                int clampedMb = Math.Max(250, Math.Min(maxMb, 2048));
                ulong minBytes = (ulong)Math.Min(32, Math.Max(16, clampedMb / 4)) * 1024UL * 1024UL;
                ulong maxBytes = (ulong)clampedMb * 1024UL * 1024UL;
                // Use soft working-set trim target (clear HARDWS_MAX_ENABLE) so TeleportService map loads
                // can burst in physical RAM without hard page-fault stalls (prevents Error Code: 256 timeouts).
                return SetProcessWorkingSetSizeEx(
                    hProc,
                    new UIntPtr(minBytes),
                    new UIntPtr(maxBytes),
                    QUOTA_LIMITS_HARDWS_MAX_DISABLE | QUOTA_LIMITS_HARDWS_MIN_DISABLE);
            }
            catch
            {
                return false;
            }
            finally
            {
                CloseHandle(hProc);
            }
        }

        public static bool SetProcessMemoryPriority(int pid, bool veryLow)
        {
            IntPtr hProc = OpenProcess(PROCESS_SET_INFORMATION, false, (uint)pid);
            if (hProc == IntPtr.Zero)
                return false;

            try
            {
                var info = new MEMORY_PRIORITY_INFORMATION
                {
                    MemoryPriority = veryLow ? MEMORY_PRIORITY_VERY_LOW : MEMORY_PRIORITY_NORMAL
                };
                return SetProcessInformation(hProc, ProcessMemoryPriority, ref info, Marshal.SizeOf(typeof(MEMORY_PRIORITY_INFORMATION)));
            }
            catch
            {
                return false;
            }
            finally
            {
                CloseHandle(hProc);
            }
        }

        public static int ApplyMemoryLimitsTick(AppSettings s, bool bypassGracePeriod = false)
        {
            if (s == null) return 0;

            int fgPid = s.EnableMaxAlts ? GetForegroundRobloxPid() : 0;
            bool wantVeryLow = s.VeryLowMemoryPriority || s.EnableMaxAlts;
            int capMb = s.MaxRamPerTabMb >= 250 ? Math.Max(250, Math.Min(s.MaxRamPerTabMb, 2048)) : 0;
            var alive = new HashSet<int>();
            int updated = 0;

            foreach (Process proc in Process.GetProcessesByName("RobloxPlayerBeta"))
            {
                try
                {
                    int pid = proc.Id;
                    alive.Add(pid);
                    bool isFg = fgPid > 0 && pid == fgPid;

                    if (isFg)
                    {
                        bool hadVeryLow;
                        bool hadCap;
                        lock (MemLimitLock)
                        {
                            hadVeryLow = AppliedVeryLowPids.Remove(pid);
                            hadCap = AppliedRamCaps.Remove(pid);
                        }
                        if (hadVeryLow) SetProcessMemoryPriority(pid, false);
                        if (hadCap) SetProcessHardRamCap(pid, 0);
                        continue;
                    }

                    if (wantVeryLow)
                    {
                        bool alreadySet;
                        lock (MemLimitLock)
                            alreadySet = AppliedVeryLowPids.Contains(pid);
                        if (!alreadySet && SetProcessMemoryPriority(pid, true))
                        {
                            lock (MemLimitLock) AppliedVeryLowPids.Add(pid);
                            updated++;
                        }
                    }
                    else
                    {
                        bool hadVeryLow;
                        lock (MemLimitLock)
                            hadVeryLow = AppliedVeryLowPids.Remove(pid);
                        if (hadVeryLow) SetProcessMemoryPriority(pid, false);
                    }

                    if (capMb > 0)
                    {
                        double ageSec = 999.0;
                        try { ageSec = (DateTime.Now - proc.StartTime).TotalSeconds; } catch { }
                        if (!bypassGracePeriod && ageSec < 25.0)
                            continue;

                        int prevCap = 0;
                        lock (MemLimitLock)
                            AppliedRamCaps.TryGetValue(pid, out prevCap);

                        if (prevCap != capMb && SetProcessHardRamCap(pid, capMb))
                        {
                            lock (MemLimitLock) AppliedRamCaps[pid] = capMb;
                            updated++;
                        }
                    }
                    else
                    {
                        bool hadCap;
                        lock (MemLimitLock)
                            hadCap = AppliedRamCaps.Remove(pid);
                        if (hadCap) SetProcessHardRamCap(pid, 0);
                    }
                }
                catch { }
                finally { proc.Dispose(); }
            }

            lock (MemLimitLock)
            {
                var deadCaps = AppliedRamCaps.Keys.Where(id => !alive.Contains(id)).ToList();
                foreach (int id in deadCaps) AppliedRamCaps.Remove(id);
                AppliedVeryLowPids.RemoveWhere(id => !alive.Contains(id));
            }

            return updated;
        }

        public static void ResetMemoryLimitsAll()
        {
            List<int> capsToReset;
            List<int> prioToReset;
            lock (MemLimitLock)
            {
                capsToReset = AppliedRamCaps.Keys.ToList();
                prioToReset = AppliedVeryLowPids.ToList();
                AppliedRamCaps.Clear();
                AppliedVeryLowPids.Clear();
            }

            var all = new HashSet<int>(capsToReset);
            foreach (int id in prioToReset) all.Add(id);

            foreach (Process proc in Process.GetProcessesByName("RobloxPlayerBeta"))
            {
                try { all.Add(proc.Id); }
                catch { }
                finally { proc.Dispose(); }
            }

            foreach (int pid in all)
            {
                try
                {
                    SetProcessHardRamCap(pid, 0);
                    SetProcessMemoryPriority(pid, false);
                }
                catch { }
            }
        }

        private static bool TryEnablePrivilege(string privilegeName)
        {
            if (!OpenProcessToken(GetCurrentProcess(), TOKEN_ADJUST_PRIVILEGES | TOKEN_QUERY, out IntPtr token))
                return false;
            try
            {
                if (!LookupPrivilegeValue(null, privilegeName, out LUID luid))
                    return false;
                var tp = new TOKEN_PRIVILEGES
                {
                    PrivilegeCount = 1,
                    Luid = luid,
                    Attributes = SE_PRIVILEGE_ENABLED
                };
                return AdjustTokenPrivileges(token, false, ref tp, 0, IntPtr.Zero, IntPtr.Zero);
            }
            catch
            {
                return false;
            }
            finally
            {
                CloseHandle(token);
            }
        }

        private static (int load, double availMb) QuerySystemMemory()
        {
            var status = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX)) };
            if (!GlobalMemoryStatusEx(ref status))
                return (0, 0);
            return ((int)status.dwMemoryLoad, status.ullAvailPhys / 1048576.0);
        }

        public static (int loadBefore, int loadAfter, double availBeforeMb, double availAfterMb, double freedMb) RunDeepSystemRamCleanLocal()
        {
            var (loadBefore, availBefore) = QuerySystemMemory();

            TryEnablePrivilege("SeProfileSingleProcessPrivilege");
            TryEnablePrivilege("SeIncreaseQuotaPrivilege");

            try
            {
                int cmd = MemoryEmptyWorkingSets;
                NtSetSystemInformation(SystemMemoryListInformation, ref cmd, sizeof(int));
            }
            catch { }

            try
            {
                int cmd = MemoryFlushModifiedList;
                NtSetSystemInformation(SystemMemoryListInformation, ref cmd, sizeof(int));
            }
            catch { }

            try
            {
                SetSystemFileCacheSize(new IntPtr(-1), new IntPtr(-1), 0);
            }
            catch { }

            try
            {
                int cmd = MemoryPurgeLowPriorityStandbyList;
                NtSetSystemInformation(SystemMemoryListInformation, ref cmd, sizeof(int));
            }
            catch { }

            try
            {
                int cmd = MemoryPurgeStandbyList;
                NtSetSystemInformation(SystemMemoryListInformation, ref cmd, sizeof(int));
            }
            catch { }

            var (loadAfter, availAfter) = QuerySystemMemory();
            double freed = Math.Max(0.0, availAfter - availBefore);
            return (loadBefore, loadAfter, availBefore, availAfter, freed);
        }

        public static void ExecuteElevatedDeepRamClean(string outputPath)
        {
            var (lb, la, ab, aa, freed) = RunDeepSystemRamCleanLocal();
            if (!string.IsNullOrWhiteSpace(outputPath))
            {
                try
                {
                    string line = string.Format(
                        CultureInfo.InvariantCulture,
                        "{0}|{1}|{2:0.##}|{3:0.##}|{4:0.##}",
                        lb, la, ab, aa, freed);
                    File.WriteAllText(outputPath, line);
                }
                catch { }
            }
        }

        public static async Task<(bool ok, bool cancelled, int loadBefore, int loadAfter, double availBeforeMb, double availAfterMb, double freedMb, string error)> RunDeepSystemRamCleanWithElevationAsync()
        {
            string exePath = Application.ExecutablePath;
            string tempOut = Path.Combine(Path.GetTempPath(), "rmt_deepclean_" + Guid.NewGuid().ToString("N") + ".txt");

            try
            {
                var psi = new ProcessStartInfo(exePath)
                {
                    Arguments = "--deep-clean-ram \"" + tempOut + "\"",
                    UseShellExecute = true,
                    Verb = "runas",
                    WindowStyle = ProcessWindowStyle.Hidden
                };

                using Process proc = Process.Start(psi);
                if (proc == null)
                    return (false, false, 0, 0, 0, 0, 0, "Could not start elevated helper.");

                await Task.Run(() => { try { proc.WaitForExit(30000); } catch { } });

                if (File.Exists(tempOut))
                {
                    string raw = File.ReadAllText(tempOut).Trim();
                    string[] parts = raw.Split('|');
                    if (parts.Length == 5 &&
                        int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int lb) &&
                        int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int la) &&
                        double.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out double ab) &&
                        double.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out double aa) &&
                        double.TryParse(parts[4], NumberStyles.Float, CultureInfo.InvariantCulture, out double fr))
                    {
                        return (true, false, lb, la, ab, aa, fr, string.Empty);
                    }
                }

                return (false, false, 0, 0, 0, 0, 0, "No result returned from elevated helper.");
            }
            catch (Win32Exception wex) when (wex.NativeErrorCode == 1223)
            {
                return (false, true, 0, 0, 0, 0, 0, string.Empty);
            }
            catch (Exception ex)
            {
                return (false, false, 0, 0, 0, 0, 0, ex.GetBaseException().Message);
            }
            finally
            {
                try { if (File.Exists(tempOut)) File.Delete(tempOut); } catch { }
            }
        }

        private static int GetForegroundRobloxPid()
        {
            IntPtr fg = GetForegroundWindow();
            if (fg == IntPtr.Zero) return 0;
            GetWindowThreadProcessId(fg, out uint pid);
            return (int)pid;
        }

        public static bool SetProcessEfficiencyMode(int pid, bool enable)
        {
            IntPtr hProc = OpenProcess(PROCESS_SET_INFORMATION, false, (uint)pid);
            if (hProc == IntPtr.Zero)
                return false;

            try
            {
                var state = new PROCESS_POWER_THROTTLING_STATE
                {
                    Version = PROCESS_POWER_THROTTLING_CURRENT_VERSION,
                    ControlMask = PROCESS_POWER_THROTTLING_EXECUTION_SPEED,
                    StateMask = enable ? PROCESS_POWER_THROTTLING_EXECUTION_SPEED : 0u
                };
                return SetProcessInformation(hProc, ProcessPowerThrottling, ref state, Marshal.SizeOf(typeof(PROCESS_POWER_THROTTLING_STATE)));
            }
            catch
            {
                return false;
            }
            finally
            {
                CloseHandle(hProc);
            }
        }

        public static int ApplyMaxAltsTick(AppSettings s)
        {
            if (s == null || !s.EnableMaxAlts) return 0;
            int fgPid = GetForegroundRobloxPid();
            int throttled = 0;

            foreach (Process proc in Process.GetProcessesByName("RobloxPlayerBeta"))
            {
                try
                {
                    bool isForeground = fgPid > 0 && proc.Id == fgPid;
                    ProcessPriorityClass target = isForeground ? ProcessPriorityClass.Normal : ProcessPriorityClass.BelowNormal;
                    if (proc.PriorityClass != target)
                        proc.PriorityClass = target;

                    SetProcessEfficiencyMode(proc.Id, !isForeground);
                    if (!isForeground) throttled++;
                }
                catch { }
                finally { proc.Dispose(); }
            }

            return throttled;
        }

        public static void ResetEfficiencyModeAll(string fallbackPriorityMode = "Normal")
        {
            ProcessPriorityClass target = ProcessPriorityClass.Normal;
            if (string.Equals(fallbackPriorityMode, "BelowNormal", StringComparison.OrdinalIgnoreCase))
                target = ProcessPriorityClass.BelowNormal;
            else if (string.Equals(fallbackPriorityMode, "Idle", StringComparison.OrdinalIgnoreCase))
                target = ProcessPriorityClass.Idle;

            foreach (Process proc in Process.GetProcessesByName("RobloxPlayerBeta"))
            {
                try
                {
                    if (proc.PriorityClass != target)
                        proc.PriorityClass = target;
                    SetProcessEfficiencyMode(proc.Id, false);
                }
                catch { }
                finally { proc.Dispose(); }
            }
        }

        public static void ApplyPresetToSettings(AppSettings s, string preset)
        {
            if (s == null) return;
            string p = string.IsNullOrWhiteSpace(preset) ? "Default" : preset;
            s.GraphicsPreset = p;

            if (string.Equals(p, "Balanced", StringComparison.OrdinalIgnoreCase))
            {
                s.DisableShadows = true;
                s.DisablePostFx = true;
                s.DisableGrass = false;
                s.LowTextureQuality = false;
                s.DisableDpiScale = true;
                s.GraphicsQualityLevel = 2;
                s.MuteAfkAudio = false;
                s.AutoTrimRam = true;
                s.RamTrimIntervalSeconds = 90;
                s.CpuPriorityMode = "Normal";
                s.CompactAfkWindow = false;
                s.AfkTileWidth = 320;
                s.AfkTileHeight = 200;
                s.AfkBorderlessCompact = true;
                s.MaxRamPerTabMb = 0;
                s.VeryLowMemoryPriority = false;
                s.EnableMaxAlts = false;
                s.UnlockFps = true;
                s.MaxFps = 60;
            }
            else if (string.Equals(p, "LowMultiTab", StringComparison.OrdinalIgnoreCase))
            {
                s.DisableShadows = true;
                s.DisablePostFx = true;
                s.DisableGrass = true;
                s.LowTextureQuality = true;
                s.DisableDpiScale = true;
                s.GraphicsQualityLevel = 1;
                s.MuteAfkAudio = false;
                s.AutoTrimRam = true;
                s.RamTrimIntervalSeconds = 60;
                s.MaxRamPerTabMb = 0;
                s.VeryLowMemoryPriority = true;
                s.CpuPriorityMode = "BelowNormal";
                s.CompactAfkWindow = false;
                s.AfkTileWidth = 380;
                s.AfkTileHeight = 250;
                s.AfkBorderlessCompact = true;
                s.EnableMaxAlts = true;
                s.UnlockFps = true;
                s.MaxFps = 30;
            }
            else if (string.Equals(p, "UltraAfk", StringComparison.OrdinalIgnoreCase))
            {
                s.DisableShadows = true;
                s.DisablePostFx = true;
                s.DisableGrass = true;
                s.LowTextureQuality = true;
                s.DisableDpiScale = true;
                s.GraphicsQualityLevel = 1;
                s.MuteAfkAudio = true;
                s.AutoTrimRam = true;
                s.RamTrimIntervalSeconds = 45;
                s.MaxRamPerTabMb = 0;
                s.VeryLowMemoryPriority = true;
                s.CpuPriorityMode = "BelowNormal";
                s.CompactAfkWindow = true;
                s.AfkTileWidth = 340;
                s.AfkTileHeight = 220;
                s.AfkBorderlessCompact = true;
                s.EnableMaxAlts = true;
                s.UnlockFps = true;
                s.MaxFps = 20;
            }
            else
            {
                s.GraphicsPreset = "Default";
                s.RendererMode = "Auto";
                s.GraphicsQualityLevel = 0;
                s.DisablePostFx = false;
                s.DisableShadows = false;
                s.DisableGrass = false;
                s.LowTextureQuality = false;
                s.DisableDpiScale = false;
                s.MuteAfkAudio = false;
                s.AutoTrimRam = false;
                s.RamTrimIntervalSeconds = 60;
                s.MaxRamPerTabMb = 0;
                s.VeryLowMemoryPriority = false;
                s.CpuPriorityMode = "Normal";
                s.CompactAfkWindow = false;
                s.AfkTileWidth = 320;
                s.AfkTileHeight = 200;
                s.AfkBorderlessCompact = true;
                s.EnableMaxAlts = false;
                s.UnlockFps = false;
                s.MaxFps = 120;
            }
        }

        public static Dictionary<string, object> BuildClientFlags(AppSettings s)
        {
            var flags = new Dictionary<string, object>(StringComparer.Ordinal);
            if (s == null) return flags;

            if (s.UnlockFps)
                flags["DFIntTaskSchedulerTargetFps"] = Math.Max(5, Math.Min(s.MaxFps, 999));

            if (s.DisablePostFx)
                flags["FFlagDisablePostFx"] = true;

            if (s.DisableShadows)
                flags["FIntRenderShadowIntensity"] = 0;

            if (s.DisableGrass)
            {
                flags["FIntFRMMinGrassDistance"] = 0;
                flags["FIntFRMMaxGrassDistance"] = 0;
                flags["FFlagGlobalWindRendering"] = false;
            }

            if (s.LowTextureQuality)
            {
                flags["DFFlagTextureQualityOverrideEnabled"] = true;
                flags["DFIntTextureQualityOverride"] = 0;
                flags["FIntDebugForceMSAASamples"] = 0;
                flags["FFlagDebugSkyGray"] = true;
            }

            if (s.DisableDpiScale)
                flags["DFFlagDisableDPIScale"] = true;

            if (s.GraphicsQualityLevel > 0)
                flags["DFIntDebugFRMQualityLevelOverride"] = Math.Max(1, Math.Min(s.GraphicsQualityLevel, 10));

            if (string.Equals(s.RendererMode, "D3D11", StringComparison.OrdinalIgnoreCase))
                flags["FFlagDebugGraphicsPreferD3D11"] = true;
            else if (string.Equals(s.RendererMode, "Vulkan", StringComparison.OrdinalIgnoreCase))
                flags["FFlagDebugGraphicsPreferVulkan"] = true;
            else if (string.Equals(s.RendererMode, "OpenGL", StringComparison.OrdinalIgnoreCase))
                flags["FFlagDebugGraphicsPreferOpenGL"] = true;

            return flags;
        }

        public static (bool ok, string detail) ApplyClientOptimizations(AppSettings s)
        {
            if (s == null) return (false, "No settings");
            bool fflagsOk = false;
            bool xmlOk = false;
            string detail = string.Empty;

            try
            {
                var exes = RobloxLauncherService.ResolveAllRobloxExecutablePaths(includeVng: true);
                if (!string.IsNullOrWhiteSpace(s.CustomRobloxExePath) && File.Exists(s.CustomRobloxExePath) &&
                    !exes.Any(p => string.Equals(p, s.CustomRobloxExePath, StringComparison.OrdinalIgnoreCase)))
                {
                    exes.Add(s.CustomRobloxExePath);
                }
                var flags = BuildClientFlags(s);
                string json = flags.Count > 0 ? new JavaScriptSerializer().Serialize(flags) : string.Empty;
                int appliedVersions = 0;

                foreach (string exe in exes)
                {
                    if (string.IsNullOrEmpty(exe) || !File.Exists(exe)) continue;
                    try
                    {
                        string csDir = Path.Combine(Path.GetDirectoryName(exe) ?? string.Empty, "ClientSettings");
                        string target = Path.Combine(csDir, "ClientAppSettings.json");

                        if (flags.Count == 0)
                        {
                            if (File.Exists(target))
                                File.Delete(target);
                        }
                        else
                        {
                            if (!Directory.Exists(csDir))
                                Directory.CreateDirectory(csDir);

                            string tmp = target + ".tmp";
                            File.WriteAllText(tmp, json);
                            if (File.Exists(target))
                                File.Replace(tmp, target, null);
                            else
                                File.Move(tmp, target);
                        }
                        appliedVersions++;
                    }
                    catch { }
                }

                fflagsOk = appliedVersions > 0;
                detail = flags.Count == 0
                    ? $"Cleared ClientAppSettings on {appliedVersions} version(s)"
                    : $"Wrote {flags.Count} FFlag(s) to {appliedVersions} version(s)";
            }
            catch (Exception ex)
            {
                detail = ex.Message;
            }

            try
            {
                bool anyXmlActive = s.UnlockFps || s.GraphicsQualityLevel > 0 || s.MuteAfkAudio || s.DisablePostFx;
                bool anyXmlTracked = s.XmlFpsApplied || s.XmlQualityApplied || s.XmlMuteApplied || s.XmlReducedMotionApplied;
                if (anyXmlActive || anyXmlTracked)
                {
                    bool trackingChanged;
                    xmlOk = ApplyGlobalBasicSettingsXml(s, null, out trackingChanged);
                    if (trackingChanged)
                        StorageService.SaveSettings(s);
                }
            }
            catch { }

            return (fflagsOk || xmlOk, detail);
        }

        public static List<string> GetAllGlobalBasicSettingsPaths()
        {
            string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var candidates = new[]
            {
                Path.Combine(localApp, @"Roblox\GlobalBasicSettings_13.xml"),
                Path.Combine(localApp, @"RobloxPCVNG\GlobalBasicSettings_13.xml")
            };
            return candidates.Where(File.Exists).ToList();
        }

        public static bool ApplyGlobalBasicSettingsXml(AppSettings s, string customXmlPath = null)
        {
            return ApplyGlobalBasicSettingsXml(s, customXmlPath, out _);
        }

        public static bool ApplyGlobalBasicSettingsXml(AppSettings s, string customXmlPath, out bool trackingChanged)
        {
            trackingChanged = false;
            if (s == null) return false;

            List<string> paths = string.IsNullOrEmpty(customXmlPath)
                ? GetAllGlobalBasicSettingsPaths()
                : (File.Exists(customXmlPath) ? new List<string> { customXmlPath } : new List<string>());

            if (paths.Count == 0) return false;

            bool anyModified = false;
            bool snapshotTakenFps = false;
            bool snapshotTakenQual = false;
            bool snapshotTakenMute = false;
            bool snapshotTakenRm = false;

            foreach (string xmlPath in paths)
            {
                try
                {
                    string bakPath = xmlPath + ".bak";
                    if (!File.Exists(bakPath))
                    {
                        try { File.Copy(xmlPath, bakPath, false); } catch { }
                    }

                    XDocument doc = XDocument.Load(xmlPath);
                    bool modified = false;

                    // --- FPS Cap (<int name="FramerateCap">) ---
                    var fpsEl = doc.Descendants("int").FirstOrDefault(el => (string)el.Attribute("name") == "FramerateCap");
                    if (s.UnlockFps)
                    {
                        if (!s.XmlFpsApplied && !snapshotTakenFps)
                        {
                            if (fpsEl != null && int.TryParse(fpsEl.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int origFps))
                                s.XmlOriginalFps = origFps;
                            else
                                s.XmlOriginalFps = 60;
                            snapshotTakenFps = true;
                        }

                        string fpsStr = Math.Max(5, Math.Min(s.MaxFps, 999)).ToString(CultureInfo.InvariantCulture);
                        if (fpsEl != null)
                        {
                            if (fpsEl.Value != fpsStr) { fpsEl.Value = fpsStr; modified = true; }
                        }
                        else
                        {
                            var propsEl = doc.Descendants("Item")
                                .Where(it => (string)it.Attribute("class") == "UserGameSettings")
                                .Elements("Properties")
                                .FirstOrDefault();
                            if (propsEl != null)
                            {
                                propsEl.Add(new XElement("int", new XAttribute("name", "FramerateCap"), fpsStr));
                                modified = true;
                            }
                        }
                    }
                    else if (s.XmlFpsApplied)
                    {
                        string restoreFps = Math.Max(5, Math.Min(s.XmlOriginalFps <= 0 ? 60 : s.XmlOriginalFps, 999)).ToString(CultureInfo.InvariantCulture);
                        if (fpsEl != null && fpsEl.Value != restoreFps)
                        {
                            fpsEl.Value = restoreFps;
                            modified = true;
                        }
                    }

                    // --- Graphics Quality ---
                    if (s.GraphicsQualityLevel > 0)
                    {
                        if (!s.XmlQualityApplied && !snapshotTakenQual)
                        {
                            var gqEl = doc.Descendants("int").FirstOrDefault(el => (string)el.Attribute("name") == "GraphicsQualityLevel");
                            if (gqEl != null && int.TryParse(gqEl.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int origGq))
                                s.XmlOriginalQuality = origGq;
                            var sqEl = doc.Descendants("token").FirstOrDefault(el => (string)el.Attribute("name") == "SavedQualityLevel");
                            if (sqEl != null && int.TryParse(sqEl.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int origSq))
                                s.XmlOriginalSavedQuality = origSq;
                            var optEl = doc.Descendants("token").FirstOrDefault(el => (string)el.Attribute("name") == "GraphicsOptimizationMode");
                            if (optEl != null && int.TryParse(optEl.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int origOpt))
                                s.XmlOriginalOptimizationMode = origOpt;
                            snapshotTakenQual = true;
                        }

                        string lvl = Math.Max(1, Math.Min(s.GraphicsQualityLevel, 10)).ToString(CultureInfo.InvariantCulture);
                        foreach (var el in doc.Descendants("token"))
                        {
                            string name = (string)el.Attribute("name");
                            if ((name == "SavedQualityLevel" || name == "GraphicsQualityLevel") && el.Value != lvl)
                            {
                                el.Value = lvl;
                                modified = true;
                            }
                            else if (name == "GraphicsOptimizationMode" && s.GraphicsQualityLevel <= 2 && el.Value != "1")
                            {
                                el.Value = "1";
                                modified = true;
                            }
                        }
                        foreach (var el in doc.Descendants("int"))
                        {
                            string name = (string)el.Attribute("name");
                            if ((name == "GraphicsQualityLevel" || name == "SavedQualityLevel") && el.Value != lvl)
                            {
                                el.Value = lvl;
                                modified = true;
                            }
                        }
                    }
                    else if (s.XmlQualityApplied)
                    {
                        string origGq = s.XmlOriginalQuality.ToString(CultureInfo.InvariantCulture);
                        string origSq = s.XmlOriginalSavedQuality.ToString(CultureInfo.InvariantCulture);
                        string origOpt = s.XmlOriginalOptimizationMode.ToString(CultureInfo.InvariantCulture);
                        foreach (var el in doc.Descendants("token"))
                        {
                            string name = (string)el.Attribute("name");
                            if (name == "SavedQualityLevel" && el.Value != origSq) { el.Value = origSq; modified = true; }
                            else if (name == "GraphicsOptimizationMode" && el.Value != origOpt) { el.Value = origOpt; modified = true; }
                        }
                        foreach (var el in doc.Descendants("int"))
                        {
                            string name = (string)el.Attribute("name");
                            if (name == "GraphicsQualityLevel" && el.Value != origGq) { el.Value = origGq; modified = true; }
                        }
                    }

                    // --- Mute Audio (<float name="MasterVolume">) ---
                    var volEl = doc.Descendants("float").FirstOrDefault(el => (string)el.Attribute("name") == "MasterVolume");
                    if (s.MuteAfkAudio)
                    {
                        if (!s.XmlMuteApplied && !snapshotTakenMute)
                        {
                            if (volEl != null && float.TryParse(volEl.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float origVol))
                                s.XmlOriginalVolume = origVol;
                            else
                                s.XmlOriginalVolume = 1f;
                            snapshotTakenMute = true;
                        }
                        if (volEl != null && volEl.Value != "0")
                        {
                            volEl.Value = "0";
                            modified = true;
                        }
                    }
                    else if (s.XmlMuteApplied)
                    {
                        string restoreVol = Math.Max(0f, Math.Min(s.XmlOriginalVolume, 1f)).ToString("0.######", CultureInfo.InvariantCulture);
                        if (volEl != null && volEl.Value != restoreVol)
                        {
                            volEl.Value = restoreVol;
                            modified = true;
                        }
                    }

                    // --- ReducedMotion (<bool name="ReducedMotion">) ---
                    var rmEl = doc.Descendants("bool").FirstOrDefault(el => (string)el.Attribute("name") == "ReducedMotion");
                    if (s.DisablePostFx)
                    {
                        if (!s.XmlReducedMotionApplied && !snapshotTakenRm)
                        {
                            if (rmEl != null && bool.TryParse(rmEl.Value, out bool origRm))
                                s.XmlOriginalReducedMotion = origRm;
                            else
                                s.XmlOriginalReducedMotion = false;
                            snapshotTakenRm = true;
                        }
                        if (rmEl != null && rmEl.Value != "true")
                        {
                            rmEl.Value = "true";
                            modified = true;
                        }
                    }
                    else if (s.XmlReducedMotionApplied)
                    {
                        string restoreRm = s.XmlOriginalReducedMotion ? "true" : "false";
                        if (rmEl != null && rmEl.Value != restoreRm)
                        {
                            rmEl.Value = restoreRm;
                            modified = true;
                        }
                    }

                    if (modified)
                    {
                        string tmp = xmlPath + ".tmp";
                        try
                        {
                            doc.Save(tmp);
                            File.Replace(tmp, xmlPath, null);
                        }
                        catch
                        {
                            try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
                            doc.Save(xmlPath);
                        }
                        anyModified = true;
                    }
                }
                catch { }
            }

            if (s.UnlockFps && snapshotTakenFps) { s.XmlFpsApplied = true; trackingChanged = true; }
            else if (!s.UnlockFps && s.XmlFpsApplied) { s.XmlFpsApplied = false; trackingChanged = true; }

            if (s.GraphicsQualityLevel > 0 && snapshotTakenQual) { s.XmlQualityApplied = true; trackingChanged = true; }
            else if (s.GraphicsQualityLevel == 0 && s.XmlQualityApplied) { s.XmlQualityApplied = false; trackingChanged = true; }

            if (s.MuteAfkAudio && snapshotTakenMute) { s.XmlMuteApplied = true; trackingChanged = true; }
            else if (!s.MuteAfkAudio && s.XmlMuteApplied) { s.XmlMuteApplied = false; trackingChanged = true; }

            if (s.DisablePostFx && snapshotTakenRm) { s.XmlReducedMotionApplied = true; trackingChanged = true; }
            else if (!s.DisablePostFx && s.XmlReducedMotionApplied) { s.XmlReducedMotionApplied = false; trackingChanged = true; }

            return anyModified;
        }

        public static void RestoreRobloxDefaults(AppSettings s)
        {
            ApplyPresetToSettings(s, "Default");
            s.XmlFpsApplied = false;
            s.XmlQualityApplied = false;
            s.XmlMuteApplied = false;
            s.XmlReducedMotionApplied = false;

            try
            {
                var exes = RobloxLauncherService.ResolveAllRobloxExecutablePaths(includeVng: true);
                if (s != null && !string.IsNullOrWhiteSpace(s.CustomRobloxExePath) && File.Exists(s.CustomRobloxExePath) &&
                    !exes.Any(p => string.Equals(p, s.CustomRobloxExePath, StringComparison.OrdinalIgnoreCase)))
                {
                    exes.Add(s.CustomRobloxExePath);
                }
                foreach (string exe in exes)
                {
                    if (string.IsNullOrEmpty(exe) || !File.Exists(exe)) continue;
                    string target = Path.Combine(Path.GetDirectoryName(exe) ?? string.Empty, @"ClientSettings\ClientAppSettings.json");
                    if (File.Exists(target))
                    {
                        try { File.Delete(target); } catch { }
                    }
                }
            }
            catch { }

            try
            {
                foreach (string xmlPath in GetAllGlobalBasicSettingsPaths())
                {
                    string bakPath = xmlPath + ".bak";
                    if (File.Exists(bakPath))
                    {
                        File.Copy(bakPath, xmlPath, true);
                        File.Delete(bakPath);
                    }
                    else if (File.Exists(xmlPath))
                    {
                        XDocument doc = XDocument.Load(xmlPath);
                        bool modified = false;
                        var fpsEl = doc.Descendants("int").FirstOrDefault(el => (string)el.Attribute("name") == "FramerateCap");
                        if (fpsEl != null) { fpsEl.Value = "60"; modified = true; }
                        var volEl = doc.Descendants("float").FirstOrDefault(el => (string)el.Attribute("name") == "MasterVolume");
                        if (volEl != null) { volEl.Value = "1"; modified = true; }
                        if (modified) doc.Save(xmlPath);
                    }
                }
            }
            catch { }

            s.EnableMaxAlts = false;
            ResetEfficiencyModeAll("Normal");
            ResetMemoryLimitsAll();
        }

        public static (int count, double totalMb) GetRobloxMemoryStats()
        {
            int count = 0;
            long totalBytes = 0;
            foreach (Process proc in Process.GetProcessesByName("RobloxPlayerBeta"))
            {
                try
                {
                    count++;
                    totalBytes += proc.WorkingSet64;
                }
                catch { }
                finally { proc.Dispose(); }
            }
            return (count, totalBytes / 1048576.0);
        }

        public static bool TrimProcessRam(int pid)
        {
            IntPtr hProc = OpenProcess(PROCESS_SET_QUOTA | PROCESS_QUERY_INFORMATION, false, (uint)pid);
            if (hProc == IntPtr.Zero)
                hProc = OpenProcess(PROCESS_SET_QUOTA | PROCESS_QUERY_LIMITED_INFORMATION, false, (uint)pid);
            if (hProc == IntPtr.Zero)
                return false;

            try
            {
                return EmptyWorkingSet(hProc);
            }
            catch
            {
                return false;
            }
            finally
            {
                CloseHandle(hProc);
            }
        }

        public static (int count, double mbBefore, double mbAfter, double mbFreed) TrimRobloxRamNow(int skipPid = 0)
        {
            int count = 0;
            long bytesBefore = 0;
            long bytesAfter = 0;
            AppSettings s;
            lock (SyncLock) s = _settings;

            foreach (Process proc in Process.GetProcessesByName("RobloxPlayerBeta"))
            {
                try
                {
                    if (skipPid > 0 && proc.Id == skipPid)
                        continue;
                    count++;
                    bytesBefore += proc.WorkingSet64;
                    if (s != null)
                    {
                        if (s.VeryLowMemoryPriority || s.EnableMaxAlts)
                            SetProcessMemoryPriority(proc.Id, true);
                        if (s.MaxRamPerTabMb >= 250)
                            SetProcessHardRamCap(proc.Id, s.MaxRamPerTabMb);
                    }
                    TrimProcessRam(proc.Id);
                    proc.Refresh();
                    bytesAfter += proc.WorkingSet64;
                }
                catch { }
                finally { proc.Dispose(); }
            }

            double mbBefore = bytesBefore / 1048576.0;
            double mbAfter = bytesAfter / 1048576.0;
            double mbFreed = Math.Max(0, mbBefore - mbAfter);
            return (count, mbBefore, mbAfter, mbFreed);
        }

        public static int ApplyCpuPriorityToRunningTabs(string mode)
        {
            ProcessPriorityClass target = ProcessPriorityClass.Normal;
            if (string.Equals(mode, "BelowNormal", StringComparison.OrdinalIgnoreCase))
                target = ProcessPriorityClass.BelowNormal;
            else if (string.Equals(mode, "Idle", StringComparison.OrdinalIgnoreCase))
                target = ProcessPriorityClass.Idle;

            int updated = 0;
            foreach (Process proc in Process.GetProcessesByName("RobloxPlayerBeta"))
            {
                try
                {
                    if (proc.PriorityClass != target)
                    {
                        proc.PriorityClass = target;
                        updated++;
                    }
                }
                catch { }
                finally { proc.Dispose(); }
            }
            return updated;
        }

        private static void PruneDeadWindowStyles()
        {
            var dead = SavedWindowStyles.Keys.Where(h => h == IntPtr.Zero || !IsWindow(h)).ToList();
            foreach (var h in dead)
                SavedWindowStyles.Remove(h);
        }

        private static bool ApplyBorderlessStyle(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero || !IsWindow(hWnd)) return false;
            try
            {
                IntPtr stylePtr = GetWindowLongPtr(hWnd, GWL_STYLE);
                long style = stylePtr.ToInt64();
                lock (StyleLock)
                {
                    PruneDeadWindowStyles();
                    if (!SavedWindowStyles.ContainsKey(hWnd))
                        SavedWindowStyles[hWnd] = stylePtr;
                }

                long newStyle = style & ~(WS_CAPTION | WS_THICKFRAME);
                if (newStyle != style)
                {
                    SetWindowLongPtr(hWnd, GWL_STYLE, new IntPtr(newStyle));
                    SetWindowPos(hWnd, IntPtr.Zero, 0, 0, 0, 0,
                        SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED);
                    return true;
                }
            }
            catch { }
            return false;
        }

        private static void GetDwmBorderDelta(IntPtr hWnd, out int left, out int top, out int right, out int bottom)
        {
            left = 0;
            top = 0;
            right = 0;
            bottom = 0;
            try
            {
                if (!GetWindowRect(hWnd, out RECT wr)) return;
                if (DwmGetWindowAttribute(hWnd, DWMWA_EXTENDED_FRAME_BOUNDS, out RECT fr, Marshal.SizeOf(typeof(RECT))) != 0) return;

                int dl = fr.Left - wr.Left;
                int dt = fr.Top - wr.Top;
                int dr = wr.Right - fr.Right;
                int db = wr.Bottom - fr.Bottom;

                if (dl >= 0 && dt >= 0 && dr >= 0 && db >= 0 && dl <= 40 && dt <= 40 && dr <= 40 && db <= 40)
                {
                    left = dl;
                    top = dt;
                    right = dr;
                    bottom = db;
                }
            }
            catch { }
        }

        public static Rectangle ForceResizeWindow(
            IntPtr hWnd,
            int targetX,
            int targetY,
            int targetW,
            int targetH,
            bool forceBorderless,
            bool autoBorderlessIfClamped = true)
        {
            if (hWnd == IntPtr.Zero || !IsWindow(hWnd))
                return new Rectangle(targetX, targetY, targetW, targetH);

            if (IsIconic(hWnd) || IsZoomed(hWnd))
            {
                ShowWindow(hWnd, SW_RESTORE);
                System.Threading.Thread.Sleep(40);
            }

            if (forceBorderless)
                ApplyBorderlessStyle(hWnd);

            GetDwmBorderDelta(hWnd, out int dl, out int dt, out int dr, out int db);
            uint flags = SWP_NOZORDER | SWP_NOACTIVATE | SWP_SHOWWINDOW | SWP_NOSENDCHANGING;
            SetWindowPos(hWnd, IntPtr.Zero, targetX - dl, targetY - dt, targetW + dl + dr, targetH + dt + db, flags);

            if (GetWindowRect(hWnd, out RECT actual))
            {
                if (autoBorderlessIfClamped && !forceBorderless &&
                    (actual.Width > targetW + 24 || actual.Height > targetH + 24))
                {
                    ApplyBorderlessStyle(hWnd);
                    GetDwmBorderDelta(hWnd, out dl, out dt, out dr, out db);
                    SetWindowPos(hWnd, IntPtr.Zero, targetX - dl, targetY - dt, targetW + dl + dr, targetH + dt + db, flags);
                    GetWindowRect(hWnd, out actual);
                }
                return Rectangle.FromLTRB(actual.Left + dl, actual.Top + dt, actual.Right - dr, actual.Bottom - db);
            }

            return new Rectangle(targetX, targetY, targetW, targetH);
        }

        public static int RestoreWindowBorders(Screen targetScreen = null)
        {
            Dictionary<IntPtr, IntPtr> savedMap;
            lock (StyleLock)
            {
                PruneDeadWindowStyles();
                savedMap = new Dictionary<IntPtr, IntPtr>(SavedWindowStyles);
                SavedWindowStyles.Clear();
            }

            Rectangle area = (targetScreen ?? Screen.PrimaryScreen).WorkingArea;
            var handles = new List<IntPtr>();
            var seen = new HashSet<IntPtr>();

            var activeWindows = MultiInstanceService.GetActiveRobloxWindows();
            try
            {
                foreach (var proc in activeWindows)
                {
                    try
                    {
                        IntPtr hWnd = proc.MainWindowHandle;
                        if (hWnd != IntPtr.Zero && IsWindow(hWnd) && seen.Add(hWnd))
                            handles.Add(hWnd);
                    }
                    catch { }
                }
            }
            finally
            {
                foreach (var p in activeWindows) p.Dispose();
            }

            foreach (var h in savedMap.Keys)
            {
                if (h != IntPtr.Zero && IsWindow(h) && seen.Add(h))
                    handles.Add(h);
            }

            long frameBits = WS_CAPTION | WS_THICKFRAME | WS_SYSMENU | WS_MINIMIZEBOX | WS_MAXIMIZEBOX;
            int restored = 0;
            int cascadeIdx = 0;

            foreach (IntPtr hWnd in handles)
            {
                try
                {
                    bool changed = false;
                    IntPtr curStylePtr = GetWindowLongPtr(hWnd, GWL_STYLE);
                    long curStyle = curStylePtr.ToInt64();
                    bool missingBorder = (curStyle & WS_CAPTION) == 0 || (curStyle & WS_THICKFRAME) == 0;

                    if (savedMap.TryGetValue(hWnd, out IntPtr origStyle))
                    {
                        long targetStyle = origStyle.ToInt64() | frameBits;
                        SetWindowLongPtr(hWnd, GWL_STYLE, new IntPtr(targetStyle));
                        SetWindowPos(hWnd, IntPtr.Zero, 0, 0, 0, 0,
                            SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED);
                        changed = true;
                    }
                    else if (missingBorder)
                    {
                        SetWindowLongPtr(hWnd, GWL_STYLE, new IntPtr(curStyle | frameBits));
                        SetWindowPos(hWnd, IntPtr.Zero, 0, 0, 0, 0,
                            SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED);
                        changed = true;
                    }

                    if (GetWindowRect(hWnd, out RECT r) && (r.Width < 760 || r.Height < 540))
                    {
                        if (IsIconic(hWnd))
                            ShowWindow(hWnd, SW_RESTORE);

                        int w = Math.Min(880, Math.Max(640, area.Width - 60));
                        int h = Math.Min(640, Math.Max(480, area.Height - 60));
                        int offset = (cascadeIdx * 28) % 160;
                        int x = Math.Min(area.Left + 40 + offset, Math.Max(area.Left, area.Right - w));
                        int y = Math.Min(area.Top + 30 + offset, Math.Max(area.Top, area.Bottom - h));
                        SetWindowPos(hWnd, IntPtr.Zero, x, y, w, h,
                            SWP_NOZORDER | SWP_NOACTIVATE | SWP_SHOWWINDOW | SWP_FRAMECHANGED);
                        cascadeIdx++;
                        changed = true;
                    }

                    if (changed)
                        restored++;
                }
                catch { }
            }
            return restored;
        }

        public static bool ExpandWindowHandle(IntPtr hWnd, Screen targetScreen = null)
        {
            if (hWnd == IntPtr.Zero || !IsWindow(hWnd))
                return false;

            try
            {
                IntPtr savedStyle = IntPtr.Zero;
                bool hadSaved;
                lock (StyleLock)
                {
                    hadSaved = SavedWindowStyles.TryGetValue(hWnd, out savedStyle);
                    if (hadSaved)
                        SavedWindowStyles.Remove(hWnd);
                }

                long frameBits = WS_CAPTION | WS_THICKFRAME | WS_SYSMENU | WS_MINIMIZEBOX | WS_MAXIMIZEBOX;
                long baseStyle = hadSaved ? savedStyle.ToInt64() : GetWindowLongPtr(hWnd, GWL_STYLE).ToInt64();
                SetWindowLongPtr(hWnd, GWL_STYLE, new IntPtr(baseStyle | frameBits));

                if (IsIconic(hWnd) || IsZoomed(hWnd))
                    ShowWindow(hWnd, SW_RESTORE);

                Rectangle area = (targetScreen ?? Screen.PrimaryScreen).WorkingArea;
                int w = Math.Min(920, Math.Max(640, area.Width - 40));
                int h = Math.Min(680, Math.Max(480, area.Height - 40));
                int x = area.Left + Math.Max(0, (area.Width - w) / 2);
                int y = area.Top + Math.Max(0, (area.Height - h) / 2);

                SetWindowPos(hWnd, IntPtr.Zero, x, y, w, h,
                    SWP_NOZORDER | SWP_SHOWWINDOW | SWP_FRAMECHANGED);
                SetForegroundWindow(hWnd);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static bool ExpandAccountWindow(Account account, Screen targetScreen = null)
        {
            if (account == null) return false;
            IntPtr hWnd = AfkAutomationService.FindWindowForAccount(account);
            if (hWnd == IntPtr.Zero) return false;
            return ExpandWindowHandle(hWnd, targetScreen);
        }

        public static int ArrangeAfkCompactTiles(Screen targetScreen = null, int tileW = 320, int tileH = 200, bool borderless = true)
        {
            var windows = MultiInstanceService.GetActiveRobloxWindows();
            try
            {
                int count = windows.Count;
                if (count == 0) return 0;

                int desiredW = Math.Max(160, Math.Min(tileW, 1200));
                int desiredH = Math.Max(120, Math.Min(tileH, 900));

                Rectangle area = (targetScreen ?? Screen.PrimaryScreen).WorkingArea;
                int cols = Math.Max(1, area.Width / desiredW);
                int rowsNeeded = (int)Math.Ceiling((double)count / cols);
                int actualW = desiredW;
                int actualH = desiredH;

                if (rowsNeeded * desiredH > area.Height)
                {
                    int bestCols = Math.Max(1, (int)Math.Ceiling(Math.Sqrt(count)));
                    int bestRows = (int)Math.Ceiling((double)count / bestCols);
                    actualW = Math.Max(160, Math.Min(desiredW, area.Width / bestCols));
                    actualH = Math.Max(120, Math.Min(desiredH, area.Height / bestRows));
                    cols = bestCols;
                }

                for (int i = 0; i < count; i++)
                {
                    IntPtr hWnd = windows[i].MainWindowHandle;
                    if (hWnd == IntPtr.Zero) continue;

                    int col = i % cols;
                    int row = i / cols;
                    ForceResizeWindow(
                        hWnd,
                        area.Left + col * actualW,
                        area.Top + row * actualH,
                        actualW,
                        actualH,
                        forceBorderless: borderless,
                        autoBorderlessIfClamped: true);
                }

                return count;
            }
            finally
            {
                foreach (var p in windows) p.Dispose();
            }
        }

        public static (int filesDeleted, double mbFreed) CleanRobloxCache()
        {
            string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            // Strictly safe cache folders only — NEVER touch LocalStorage, RobloxCookies.dat, or Versions
            string[] safeDirs =
            {
                Path.Combine(localApp, @"Temp\Roblox"),
                Path.Combine(localApp, @"Roblox\logs"),
                Path.Combine(localApp, @"Roblox\Downloads")
            };

            int deleted = 0;
            long bytesFreed = 0;

            foreach (string dir in safeDirs)
            {
                if (!Directory.Exists(dir)) continue;
                try
                {
                    foreach (string file in Directory.GetFiles(dir, "*", SearchOption.AllDirectories))
                    {
                        try
                        {
                            long len = new FileInfo(file).Length;
                            File.Delete(file);
                            deleted++;
                            bytesFreed += len;
                        }
                        catch { }
                    }
                }
                catch { }
            }

            return (deleted, bytesFreed / 1048576.0);
        }
    }
}

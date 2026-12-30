using RobloxAccountManager.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace RobloxAccountManager.Services
{
    public class TrackedLaunchSession
    {
        public long UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string BrowserTrackerId { get; set; } = string.Empty;
        public long PlaceId { get; set; }
        public string JobIdOrVip { get; set; } = string.Empty;
        public bool FollowUser { get; set; }
        public DateTime LaunchedAtUtc { get; set; }
        public DateTime LastSeenAliveUtc { get; set; }
        public int LastKnownPid { get; set; }
        public bool EverSeenProcess { get; set; }
        public int DisconnectedStrikes { get; set; }
        public bool EverSeenInGame { get; set; }
        public DateTime LastPresenceCheckUtc { get; set; } = DateTime.MinValue;
        public List<DateTime> RecentRelaunchesUtc { get; set; } = new List<DateTime>();
        public DateTime CooldownUntilUtc { get; set; } = DateTime.MinValue;
    }

    public static class AfkAutomationService
    {
        private const int SW_RESTORE = 9;
        private const int SW_MINIMIZE = 6;
        private const uint MOUSEEVENTF_MOVE = 0x0001;
        private const uint KEYEVENTF_KEYUP = 0x0002;
        private const byte VK_SPACE = 0x20;
        private const byte SCAN_SPACE = 0x39;
        private const byte VK_I = 0x49;
        private const byte SCAN_I = 0x17;
        private const byte VK_O = 0x4F;
        private const byte SCAN_O = 0x18;

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X;
            public int Y;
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

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool BringWindowToTop(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out POINT lpPoint);

        [DllImport("user32.dll")]
        private static extern bool SetCursorPos(int X, int Y);

        [DllImport("user32.dll")]
        private static extern void mouse_event(uint dwFlags, int dx, int dy, uint dwData, UIntPtr dwExtraInfo);

        [DllImport("user32.dll")]
        private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        private static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);

        [DllImport("kernel32.dll")]
        private static extern uint GetCurrentThreadId();

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowTextW(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowTextLengthW(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool SetWindowTextW(IntPtr hWnd, string lpString);

        private static readonly object SyncLock = new object();
        private static readonly object SessionLock = new object();
        private static readonly object CmdCacheLock = new object();

        private static readonly Dictionary<long, TrackedLaunchSession> Sessions = new Dictionary<long, TrackedLaunchSession>();
        private static readonly Dictionary<int, string> PidCmdCache = new Dictionary<int, string>();
        private static readonly Dictionary<int, DateTime> WindowlessPidsUtc = new Dictionary<int, DateTime>();
        private static readonly HashSet<IntPtr> RenamedHwnds = new HashSet<IntPtr>();

        private static AppSettings _settings;
        private static Func<List<Account>> _accountsProvider;
        private static System.Timers.Timer _timer;
        private static int _tickRunning;
        private static int _pulseRunning;
        private static int _relaunchRunning;
        private static DateTime _lastTitleRefreshUtc = DateTime.MinValue;
        private static DateTime _lastRelaunchSweepUtc = DateTime.MinValue;
        private static DateTime _lastAutoAntiAfkUtc = DateTime.MinValue;
        private static DateTime _lastZombieSweepUtc = DateTime.MinValue;

        public static volatile bool IsBatchLaunching;
        public static Action<string> OnStatusNote;

        public static int TotalAntiAfkPulses { get; private set; }
        public static int TotalAutoRelaunches { get; private set; }
        public static DateTime LastAntiAfkUtc { get; private set; } = DateTime.MinValue;

        public static int TrackedSessionCount
        {
            get
            {
                lock (SessionLock)
                    return Sessions.Count;
            }
        }

        public static void Initialize(AppSettings settings, Func<List<Account>> accountsProvider)
        {
            lock (SyncLock)
            {
                _settings = settings ?? new AppSettings();
                _accountsProvider = accountsProvider;
                _lastAutoAntiAfkUtc = DateTime.UtcNow;

                if (_timer == null)
                {
                    _timer = new System.Timers.Timer(3000) { AutoReset = true };
                    _timer.Elapsed += (s, e) => BackgroundTick();
                }
                _timer.Enabled = true;
            }
        }

        public static void UpdateSettings(AppSettings settings)
        {
            bool shouldResetTitles = false;
            lock (SyncLock)
            {
                _settings = settings ?? new AppSettings();
                shouldResetTitles = !_settings.RenameWindowsToAccount;
            }

            if (shouldResetTitles)
                ResetWindowTitles();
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
        }

        public static void RegisterLaunchedSession(Account account, long placeId, string jobIdOrVip, bool followUser, int pid = 0)
        {
            if (account == null || account.UserId <= 0) return;

            DateTime now = DateTime.UtcNow;
            string trackerId = account.EnsureBrowserTrackerId();

            lock (SessionLock)
            {
                if (Sessions.TryGetValue(account.UserId, out TrackedLaunchSession existing))
                {
                    existing.Username = account.Username ?? existing.Username;
                    existing.BrowserTrackerId = trackerId;
                    existing.PlaceId = placeId;
                    existing.JobIdOrVip = jobIdOrVip ?? string.Empty;
                    existing.FollowUser = followUser;
                    existing.LaunchedAtUtc = now;
                    existing.LastSeenAliveUtc = now;
                    if (pid > 0)
                    {
                        existing.LastKnownPid = pid;
                        existing.EverSeenProcess = true;
                    }
                    else
                    {
                        existing.LastKnownPid = 0;
                        existing.EverSeenProcess = false;
                    }
                    existing.CooldownUntilUtc = DateTime.MinValue;
                    existing.DisconnectedStrikes = 0;
                    existing.EverSeenInGame = false;
                    existing.LastPresenceCheckUtc = DateTime.MinValue;
                }
                else
                {
                    Sessions[account.UserId] = new TrackedLaunchSession
                    {
                        UserId = account.UserId,
                        Username = account.Username ?? string.Empty,
                        BrowserTrackerId = trackerId,
                        PlaceId = placeId,
                        JobIdOrVip = jobIdOrVip ?? string.Empty,
                        FollowUser = followUser,
                        LaunchedAtUtc = now,
                        LastSeenAliveUtc = now,
                        LastKnownPid = pid > 0 ? pid : 0,
                        EverSeenProcess = pid > 0,
                        DisconnectedStrikes = 0,
                        EverSeenInGame = false,
                        LastPresenceCheckUtc = DateTime.MinValue
                    };
                }
            }
        }

        public static void UnregisterAccount(long userId)
        {
            if (userId <= 0) return;
            lock (SessionLock)
            {
                Sessions.Remove(userId);
            }
        }

        public static void ClearTrackedSessions()
        {
            lock (SessionLock)
            {
                Sessions.Clear();
            }
        }

        public static bool ShouldTripCrashBreaker(List<DateTime> recentUtc, DateTime nowUtc, int maxRetries, double windowMinutes = 5.0)
        {
            if (recentUtc == null) return false;
            int limit = Math.Max(1, maxRetries);
            DateTime cutoff = nowUtc.AddMinutes(-Math.Max(0.5, windowMinutes));
            recentUtc.RemoveAll(dt => dt < cutoff);
            return recentUtc.Count >= limit;
        }

        public static bool ShouldTriggerDisconnectRelaunch(int presenceType, ref int strikes, int threshold = 3)
        {
            if (presenceType == 2)
            {
                strikes = 0;
                return false;
            }
            if (presenceType == 0 || presenceType == 1)
            {
                strikes++;
                return strikes >= Math.Max(1, threshold);
            }
            return false;
        }

        public static bool TryGetActiveTrackedSession(long userId, out long placeId, out string jobIdOrVip, out int pid)
        {
            placeId = 0;
            jobIdOrVip = string.Empty;
            pid = 0;
            if (userId <= 0) return false;

            string trackerId;
            int lastPid;
            lock (SessionLock)
            {
                if (!Sessions.TryGetValue(userId, out TrackedLaunchSession ses))
                    return false;
                placeId = ses.PlaceId;
                jobIdOrVip = ses.JobIdOrVip ?? string.Empty;
                trackerId = ses.BrowserTrackerId ?? string.Empty;
                lastPid = ses.LastKnownPid;
            }

            var alivePids = new HashSet<int>();
            foreach (Process proc in Process.GetProcessesByName("RobloxPlayerBeta"))
            {
                try { alivePids.Add(proc.Id); }
                catch { }
                finally { proc.Dispose(); }
            }

            if (alivePids.Count == 0)
                return false;

            Dictionary<int, string> cmdMap = GetProcessCommandLinesCached(alivePids);
            foreach (int alivePid in alivePids)
            {
                if (!string.IsNullOrEmpty(trackerId) &&
                    cmdMap.TryGetValue(alivePid, out string cmd) &&
                    RobloxLauncherService.MatchesBrowserTrackerId(cmd, trackerId))
                {
                    pid = alivePid;
                    return true;
                }
            }

            if (lastPid > 0 && alivePids.Contains(lastPid))
            {
                pid = lastPid;
                return true;
            }

            return false;
        }

        public static IntPtr FindWindowForAccount(Account account)
        {
            if (account == null) return IntPtr.Zero;

            var windows = MultiInstanceService.GetActiveRobloxWindows();
            try
            {
                if (windows.Count == 0) return IntPtr.Zero;

                var alivePids = new HashSet<int>();
                foreach (var proc in windows)
                {
                    try { alivePids.Add(proc.Id); }
                    catch { }
                }

                Dictionary<int, string> cmdMap = GetProcessCommandLinesCached(alivePids);
                int trackedPid = 0;
                lock (SessionLock)
                {
                    if (Sessions.TryGetValue(account.UserId, out TrackedLaunchSession ses))
                        trackedPid = ses.LastKnownPid;
                }

                foreach (var proc in windows)
                {
                    try
                    {
                        IntPtr hWnd = proc.MainWindowHandle;
                        if (hWnd == IntPtr.Zero || !IsWindow(hWnd)) continue;

                        if (!string.IsNullOrEmpty(account.BrowserTrackerId) &&
                            cmdMap.TryGetValue(proc.Id, out string cmd) &&
                            RobloxLauncherService.MatchesBrowserTrackerId(cmd, account.BrowserTrackerId))
                        {
                            return hWnd;
                        }
                    }
                    catch { }
                }

                if (trackedPid > 0)
                {
                    foreach (var proc in windows)
                    {
                        try
                        {
                            if (proc.Id == trackedPid && proc.MainWindowHandle != IntPtr.Zero && IsWindow(proc.MainWindowHandle))
                                return proc.MainWindowHandle;
                        }
                        catch { }
                    }
                }
            }
            finally
            {
                foreach (var p in windows) p.Dispose();
            }

            return IntPtr.Zero;
        }

        public static string FormatAccountWindowTitle(Account acc, bool hideUsernames)
        {
            if (acc == null) return "Roblox";

            string label;
            if (!string.IsNullOrWhiteSpace(acc.Alias))
            {
                label = acc.Alias.Trim();
            }
            else if (hideUsernames)
            {
                string u = (acc.Username ?? string.Empty).Trim();
                if (u.Length <= 3)
                    label = "***";
                else
                    label = u.Substring(0, 2) + "***" + u.Substring(u.Length - 1);
            }
            else
            {
                label = (acc.Username ?? string.Empty).Trim();
            }

            if (string.IsNullOrEmpty(label))
                return "Roblox";

            return $"[{label}] - Roblox";
        }

        public static int RefreshWindowTitlesNow(AppSettings settings = null, List<Account> accounts = null)
        {
            AppSettings s = settings ?? GetSettingsSnapshot();
            if (s == null || !s.RenameWindowsToAccount) return 0;

            List<Account> accList = accounts ?? GetAccountsSnapshot();
            if (accList.Count == 0) return 0;

            var alivePids = new HashSet<int>();
            var windows = MultiInstanceService.GetActiveRobloxWindows();
            int updated = 0;

            try
            {
                if (windows.Count == 0)
                {
                    PruneCaches(alivePids);
                    return 0;
                }

                foreach (var proc in windows)
                {
                    try { alivePids.Add(proc.Id); }
                    catch { }
                }

                Dictionary<int, string> cmdMap = GetProcessCommandLinesCached(alivePids);

                lock (SessionLock)
                {
                    foreach (var proc in windows)
                    {
                        try
                        {
                            int pid = proc.Id;
                            IntPtr hWnd = proc.MainWindowHandle;
                            if (hWnd == IntPtr.Zero || !IsWindow(hWnd)) continue;

                            cmdMap.TryGetValue(pid, out string cmd);
                            Account matched = FindAccountForProcess(pid, cmd, accList);
                            if (matched == null) continue;

                            string desired = FormatAccountWindowTitle(matched, s.HideUsernames);
                            string current = GetWindowTitle(hWnd);
                            if (!string.Equals(current, desired, StringComparison.Ordinal))
                            {
                                if (SetWindowTextW(hWnd, desired))
                                    updated++;
                            }
                            RenamedHwnds.Add(hWnd);

                            if (Sessions.TryGetValue(matched.UserId, out TrackedLaunchSession ses))
                            {
                                ses.LastKnownPid = pid;
                                ses.EverSeenProcess = true;
                                ses.LastSeenAliveUtc = DateTime.UtcNow;
                            }
                        }
                        catch { }
                    }
                }

                PruneCaches(alivePids);
            }
            finally
            {
                foreach (var p in windows) p.Dispose();
            }

            return updated;
        }

        public static void ResetWindowTitles()
        {
            List<IntPtr> toReset;
            lock (SessionLock)
            {
                toReset = RenamedHwnds.ToList();
                RenamedHwnds.Clear();
            }

            foreach (IntPtr hWnd in toReset)
            {
                try
                {
                    if (hWnd != IntPtr.Zero && IsWindow(hWnd))
                        SetWindowTextW(hWnd, "Roblox");
                }
                catch { }
            }
        }

        public static async Task<int> PulseAntiAfkAsync(AppSettings settings = null, bool includeForeground = false)
        {
            if (Interlocked.CompareExchange(ref _pulseRunning, 1, 0) != 0)
                return 0;

            AppSettings s = settings ?? GetSettingsSnapshot();
            string mode = s != null && !string.IsNullOrWhiteSpace(s.AntiAfkMode) ? s.AntiAfkMode : "MouseNudge";

            IntPtr originalFg = GetForegroundWindow();
            bool haveOrigCursor = GetCursorPos(out POINT originalPt);
            int pulsed = 0;

            try
            {
                var windows = MultiInstanceService.GetActiveRobloxWindows();
                try
                {
                    foreach (var proc in windows)
                    {
                        try
                        {
                            IntPtr hWnd = proc.MainWindowHandle;
                            if (hWnd == IntPtr.Zero || !IsWindow(hWnd)) continue;
                            if (!includeForeground && hWnd == originalFg) continue;

                            bool wasMinimized = IsIconic(hWnd);
                            if (wasMinimized)
                                ShowWindow(hWnd, SW_RESTORE);

                            if (ForceFocusWindow(hWnd))
                            {
                                await Task.Delay(110);
                                await ExecuteAntiAfkActionAsync(hWnd, mode);
                                await Task.Delay(60);
                                pulsed++;
                            }

                            if (wasMinimized)
                                ShowWindow(hWnd, SW_MINIMIZE);

                            await Task.Delay(40);
                        }
                        catch { }
                    }
                }
                finally
                {
                    foreach (var p in windows) p.Dispose();
                }

                if (pulsed > 0 || includeForeground)
                {
                    LastAntiAfkUtc = DateTime.UtcNow;
                    if (pulsed > 0)
                        TotalAntiAfkPulses += pulsed;
                }
            }
            finally
            {
                try
                {
                    if (haveOrigCursor)
                        SetCursorPos(originalPt.X, originalPt.Y);
                    if (originalFg != IntPtr.Zero && IsWindow(originalFg))
                        ForceFocusWindow(originalFg);
                }
                catch { }
                Interlocked.Exchange(ref _pulseRunning, 0);
            }

            return pulsed;
        }

        private static async Task ExecuteAntiAfkActionAsync(IntPtr hWnd, string mode)
        {
            if (string.Equals(mode, "SpaceJump", StringComparison.OrdinalIgnoreCase))
            {
                await SendKeyTapAsync(VK_SPACE, SCAN_SPACE);
            }
            else if (string.Equals(mode, "CameraZoom", StringComparison.OrdinalIgnoreCase))
            {
                await SendKeyTapAsync(VK_I, SCAN_I);
                await Task.Delay(60);
                await SendKeyTapAsync(VK_O, SCAN_O);
            }
            else
            {
                if (GetWindowRect(hWnd, out RECT r) && r.Width > 20 && r.Height > 20)
                {
                    int cx = (r.Left + r.Right) / 2;
                    int cy = (r.Top + r.Bottom) / 2;
                    SetCursorPos(cx, cy);
                    await Task.Delay(30);
                }

                mouse_event(MOUSEEVENTF_MOVE, 4, 2, 0, UIntPtr.Zero);
                await Task.Delay(40);
                mouse_event(MOUSEEVENTF_MOVE, -4, -2, 0, UIntPtr.Zero);
            }
        }

        private static async Task SendKeyTapAsync(byte vk, byte scan)
        {
            keybd_event(vk, scan, 0, UIntPtr.Zero);
            await Task.Delay(70);
            keybd_event(vk, scan, KEYEVENTF_KEYUP, UIntPtr.Zero);
        }

        private static bool ForceFocusWindow(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero || !IsWindow(hWnd)) return false;

            IntPtr currentFg = GetForegroundWindow();
            if (currentFg == hWnd) return true;

            uint fgThread = currentFg != IntPtr.Zero ? GetWindowThreadProcessId(currentFg, out _) : 0;
            uint targetThread = GetWindowThreadProcessId(hWnd, out _);
            uint myThread = GetCurrentThreadId();
            bool attachedFg = false;
            bool attachedTarget = false;

            try
            {
                if (fgThread != 0 && fgThread != myThread)
                    attachedFg = AttachThreadInput(myThread, fgThread, true);
                if (targetThread != 0 && targetThread != myThread && targetThread != fgThread)
                    attachedTarget = AttachThreadInput(myThread, targetThread, true);

                BringWindowToTop(hWnd);
                SetForegroundWindow(hWnd);
                return GetForegroundWindow() == hWnd || SetForegroundWindow(hWnd);
            }
            catch
            {
                return false;
            }
            finally
            {
                if (attachedTarget) AttachThreadInput(myThread, targetThread, false);
                if (attachedFg) AttachThreadInput(myThread, fgThread, false);
            }
        }

        private static void BackgroundTick()
        {
            if (Interlocked.CompareExchange(ref _tickRunning, 1, 0) != 0)
                return;

            try
            {
                AppSettings s = GetSettingsSnapshot();
                if (s == null) return;

                DateTime now = DateTime.UtcNow;

                if (s.RenameWindowsToAccount && (now - _lastTitleRefreshUtc).TotalSeconds >= 5)
                {
                    _lastTitleRefreshUtc = now;
                    RefreshWindowTitlesNow(s);
                }

                if (s.EnableAntiAfk && _pulseRunning == 0)
                {
                    int intervalMin = Math.Max(1, Math.Min(19, s.AntiAfkIntervalMinutes));
                    if ((now - _lastAutoAntiAfkUtc).TotalMinutes >= intervalMin)
                    {
                        _lastAutoAntiAfkUtc = now;
                        _ = Task.Run(async () =>
                        {
                            try { await PulseAntiAfkAsync(s, includeForeground: false); }
                            catch { }
                        });
                    }
                }

                if (s.EnableAutoRelaunch && !IsBatchLaunching && _relaunchRunning == 0)
                {
                    int checkSec = Math.Max(10, Math.Min(300, s.AutoRelaunchCheckSeconds));
                    if ((now - _lastRelaunchSweepUtc).TotalSeconds >= checkSec)
                    {
                        _lastRelaunchSweepUtc = now;
                        if (Interlocked.CompareExchange(ref _relaunchRunning, 1, 0) == 0)
                        {
                            _ = Task.Run(async () =>
                            {
                                try { await RunAutoRelaunchSweepAsync(s); }
                                finally { Interlocked.Exchange(ref _relaunchRunning, 0); }
                            });
                        }
                    }
                }

                if (!IsBatchLaunching && (now - _lastZombieSweepUtc).TotalSeconds >= 30)
                {
                    _lastZombieSweepUtc = now;
                    SweepWindowlessZombies(now);
                }
            }
            catch { }
            finally
            {
                Interlocked.Exchange(ref _tickRunning, 0);
            }
        }

        private static async Task RunAutoRelaunchSweepAsync(AppSettings s)
        {
            DateTime now = DateTime.UtcNow;

            if (IsRobloxUpdaterRunning())
            {
                lock (SessionLock)
                {
                    foreach (var ses in Sessions.Values)
                        ses.LaunchedAtUtc = now;
                }
                return;
            }

            List<Account> accounts = GetAccountsSnapshot();
            if (accounts.Count == 0) return;

            var alivePids = new HashSet<int>();
            foreach (Process proc in Process.GetProcessesByName("RobloxPlayerBeta"))
            {
                try { alivePids.Add(proc.Id); }
                catch { }
                finally { proc.Dispose(); }
            }

            Dictionary<int, string> cmdMap = GetProcessCommandLinesCached(alivePids);
            PruneCaches(alivePids);

            var toRelaunch = new List<(TrackedLaunchSession session, Account account)>();
            var alivePresenceCandidates = new List<(TrackedLaunchSession session, Account account, int pid)>();

            lock (SessionLock)
            {
                foreach (var ses in Sessions.Values)
                {
                    bool alive = false;
                    int matchedPid = 0;
                    foreach (int pid in alivePids)
                    {
                        cmdMap.TryGetValue(pid, out string cmd);
                        if (!string.IsNullOrEmpty(ses.BrowserTrackerId) &&
                            RobloxLauncherService.MatchesBrowserTrackerId(cmd, ses.BrowserTrackerId))
                        {
                            ses.LastKnownPid = pid;
                            ses.EverSeenProcess = true;
                            ses.LastSeenAliveUtc = now;
                            alive = true;
                            matchedPid = pid;
                            break;
                        }
                        if (ses.LastKnownPid > 0 && ses.LastKnownPid == pid)
                        {
                            ses.LastSeenAliveUtc = now;
                            alive = true;
                            matchedPid = pid;
                            break;
                        }
                    }

                    if (alive)
                    {
                        if ((now - ses.LaunchedAtUtc).TotalSeconds >= 150 &&
                            ses.CooldownUntilUtc <= now &&
                            (now - ses.LastPresenceCheckUtc).TotalSeconds >= 22)
                        {
                            Account aliveAcc = accounts.FirstOrDefault(a => a.UserId == ses.UserId);
                            if (aliveAcc != null && !string.IsNullOrWhiteSpace(aliveAcc.SecurityToken))
                                alivePresenceCandidates.Add((ses, aliveAcc, matchedPid));
                        }
                        continue;
                    }

                    // 55-second startup grace period
                    if ((now - ses.LaunchedAtUtc).TotalSeconds < 55)
                        continue;

                    if (ses.CooldownUntilUtc > now)
                        continue;

                    if (ShouldTripCrashBreaker(ses.RecentRelaunchesUtc, now, s.CrashBreakerMaxRetries, 5.0))
                    {
                        ses.CooldownUntilUtc = now.AddMinutes(10);
                        OnStatusNote?.Invoke($"Crash breaker paused auto-relaunch for {ses.Username} (10m cooldown).");
                        continue;
                    }

                    Account acc = accounts.FirstOrDefault(a => a.UserId == ses.UserId);
                    if (acc == null || string.IsNullOrWhiteSpace(acc.SecurityToken))
                        continue;

                    ses.RecentRelaunchesUtc.Add(now);
                    toRelaunch.Add((ses, acc));
                }
            }

            // Detect tabs stuck on Roblox's "Disconnected (Error Code: 256 / 277 / 267)" overlay via self-presence
            foreach (var cand in alivePresenceCandidates)
            {
                if (!s.EnableAutoRelaunch || IsBatchLaunching || IsRobloxUpdaterRunning())
                    break;

                var (prOk, prType, _) = await RobloxApiService.QuerySelfPresenceAsync(cand.account.SecurityToken, cand.session.UserId);
                if (!prOk) continue;

                bool triggerRelaunch = false;
                bool trippedBreaker = false;
                int strikes = 0;

                lock (SessionLock)
                {
                    DateTime checkNow = DateTime.UtcNow;
                    cand.session.LastPresenceCheckUtc = checkNow;
                    if (prType == 2)
                        cand.session.EverSeenInGame = true;

                    strikes = cand.session.DisconnectedStrikes;
                    bool shouldRelaunch = ShouldTriggerDisconnectRelaunch(prType, ref strikes, 3);
                    cand.session.DisconnectedStrikes = strikes;

                    if (shouldRelaunch)
                    {
                        if (ShouldTripCrashBreaker(cand.session.RecentRelaunchesUtc, checkNow, s.CrashBreakerMaxRetries, 5.0))
                        {
                            cand.session.CooldownUntilUtc = checkNow.AddMinutes(10);
                            cand.session.DisconnectedStrikes = 0;
                            trippedBreaker = true;
                        }
                        else
                        {
                            cand.session.DisconnectedStrikes = 0;
                            cand.session.RecentRelaunchesUtc.Add(checkNow);
                            triggerRelaunch = true;
                        }
                    }
                }

                if (trippedBreaker)
                {
                    OnStatusNote?.Invoke($"Crash breaker paused auto-relaunch for {cand.session.Username} (10m cooldown).");
                    continue;
                }

                if (triggerRelaunch)
                {
                    OnStatusNote?.Invoke($"Detected disconnected tab for {cand.account.Username}; closing and relaunching.");
                    await RobloxLauncherService.CloseExistingAccountTabAsync(cand.session.BrowserTrackerId);
                    if (cand.pid > 0)
                    {
                        try
                        {
                            using Process p = Process.GetProcessById(cand.pid);
                            if (string.Equals(p.ProcessName, "RobloxPlayerBeta", StringComparison.OrdinalIgnoreCase) && !p.HasExited)
                                p.Kill();
                        }
                        catch { }
                    }
                    toRelaunch.Add((cand.session, cand.account));
                }
            }

            for (int i = 0; i < toRelaunch.Count; i++)
            {
                if (!s.EnableAutoRelaunch || IsBatchLaunching || IsRobloxUpdaterRunning())
                    break;

                var (ses, acc) = toRelaunch[i];
                var (ok, _) = await RobloxLauncherService.LaunchAccountAsync(acc, s, ses.PlaceId, ses.JobIdOrVip, ses.FollowUser);
                if (ok)
                {
                    TotalAutoRelaunches++;
                    OnStatusNote?.Invoke($"Auto-relaunched {acc.Username}.");
                }

                if (i < toRelaunch.Count - 1)
                {
                    int waitSec = Math.Max(3, s.LaunchDelaySeconds);
                    await Task.Delay(waitSec * 1000);
                }
            }
        }

        private static void SweepWindowlessZombies(DateTime nowUtc)
        {
            if (IsRobloxUpdaterRunning())
                return;

            var trackedPids = new HashSet<int>();
            lock (SessionLock)
            {
                foreach (var ses in Sessions.Values)
                {
                    if (ses.LastKnownPid > 0)
                        trackedPids.Add(ses.LastKnownPid);
                }
            }

            var seenWindowless = new HashSet<int>();
            foreach (Process proc in Process.GetProcessesByName("RobloxPlayerBeta"))
            {
                try
                {
                    int pid = proc.Id;
                    if (trackedPids.Contains(pid))
                        continue;
                    if (proc.MainWindowHandle != IntPtr.Zero)
                        continue;

                    seenWindowless.Add(pid);
                    DateTime firstSeen;
                    lock (CmdCacheLock)
                    {
                        if (!WindowlessPidsUtc.TryGetValue(pid, out firstSeen))
                        {
                            WindowlessPidsUtc[pid] = nowUtc;
                            continue;
                        }
                    }

                    if ((nowUtc - firstSeen).TotalSeconds >= 150)
                    {
                        try { proc.Kill(); } catch { }
                        lock (CmdCacheLock)
                            WindowlessPidsUtc.Remove(pid);
                    }
                }
                catch { }
                finally { proc.Dispose(); }
            }

            lock (CmdCacheLock)
            {
                var stale = WindowlessPidsUtc.Keys.Where(id => !seenWindowless.Contains(id)).ToList();
                foreach (int id in stale)
                    WindowlessPidsUtc.Remove(id);
            }
        }

        private static bool IsRobloxUpdaterRunning()
        {
            string[] names = { "RobloxPlayerInstaller", "RobloxPlayerLauncher" };
            foreach (string name in names)
            {
                try
                {
                    var procs = Process.GetProcessesByName(name);
                    bool any = procs.Length > 0;
                    foreach (var p in procs) p.Dispose();
                    if (any) return true;
                }
                catch { }
            }
            return false;
        }

        private static Account FindAccountForProcess(int pid, string cmdLine, List<Account> accounts)
        {
            if (!string.IsNullOrEmpty(cmdLine))
            {
                foreach (var acc in accounts)
                {
                    if (!string.IsNullOrEmpty(acc.BrowserTrackerId) &&
                        RobloxLauncherService.MatchesBrowserTrackerId(cmdLine, acc.BrowserTrackerId))
                    {
                        return acc;
                    }
                }
            }

            foreach (var ses in Sessions.Values)
            {
                if (ses.LastKnownPid == pid && pid > 0)
                {
                    var matched = accounts.FirstOrDefault(a => a.UserId == ses.UserId);
                    if (matched != null) return matched;
                }
            }

            return null;
        }

        private static Dictionary<int, string> GetProcessCommandLinesCached(HashSet<int> alivePids)
        {
            bool needsWmi = false;
            lock (CmdCacheLock)
            {
                foreach (int pid in alivePids)
                {
                    if (!PidCmdCache.ContainsKey(pid))
                    {
                        needsWmi = true;
                        break;
                    }
                }
            }

            if (needsWmi)
            {
                var fresh = new Dictionary<int, string>();
                try
                {
                    using var searcher = new ManagementObjectSearcher("SELECT ProcessId, CommandLine FROM Win32_Process WHERE Name = 'RobloxPlayerBeta.exe'");
                    using var results = searcher.Get();
                    foreach (ManagementBaseObject obj in results)
                    {
                        try
                        {
                            if (obj["ProcessId"] == null) continue;
                            int pid = Convert.ToInt32(obj["ProcessId"]);
                            string cmd = obj["CommandLine"]?.ToString() ?? string.Empty;
                            fresh[pid] = cmd;
                        }
                        finally { obj.Dispose(); }
                    }
                }
                catch { }

                lock (CmdCacheLock)
                {
                    foreach (var kv in fresh)
                        PidCmdCache[kv.Key] = kv.Value;

                    foreach (int pid in alivePids)
                    {
                        if (!PidCmdCache.ContainsKey(pid))
                            PidCmdCache[pid] = string.Empty;
                    }
                }
            }

            lock (CmdCacheLock)
            {
                return new Dictionary<int, string>(PidCmdCache);
            }
        }

        private static void PruneCaches(HashSet<int> alivePids)
        {
            lock (CmdCacheLock)
            {
                var dead = PidCmdCache.Keys.Where(pid => !alivePids.Contains(pid)).ToList();
                foreach (int pid in dead)
                    PidCmdCache.Remove(pid);
            }

            lock (SessionLock)
            {
                RenamedHwnds.RemoveWhere(h => h == IntPtr.Zero || !IsWindow(h));
            }
        }

        private static string GetWindowTitle(IntPtr hWnd)
        {
            try
            {
                int len = GetWindowTextLengthW(hWnd);
                if (len <= 0) return string.Empty;
                var sb = new StringBuilder(len + 2);
                GetWindowTextW(hWnd, sb, sb.Capacity);
                return sb.ToString();
            }
            catch
            {
                return string.Empty;
            }
        }

        private static AppSettings GetSettingsSnapshot()
        {
            lock (SyncLock)
                return _settings;
        }

        private static List<Account> GetAccountsSnapshot()
        {
            Func<List<Account>> provider;
            lock (SyncLock)
                provider = _accountsProvider;

            if (provider == null) return new List<Account>();
            try
            {
                var list = provider();
                return list != null ? list.ToList() : new List<Account>();
            }
            catch
            {
                return new List<Account>();
            }
        }
    }
}

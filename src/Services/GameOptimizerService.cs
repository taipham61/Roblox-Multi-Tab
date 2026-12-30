using RobloxAccountManager.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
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
        private const int ProcessPowerThrottling = 4;
        private const uint PROCESS_POWER_THROTTLING_CURRENT_VERSION = 1;
        private const uint PROCESS_POWER_THROTTLING_EXECUTION_SPEED = 0x1;
        private const int SW_RESTORE = 9;
        private const int GWL_STYLE = -16;
        private const long WS_CAPTION = 0x00C00000L;
        private const long WS_THICKFRAME = 0x00040000L;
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
        }

        private static void BackgroundTick()
        {
            AppSettings s;
            lock (SyncLock) s = _settings;
            if (s == null) return;

            Process[] robloxProcs = Process.GetProcessesByName("RobloxPlayerBeta");
            if (robloxProcs.Length == 0)
                return;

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
                    ProcessPriorityClass target = isForeground ? ProcessPriorityClass.Normal : ProcessPriorityClass.Idle;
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
                s.CpuPriorityMode = "BelowNormal";
                s.CompactAfkWindow = false;
                s.AfkTileWidth = 360;
                s.AfkTileHeight = 230;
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
                s.CpuPriorityMode = "BelowNormal";
                s.CompactAfkWindow = true;
                s.AfkTileWidth = 280;
                s.AfkTileHeight = 180;
                s.AfkBorderlessCompact = true;
                s.EnableMaxAlts = true;
                s.UnlockFps = true;
                s.MaxFps = 15;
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

            foreach (Process proc in Process.GetProcessesByName("RobloxPlayerBeta"))
            {
                try
                {
                    if (skipPid > 0 && proc.Id == skipPid)
                        continue;
                    count++;
                    bytesBefore += proc.WorkingSet64;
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

        public static int RestoreWindowBorders()
        {
            List<KeyValuePair<IntPtr, IntPtr>> snapshot;
            lock (StyleLock)
            {
                PruneDeadWindowStyles();
                snapshot = SavedWindowStyles.ToList();
                SavedWindowStyles.Clear();
            }

            int restored = 0;
            foreach (var kv in snapshot)
            {
                try
                {
                    if (kv.Key == IntPtr.Zero || !IsWindow(kv.Key)) continue;
                    SetWindowLongPtr(kv.Key, GWL_STYLE, kv.Value);
                    SetWindowPos(kv.Key, IntPtr.Zero, 0, 0, 0, 0,
                        SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED);
                    restored++;
                }
                catch { }
            }
            return restored;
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

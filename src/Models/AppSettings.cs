namespace RobloxAccountManager.Models
{
    public class AppSettings
    {
        public bool EnableMultiRoblox { get; set; } = true;
        public bool DirectJoin { get; set; } = false;
        public string RobloxClientMode { get; set; } = "AutoGlobal";
        public string CustomRobloxExePath { get; set; } = string.Empty;
        public int LaunchDelaySeconds { get; set; } = 8;
        public bool AutoCloseSameAccount { get; set; } = true;
        public bool HideUsernames { get; set; } = false;
        public bool ShowGroups { get; set; } = true;
        public bool UnlockFps { get; set; } = false;
        public int MaxFps { get; set; } = 120;
        public string GraphicsPreset { get; set; } = "Default";
        public string RendererMode { get; set; } = "Auto";
        public int GraphicsQualityLevel { get; set; } = 0;
        public bool DisablePostFx { get; set; } = false;
        public bool DisableShadows { get; set; } = false;
        public bool DisableGrass { get; set; } = false;
        public bool LowTextureQuality { get; set; } = false;
        public bool DisableDpiScale { get; set; } = false;
        public bool MuteAfkAudio { get; set; } = false;
        public bool AutoTrimRam { get; set; } = false;
        public int RamTrimIntervalSeconds { get; set; } = 60;
        public int MaxRamPerTabMb { get; set; } = 0;
        public bool VeryLowMemoryPriority { get; set; } = false;
        public string CpuPriorityMode { get; set; } = "Normal";
        public bool CompactAfkWindow { get; set; } = false;
        public int AfkTileWidth { get; set; } = 360;
        public int AfkTileHeight { get; set; } = 230;
        public bool AfkBorderlessCompact { get; set; } = true;
        public bool EnableMaxAlts { get; set; } = false;
        public bool RenameWindowsToAccount { get; set; } = true;
        public bool EnableAntiAfk { get; set; } = false;
        public int AntiAfkIntervalMinutes { get; set; } = 12;
        public string AntiAfkMode { get; set; } = "MouseNudge";
        public bool EnableAutoRelaunch { get; set; } = false;
        public int AutoRelaunchCheckSeconds { get; set; } = 25;
        public int CrashBreakerMaxRetries { get; set; } = 3;
        public bool CheckUpdatesOnStartup { get; set; } = true;
        public bool XmlFpsApplied { get; set; } = false;
        public int XmlOriginalFps { get; set; } = 60;
        public bool XmlQualityApplied { get; set; } = false;
        public int XmlOriginalQuality { get; set; } = 3;
        public int XmlOriginalSavedQuality { get; set; } = 3;
        public int XmlOriginalOptimizationMode { get; set; } = 0;
        public bool XmlMuteApplied { get; set; } = false;
        public float XmlOriginalVolume { get; set; } = 1f;
        public bool XmlReducedMotionApplied { get; set; } = false;
        public bool XmlOriginalReducedMotion { get; set; } = false;
        public bool LockCookiesFile { get; set; } = true;
        public bool ShuffleServer { get; set; } = false;
        public string LastPlaceId { get; set; } = string.Empty;
        public string LastJobId { get; set; } = string.Empty;
        public string LastFollowUsername { get; set; } = string.Empty;

        public string Language { get; set; } = "en";
        public int ThemeSchemaVersion { get; set; } = 2;
        public int OptimizerSafetyVersion { get; set; } = 3;

        public bool IsDarkMode { get; set; } = true;
        public string BackgroundHex { get; set; } = "#0E1118";
        public string SurfaceHex { get; set; } = "#151A25";
        public string InputBgHex { get; set; } = "#0B0E14";
        public string ForegroundHex { get; set; } = "#F8FAFC";
        public string AccentHex { get; set; } = "#F97316";
        public string AccentSecondaryHex { get; set; } = "#38BDF8";
        public string BorderHex { get; set; } = "#242D3F";
        public string ButtonBgHex { get; set; } = "#1B2230";

        public void ApplyDarkPreset()
        {
            IsDarkMode = true;
            BackgroundHex = "#0E1118";
            SurfaceHex = "#151A25";
            InputBgHex = "#0B0E14";
            ForegroundHex = "#F8FAFC";
            AccentHex = "#F97316";
            AccentSecondaryHex = "#38BDF8";
            BorderHex = "#242D3F";
            ButtonBgHex = "#1B2230";
            ThemeSchemaVersion = 2;
        }

        public void ApplyLightPreset()
        {
            IsDarkMode = false;
            BackgroundHex = "#F4F6FA";
            SurfaceHex = "#FFFFFF";
            InputBgHex = "#F8FAFC";
            ForegroundHex = "#0F172A";
            AccentHex = "#F97316";
            AccentSecondaryHex = "#0284C7";
            BorderHex = "#CBD5E1";
            ButtonBgHex = "#E8EEF5";
            ThemeSchemaVersion = 2;
        }
    }
}

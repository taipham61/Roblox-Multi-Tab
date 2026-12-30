using Microsoft.Win32;
using RobloxAccountManager.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web;

namespace RobloxAccountManager.Services
{
    public class RobloxInstallation
    {
        public string ClientType { get; set; } = "Global";
        public string VersionName { get; set; } = string.Empty;
        public string ExecutablePath { get; set; } = string.Empty;
        public DateTime LastWriteTime { get; set; }

        public string DisplayLabel => $"[{ClientType}] {VersionName}";
    }

    public static class RobloxLauncherService
    {
        private static bool IsVngPath(string path)
        {
            return !string.IsNullOrEmpty(path) &&
                   path.IndexOf("RobloxPCVNG", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string ClassifyClientType(string path)
        {
            if (string.IsNullOrEmpty(path)) return "Custom";
            if (path.IndexOf("RobloxPCVNG", StringComparison.OrdinalIgnoreCase) >= 0) return "VNG";
            if (path.IndexOf("Bloxstrap", StringComparison.OrdinalIgnoreCase) >= 0) return "Bloxstrap";
            if (path.IndexOf("Fishstrap", StringComparison.OrdinalIgnoreCase) >= 0) return "Fishstrap";
            if (path.IndexOf(@"\Roblox\Versions\", StringComparison.OrdinalIgnoreCase) >= 0) return "Global";
            return "Custom";
        }

        public static List<RobloxInstallation> DetectInstalledRobloxVersions()
        {
            var roots = new[]
            {
                (Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Roblox\Versions"), "Global"),
                (@"C:\Program Files (x86)\Roblox\Versions", "Global"),
                (@"C:\Program Files\Roblox\Versions", "Global"),
                (Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Bloxstrap\Versions"), "Bloxstrap"),
                (Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Fishstrap\Versions"), "Fishstrap"),
                (Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"RobloxPCVNG\Versions"), "VNG"),
                (@"C:\Program Files (x86)\RobloxPCVNG\Versions", "VNG"),
                (@"C:\Program Files\RobloxPCVNG\Versions", "VNG")
            };

            var found = new List<RobloxInstallation>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var (root, clientType) in roots)
            {
                if (!Directory.Exists(root)) continue;
                try
                {
                    foreach (string dir in Directory.GetDirectories(root))
                    {
                        string exe = Path.Combine(dir, "RobloxPlayerBeta.exe");
                        if (File.Exists(exe) && seen.Add(exe))
                        {
                            var fi = new FileInfo(exe);
                            found.Add(new RobloxInstallation
                            {
                                ClientType = clientType,
                                VersionName = Path.GetFileName(dir),
                                ExecutablePath = fi.FullName,
                                LastWriteTime = fi.LastWriteTimeUtc
                            });
                        }
                    }
                }
                catch { }
            }

            try
            {
                string cmd = Registry.CurrentUser.OpenSubKey(@"Software\Classes\roblox-player\shell\open\command")?.GetValue("")?.ToString()
                          ?? Registry.ClassesRoot.OpenSubKey(@"roblox-player\shell\open\command")?.GetValue("")?.ToString();
                if (!string.IsNullOrEmpty(cmd))
                {
                    Match m = Regex.Match(cmd, @"""([^""]+\.exe)""");
                    if (m.Success)
                    {
                        string dir = Path.GetDirectoryName(m.Groups[1].Value) ?? "";
                        string beta = Path.Combine(dir, "RobloxPlayerBeta.exe");
                        if (File.Exists(beta) && seen.Add(beta))
                        {
                            var fi = new FileInfo(beta);
                            found.Add(new RobloxInstallation
                            {
                                ClientType = ClassifyClientType(beta),
                                VersionName = Path.GetFileName(dir),
                                ExecutablePath = fi.FullName,
                                LastWriteTime = fi.LastWriteTimeUtc
                            });
                        }
                    }
                }
            }
            catch { }

            return found.OrderByDescending(i => i.LastWriteTime).ToList();
        }

        public static List<string> ResolveAllRobloxExecutablePaths(bool includeVng = false)
        {
            return DetectInstalledRobloxVersions()
                .Where(i => includeVng || !string.Equals(i.ClientType, "VNG", StringComparison.OrdinalIgnoreCase))
                .Select(i => i.ExecutablePath)
                .ToList();
        }

        public static bool IsProtocolHandlerVngOrMissing()
        {
            try
            {
                string cmd = Registry.CurrentUser.OpenSubKey(@"Software\Classes\roblox-player\shell\open\command")?.GetValue("")?.ToString()
                          ?? Registry.ClassesRoot.OpenSubKey(@"roblox-player\shell\open\command")?.GetValue("")?.ToString();
                if (string.IsNullOrWhiteSpace(cmd))
                    return true;
                return IsVngPath(cmd);
            }
            catch
            {
                return true;
            }
        }

        public static bool ShouldUseDirectLaunch(AppSettings settings)
        {
            if (settings == null) return IsProtocolHandlerVngOrMissing();
            if (settings.DirectJoin) return true;
            string mode = string.IsNullOrWhiteSpace(settings.RobloxClientMode) ? "AutoGlobal" : settings.RobloxClientMode;
            if (!string.Equals(mode, "AutoGlobal", StringComparison.OrdinalIgnoreCase))
                return true;
            return IsProtocolHandlerVngOrMissing();
        }

        public static string ResolveRobloxExecutablePath(AppSettings settings)
        {
            string mode = settings == null || string.IsNullOrWhiteSpace(settings.RobloxClientMode)
                ? "AutoGlobal"
                : settings.RobloxClientMode.Trim();

            if (string.Equals(mode, "Custom", StringComparison.OrdinalIgnoreCase))
            {
                string custom = settings?.CustomRobloxExePath ?? string.Empty;
                return (!string.IsNullOrWhiteSpace(custom) && File.Exists(custom)) ? custom : string.Empty;
            }

            var installs = DetectInstalledRobloxVersions();
            if (string.Equals(mode, "Bloxstrap", StringComparison.OrdinalIgnoreCase))
                return installs.FirstOrDefault(i => i.ClientType == "Bloxstrap")?.ExecutablePath ?? string.Empty;
            if (string.Equals(mode, "Fishstrap", StringComparison.OrdinalIgnoreCase))
                return installs.FirstOrDefault(i => i.ClientType == "Fishstrap")?.ExecutablePath ?? string.Empty;
            if (string.Equals(mode, "Vng", StringComparison.OrdinalIgnoreCase))
                return installs.FirstOrDefault(i => i.ClientType == "VNG")?.ExecutablePath ?? string.Empty;

            // Default AutoGlobal: newest non-VNG installation (Global, Bloxstrap, or Fishstrap)
            return installs.FirstOrDefault(i => !string.Equals(i.ClientType, "VNG", StringComparison.OrdinalIgnoreCase))?.ExecutablePath ?? string.Empty;
        }

        public static string ResolveRobloxExecutablePath()
        {
            return ResolveRobloxExecutablePath(null);
        }

        public static void PatchFpsUnlocker(AppSettings settings)
        {
            if (settings == null || !settings.UnlockFps) return;
            try
            {
                string exe = ResolveRobloxExecutablePath();
                if (string.IsNullOrEmpty(exe) || !File.Exists(exe)) return;

                string csDir = Path.Combine(Path.GetDirectoryName(exe) ?? "", "ClientSettings");
                if (!Directory.Exists(csDir))
                    Directory.CreateDirectory(csDir);

                string target = Path.Combine(csDir, "ClientAppSettings.json");
                int fps = Math.Max(30, Math.Min(settings.MaxFps, 999));
                File.WriteAllText(target, "{\"DFIntTaskSchedulerTargetFps\":" + fps + "}");
            }
            catch { }
        }

        public static bool MatchesBrowserTrackerId(string commandLine, string browserTrackerId)
        {
            if (string.IsNullOrEmpty(commandLine) || string.IsNullOrEmpty(browserTrackerId))
                return false;
            return Regex.IsMatch(commandLine, @"(?:-b\s+|browsertrackerid:)" + Regex.Escape(browserTrackerId) + @"(?!\d)", RegexOptions.IgnoreCase);
        }

        public static (bool isVip, string linkCode, string accessCode, string cleanJobId) ParseJobOrVip(string jobIdOrVip)
        {
            string raw = (jobIdOrVip ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(raw))
                return (false, string.Empty, string.Empty, string.Empty);

            Match vipMatch = Regex.Match(raw, @"privateServerLinkCode=([^&\s]+)", RegexOptions.IgnoreCase);
            if (vipMatch.Success)
                return (true, Uri.UnescapeDataString(vipMatch.Groups[1].Value), string.Empty, string.Empty);

            if (raw.StartsWith("VIP:", StringComparison.OrdinalIgnoreCase))
                return (true, string.Empty, raw.Substring(4).Trim(), string.Empty);

            if (Guid.TryParse(raw, out Guid parsedGuid))
                return (false, string.Empty, string.Empty, parsedGuid.ToString("D"));

            return (false, string.Empty, string.Empty, string.Empty);
        }

        public static bool TryExtractLatestServerFromLogText(string logContent, out long placeId, out string jobId)
        {
            placeId = 0;
            jobId = string.Empty;
            if (string.IsNullOrEmpty(logContent))
                return false;

            int bestIndex = -1;
            long bestPlace = 0;
            string bestJob = string.Empty;

            foreach (Match m in Regex.Matches(logContent, @"Joining game '([0-9a-fA-F\-]{36})'\s+place\s+(\d+)", RegexOptions.IgnoreCase))
            {
                if (m.Index >= bestIndex &&
                    Guid.TryParse(m.Groups[1].Value, out Guid g) &&
                    long.TryParse(m.Groups[2].Value, out long p) && p > 0)
                {
                    bestIndex = m.Index;
                    bestPlace = p;
                    bestJob = g.ToString("D");
                }
            }

            foreach (Match m in Regex.Matches(logContent, @"""jobId""\s*:\s*""([0-9a-fA-F\-]{36})""[^{}]{0,220}?""placeId""\s*:\s*(\d+)", RegexOptions.IgnoreCase))
            {
                if (m.Index >= bestIndex &&
                    Guid.TryParse(m.Groups[1].Value, out Guid g) &&
                    long.TryParse(m.Groups[2].Value, out long p) && p > 0)
                {
                    bestIndex = m.Index;
                    bestPlace = p;
                    bestJob = g.ToString("D");
                }
            }

            foreach (Match m in Regex.Matches(logContent, @"""placeId""\s*:\s*(\d+)[^{}]{0,220}?""jobId""\s*:\s*""([0-9a-fA-F\-]{36})""", RegexOptions.IgnoreCase))
            {
                if (m.Index >= bestIndex &&
                    long.TryParse(m.Groups[1].Value, out long p) && p > 0 &&
                    Guid.TryParse(m.Groups[2].Value, out Guid g))
                {
                    bestIndex = m.Index;
                    bestPlace = p;
                    bestJob = g.ToString("D");
                }
            }

            if (bestIndex < 0 || bestPlace <= 0 || string.IsNullOrEmpty(bestJob))
                return false;

            string tail = logContent.Substring(bestIndex);
            if (tail.IndexOf("Connection lost", StringComparison.OrdinalIgnoreCase) >= 0 ||
                tail.IndexOf("Disconnected", StringComparison.OrdinalIgnoreCase) >= 0 ||
                tail.IndexOf("Sending disconnect", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return false;
            }

            placeId = bestPlace;
            jobId = bestJob;
            return true;
        }

        public static (bool ok, long placeId, string jobId) TryResolveServerFromLocalLogs(Account targetAccount, int knownPid = 0)
        {
            try
            {
                string logDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    @"Roblox\logs");
                if (!Directory.Exists(logDir))
                    return (false, 0, string.Empty);

                var procs = Process.GetProcessesByName("RobloxPlayerBeta");
                int activeCount = procs.Length;
                int targetPid = knownPid;
                DateTime targetStartUtc = DateTime.MinValue;

                try
                {
                    foreach (Process p in procs)
                    {
                        try
                        {
                            if (targetPid == 0 && targetAccount != null && !string.IsNullOrEmpty(targetAccount.BrowserTrackerId))
                            {
                                string cmd = GetCommandLineSafe(p.Id);
                                if (MatchesBrowserTrackerId(cmd, targetAccount.BrowserTrackerId))
                                    targetPid = p.Id;
                            }
                            if ((targetPid > 0 && p.Id == targetPid) || (targetPid == 0 && activeCount == 1))
                            {
                                targetStartUtc = p.StartTime.ToUniversalTime();
                            }
                        }
                        catch { }
                    }
                }
                finally
                {
                    foreach (Process p in procs) p.Dispose();
                }

                var logFiles = Directory.GetFiles(logDir, "*_Player_*_last.log")
                    .Where(f => f.IndexOf("CrashHandler", StringComparison.OrdinalIgnoreCase) < 0)
                    .Select(f => new FileInfo(f))
                    .OrderByDescending(fi => fi.LastWriteTimeUtc)
                    .Take(12)
                    .ToList();

                foreach (var fi in logFiles)
                {
                    string text;
                    try
                    {
                        using var fs = new FileStream(fi.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                        using var sr = new StreamReader(fs);
                        text = sr.ReadToEnd();
                    }
                    catch { continue; }

                    bool owned = false;
                    if (targetAccount != null && !string.IsNullOrEmpty(targetAccount.BrowserTrackerId) &&
                        text.IndexOf(targetAccount.BrowserTrackerId, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        owned = true;
                    }
                    else if (targetAccount != null && targetAccount.UserId > 0 &&
                        (text.IndexOf("\"UserId\":" + targetAccount.UserId, StringComparison.OrdinalIgnoreCase) >= 0 ||
                         text.IndexOf("userid=" + targetAccount.UserId, StringComparison.OrdinalIgnoreCase) >= 0 ||
                         text.IndexOf("user_" + targetAccount.UserId, StringComparison.OrdinalIgnoreCase) >= 0))
                    {
                        owned = true;
                    }
                    else if (activeCount == 1 && targetStartUtc != DateTime.MinValue)
                    {
                        double diffSec = (fi.CreationTimeUtc - targetStartUtc).TotalSeconds;
                        if (diffSec >= -15.0 && diffSec <= 30.0)
                            owned = true;
                    }

                    if (!owned) continue;

                    if (TryExtractLatestServerFromLogText(text, out long pId, out string jId))
                        return (true, pId, jId);
                }
            }
            catch { }

            return (false, 0, string.Empty);
        }

        public static async Task CloseExistingAccountTabAsync(string browserTrackerId)
        {
            if (string.IsNullOrEmpty(browserTrackerId)) return;

            await Task.Run(async () =>
            {
                foreach (Process proc in Process.GetProcessesByName("RobloxPlayerBeta"))
                {
                    try
                    {
                        string cmd = GetCommandLineSafe(proc.Id);
                        if (MatchesBrowserTrackerId(cmd, browserTrackerId))
                        {
                            proc.CloseMainWindow();
                            await Task.Delay(250);
                            if (!proc.HasExited)
                                proc.Kill();
                        }
                    }
                    catch { }
                    finally { proc.Dispose(); }
                }
            });
        }

        private static string GetCommandLineSafe(int pid)
        {
            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT CommandLine FROM Win32_Process WHERE ProcessId = " + pid);
                using var results = searcher.Get();
                return results.Cast<ManagementBaseObject>().FirstOrDefault()?["CommandLine"]?.ToString() ?? string.Empty;
            }
            catch { return string.Empty; }
        }

        public static async Task<(bool ok, string message)> LaunchAccountAsync(
            Account account,
            AppSettings settings,
            long placeId,
            string jobIdOrVip,
            bool followUser,
            CancellationToken token = default)
        {
            if (account == null)
                return (false, L.T("launch.no_account"));

            string trackerId = account.EnsureBrowserTrackerId();
            GameOptimizerService.ApplyClientOptimizations(settings);

            var (isVip, linkCode, accessCode, jobId) = followUser
                ? (false, string.Empty, string.Empty, string.Empty)
                : ParseJobOrVip(jobIdOrVip);

            if (!followUser && !isVip && string.IsNullOrEmpty(jobId) && settings.ShuffleServer)
            {
                jobId = await RobloxApiService.GetRandomServerJobIdAsync(placeId);
            }

            var (ticketOk, ticket, ticketErr) = await RobloxApiService.GetCsrfAndAuthTicketAsync(account.SecurityToken, followUser ? 0 : placeId);
            if (!ticketOk)
                return (false, $"[{account.Username}] {ticketErr}");

            if (settings.AutoCloseSameAccount)
                await CloseExistingAccountTabAsync(trackerId);

            await MultiInstanceService.PrepareForLaunchAsync(token);
            HashSet<int> beforePids = MultiInstanceService.SnapshotRobloxPids();

            long launchTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            string placeLauncherUrl;
            if (isVip)
            {
                placeLauncherUrl = $"https://assetgame.roblox.com/game/PlaceLauncher.ashx?request=RequestPrivateGame&placeId={placeId}&accessCode={Uri.EscapeDataString(accessCode ?? string.Empty)}&linkCode={Uri.EscapeDataString(linkCode ?? string.Empty)}";
            }
            else if (followUser)
            {
                placeLauncherUrl = $"https://assetgame.roblox.com/game/PlaceLauncher.ashx?request=RequestFollowUser&browserTrackerId={trackerId}&userId={placeId}&isPlayTogetherGame=false";
            }
            else
            {
                string reqType = string.IsNullOrEmpty(jobId) ? "RequestGame" : "RequestGameJob";
                string gameParam = string.IsNullOrEmpty(jobId) ? string.Empty : "&gameId=" + jobId;
                placeLauncherUrl = $"https://assetgame.roblox.com/game/PlaceLauncher.ashx?request={reqType}&browserTrackerId={trackerId}&placeId={placeId}{gameParam}&isPlayTogetherGame=false";
            }

            try
            {
                string uri = $"roblox-player:1+launchmode:play+gameinfo:{ticket}+launchtime:{launchTime}+placelauncherurl:{HttpUtility.UrlEncode(placeLauncherUrl)}+browsertrackerid:{trackerId}+robloxLocale:en_us+gameLocale:en_us+channel:+LaunchExp:InApp";

                if (ShouldUseDirectLaunch(settings))
                {
                    string exe = ResolveRobloxExecutablePath(settings);
                    if (string.IsNullOrEmpty(exe) || !File.Exists(exe))
                    {
                        string mode = settings == null || string.IsNullOrWhiteSpace(settings.RobloxClientMode)
                            ? "AutoGlobal"
                            : settings.RobloxClientMode.Trim();
                        return (false, string.Equals(mode, "AutoGlobal", StringComparison.OrdinalIgnoreCase)
                            ? L.T("launch.global_exe_not_found")
                            : L.T("launch.selected_version_not_found"));
                    }

                    string args = (settings != null && settings.DirectJoin)
                        ? $"--app -t {ticket} -j \"{placeLauncherUrl}\" -b {trackerId} --launchtime={launchTime} --rloc en_us --gloc en_us"
                        : uri;

                    var psi = new ProcessStartInfo(exe)
                    {
                        UseShellExecute = false,
                        WorkingDirectory = Path.GetDirectoryName(exe),
                        Arguments = args
                    };
                    await Task.Run(() => { using Process p = Process.Start(psi); }, token);
                }
                else
                {
                    var psi = new ProcessStartInfo(uri) { UseShellExecute = true };
                    await Task.Run(() => { using Process p = Process.Start(psi); }, token);
                }

                account.LastUsed = DateTime.Now;
                AfkAutomationService.RegisterLaunchedSession(account, placeId, jobIdOrVip, followUser);
                _ = Task.Run(async () =>
                {
                    await MultiInstanceService.WaitForNewInstanceAndUnlockAsync(beforePids, 18, token);
                    if (settings != null)
                    {
                        if (settings.EnableMaxAlts)
                            GameOptimizerService.ApplyMaxAltsTick(settings);
                        else if (!string.Equals(settings.CpuPriorityMode, "Normal", StringComparison.OrdinalIgnoreCase))
                            GameOptimizerService.ApplyCpuPriorityToRunningTabs(settings.CpuPriorityMode);

                        if (settings.RenameWindowsToAccount)
                            AfkAutomationService.RefreshWindowTitlesNow(settings);
                    }
                });
                return (true, "OK");
            }
            catch (Exception ex)
            {
                return (false, L.F("launch.err_fmt", ex.Message));
            }
        }

        public static async Task<(bool ok, string message)> OpenAccountInRobloxAppAsync(
            Account account,
            AppSettings settings,
            Action onCookieRefreshed = null)
        {
            if (account == null)
                return (false, L.T("launch.no_account"));

            string trackerId = account.EnsureBrowserTrackerId();
            var (ticketOk, ticket, ticketErr) = await RobloxApiService.GetCsrfAndAuthTicketAsync(account.SecurityToken);
            if (!ticketOk)
                return (false, $"[{account.Username}] {ticketErr}");

            if (settings != null && settings.AutoCloseSameAccount)
                await CloseExistingAccountTabAsync(trackerId);

            MultiInstanceService.PauseCookiesLock();
            try
            {
                await MultiInstanceService.PrepareForLaunchAsync();
                HashSet<int> beforePids = MultiInstanceService.SnapshotRobloxPids();
                long launchTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                string appUri = $"roblox-player:1+launchmode:app+gameinfo:{ticket}+launchtime:{launchTime}+browsertrackerid:{trackerId}+robloxLocale:en_us+gameLocale:en_us+channel:+LaunchExp:InApp";

                if (ShouldUseDirectLaunch(settings))
                {
                    string exe = ResolveRobloxExecutablePath(settings);
                    if (string.IsNullOrEmpty(exe) || !File.Exists(exe))
                    {
                        MultiInstanceService.ResumeCookiesLock();
                        return (false, L.T("launch.global_exe_not_found"));
                    }

                    var psi = new ProcessStartInfo(exe)
                    {
                        UseShellExecute = false,
                        WorkingDirectory = Path.GetDirectoryName(exe),
                        Arguments = appUri
                    };
                    await Task.Run(() => { using Process p = Process.Start(psi); });
                }
                else
                {
                    var psi = new ProcessStartInfo(appUri) { UseShellExecute = true };
                    await Task.Run(() => { using Process p = Process.Start(psi); });
                }

                account.LastUsed = DateTime.Now;
                _ = Task.Run(async () =>
                {
                    try
                    {
                        int watchedPid = 0;
                        DateTime findDeadline = DateTime.UtcNow.AddSeconds(30);
                        while (DateTime.UtcNow < findDeadline && watchedPid == 0)
                        {
                            await Task.Delay(500);
                            foreach (Process p in Process.GetProcessesByName("RobloxPlayerBeta"))
                            {
                                try
                                {
                                    if (watchedPid == 0 && !beforePids.Contains(p.Id))
                                    {
                                        watchedPid = p.Id;
                                    }
                                    else if (watchedPid == 0 && MatchesBrowserTrackerId(GetCommandLineSafe(p.Id), trackerId))
                                    {
                                        watchedPid = p.Id;
                                    }
                                }
                                catch { }
                                finally { p.Dispose(); }
                            }
                        }

                        if (watchedPid > 0)
                        {
                            DateTime waitDeadline = DateTime.UtcNow.AddMinutes(15);
                            while (DateTime.UtcNow < waitDeadline)
                            {
                                bool stillAlive = false;
                                try
                                {
                                    using Process p = Process.GetProcessById(watchedPid);
                                    stillAlive = !p.HasExited && string.Equals(p.ProcessName, "RobloxPlayerBeta", StringComparison.OrdinalIgnoreCase);
                                }
                                catch { stillAlive = false; }

                                if (!stillAlive) break;
                                await Task.Delay(1500);
                            }
                        }

                        var tokens = RobloxAppImporterService.ReadTokensFromRobloxCookiesFile();
                        foreach (string tok in tokens)
                        {
                            if (string.IsNullOrEmpty(tok) || string.Equals(tok, account.SecurityToken, StringComparison.Ordinal))
                                continue;
                            var (ok, uid, _, _, _) = await RobloxApiService.ValidateCookieAsync(tok);
                            if (ok && uid == account.UserId)
                            {
                                account.SecurityToken = tok;
                                onCookieRefreshed?.Invoke();
                                break;
                            }
                        }
                    }
                    catch { }
                    finally
                    {
                        MultiInstanceService.ResumeCookiesLock();
                    }
                });

                return (true, "OK");
            }
            catch (Exception ex)
            {
                MultiInstanceService.ResumeCookiesLock();
                return (false, L.F("launch.err_fmt", ex.Message));
            }
        }
    }
}

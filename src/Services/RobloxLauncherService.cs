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
    public static class RobloxLauncherService
    {
        private static bool IsVngPath(string path)
        {
            return !string.IsNullOrEmpty(path) &&
                   path.IndexOf("RobloxPCVNG", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static List<string> ResolveAllRobloxExecutablePaths(bool includeVng = false)
        {
            var roots = new List<string>
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Roblox\Versions"),
                @"C:\Program Files (x86)\Roblox\Versions",
                @"C:\Program Files\Roblox\Versions",
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Bloxstrap\Versions"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Fishstrap\Versions")
            };

            if (includeVng)
            {
                roots.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"RobloxPCVNG\Versions"));
                roots.Add(@"C:\Program Files (x86)\RobloxPCVNG\Versions");
                roots.Add(@"C:\Program Files\RobloxPCVNG\Versions");
            }

            var found = new List<FileInfo>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (string root in roots)
            {
                if (!Directory.Exists(root)) continue;
                try
                {
                    foreach (string dir in Directory.GetDirectories(root))
                    {
                        string exe = Path.Combine(dir, "RobloxPlayerBeta.exe");
                        if (File.Exists(exe) && seen.Add(exe))
                            found.Add(new FileInfo(exe));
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
                        string beta = Path.Combine(Path.GetDirectoryName(m.Groups[1].Value) ?? "", "RobloxPlayerBeta.exe");
                        if (File.Exists(beta) && (includeVng || !IsVngPath(beta)) && seen.Add(beta))
                            found.Add(new FileInfo(beta));
                    }
                }
            }
            catch { }

            return found
                .OrderByDescending(f => f.LastWriteTimeUtc)
                .Select(f => f.FullName)
                .ToList();
        }

        public static string ResolveRobloxExecutablePath()
        {
            return ResolveAllRobloxExecutablePaths(includeVng: false).FirstOrDefault() ?? string.Empty;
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

            return (false, string.Empty, string.Empty, raw);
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

            var (ticketOk, ticket, ticketErr) = await RobloxApiService.GetCsrfAndAuthTicketAsync(account.SecurityToken);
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
                placeLauncherUrl = $"https://assetgame.roblox.com/game/PlaceLauncher.ashx?request=RequestPrivateGame&placeId={placeId}";
                if (!string.IsNullOrEmpty(linkCode))
                    placeLauncherUrl += "&linkCode=" + Uri.EscapeDataString(linkCode);
                if (!string.IsNullOrEmpty(accessCode))
                    placeLauncherUrl += "&accessCode=" + Uri.EscapeDataString(accessCode);
            }
            else if (followUser)
            {
                placeLauncherUrl = $"https://assetgame.roblox.com/game/PlaceLauncher.ashx?request=RequestFollowUser&userId={placeId}";
            }
            else
            {
                string reqType = string.IsNullOrEmpty(jobId) ? "RequestGame" : "RequestGameJob";
                string gameParam = string.IsNullOrEmpty(jobId) ? string.Empty : "&gameId=" + jobId;
                placeLauncherUrl = $"https://assetgame.roblox.com/game/PlaceLauncher.ashx?request={reqType}&browserTrackerId={trackerId}&placeId={placeId}{gameParam}&isPlayTogetherGame=false";
            }

            try
            {
                if (settings.DirectJoin)
                {
                    string exe = ResolveRobloxExecutablePath();
                    if (string.IsNullOrEmpty(exe) || !File.Exists(exe))
                        return (false, L.T("launch.exe_not_found"));

                    var psi = new ProcessStartInfo(exe)
                    {
                        UseShellExecute = false,
                        WorkingDirectory = Path.GetDirectoryName(exe),
                        Arguments = $"--app -t {ticket} -j \"{placeLauncherUrl}\" -b {trackerId} --launchtime={launchTime} --rloc en_us --gloc en_us"
                    };
                    Process.Start(psi);
                }
                else
                {
                    string uri = $"roblox-player:1+launchmode:play+gameinfo:{ticket}+launchtime:{launchTime}+placelauncherurl:{HttpUtility.UrlEncode(placeLauncherUrl)}+browsertrackerid:{trackerId}+robloxLocale:en_us+gameLocale:en_us+channel:+LaunchExp:InApp";
                    var psi = new ProcessStartInfo(uri) { UseShellExecute = true };
                    using Process p = Process.Start(psi);
                    if (p != null)
                        await Task.Run(() => { try { p.WaitForExit(15000); } catch { } }, token);
                }

                account.LastUsed = DateTime.Now;
                _ = Task.Run(async () =>
                {
                    await MultiInstanceService.WaitForNewInstanceAndUnlockAsync(beforePids, 18, token);
                    if (settings != null && !string.Equals(settings.CpuPriorityMode, "Normal", StringComparison.OrdinalIgnoreCase))
                        GameOptimizerService.ApplyCpuPriorityToRunningTabs(settings.CpuPriorityMode);
                });
                return (true, "OK");
            }
            catch (Exception ex)
            {
                return (false, L.F("launch.err_fmt", ex.Message));
            }
        }
    }
}

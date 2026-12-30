using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Reflection;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace RobloxAccountManager.Services
{
    public class UpdateCheckResult
    {
        public bool Success { get; set; }
        public bool IsUpdateAvailable { get; set; }
        public string CurrentVersion { get; set; } = string.Empty;
        public string LatestVersion { get; set; } = string.Empty;
        public string ReleaseUrl { get; set; } = UpdateCheckerService.ReleasesPageUrl;
        public string ErrorMessage { get; set; } = string.Empty;
    }

    public static class UpdateCheckerService
    {
        public const string LatestReleaseApiUrl = "https://api.github.com/repos/taipham61/Roblox-Multi-Tab/releases/latest";
        public const string ReleasesPageUrl = "https://github.com/taipham61/Roblox-Multi-Tab/releases/latest";

        private static readonly HttpClient Http = CreateHttpClient();

        private static HttpClient CreateHttpClient()
        {
            var client = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(10)
            };
            try
            {
                client.DefaultRequestHeaders.UserAgent.ParseAdd("Roblox-Multi-Tab/1.1.0");
                client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
            }
            catch { }
            return client;
        }

        public static string GetCurrentVersionString()
        {
            try
            {
                Version v = Assembly.GetExecutingAssembly().GetName().Version;
                if (v != null)
                    return $"{v.Major}.{v.Minor}.{v.Build}";
            }
            catch { }
            return "1.1.0";
        }

        public static bool IsNewerVersion(string latestTag, string currentVersion)
        {
            if (string.IsNullOrWhiteSpace(latestTag))
                return false;

            int[] latestParts = ParseVersionParts(latestTag);
            int[] currentParts = ParseVersionParts(currentVersion);

            for (int i = 0; i < 4; i++)
            {
                if (latestParts[i] > currentParts[i]) return true;
                if (latestParts[i] < currentParts[i]) return false;
            }
            return false;
        }

        private static int[] ParseVersionParts(string versionText)
        {
            int[] result = new int[4];
            string clean = (versionText ?? string.Empty).Trim().TrimStart('v', 'V');
            if (clean.Length == 0) return result;

            int dashIdx = clean.IndexOf('-');
            if (dashIdx >= 0) clean = clean.Substring(0, dashIdx);

            string[] segments = clean.Split('.');
            for (int i = 0; i < segments.Length && i < 4; i++)
            {
                string digits = string.Empty;
                foreach (char c in segments[i])
                {
                    if (c >= '0' && c <= '9') digits += c;
                    else break;
                }
                if (int.TryParse(digits, out int n) && n > 0)
                    result[i] = n;
            }
            return result;
        }

        public static async Task<UpdateCheckResult> CheckForUpdateAsync()
        {
            string current = GetCurrentVersionString();
            var outcome = new UpdateCheckResult
            {
                CurrentVersion = current,
                ReleaseUrl = ReleasesPageUrl
            };

            try
            {
                string json = await Http.GetStringAsync(LatestReleaseApiUrl);
                var serializer = new JavaScriptSerializer();
                var data = serializer.Deserialize<Dictionary<string, object>>(json);
                if (data == null)
                {
                    outcome.ErrorMessage = "Empty response from GitHub.";
                    return outcome;
                }

                string tag = data.TryGetValue("tag_name", out object tagObj) && tagObj != null
                    ? tagObj.ToString().Trim()
                    : string.Empty;
                string htmlUrl = data.TryGetValue("html_url", out object urlObj) && urlObj != null
                    ? urlObj.ToString().Trim()
                    : string.Empty;

                if (!string.IsNullOrEmpty(htmlUrl) &&
                    htmlUrl.StartsWith("https://github.com/", StringComparison.OrdinalIgnoreCase))
                {
                    outcome.ReleaseUrl = htmlUrl;
                }

                outcome.LatestVersion = tag.TrimStart('v', 'V').Trim();
                outcome.Success = true;
                outcome.IsUpdateAvailable = IsNewerVersion(tag, current);
                return outcome;
            }
            catch (Exception ex)
            {
                outcome.Success = false;
                outcome.ErrorMessage = ex.GetBaseException().Message;
                return outcome;
            }
        }
    }
}

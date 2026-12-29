using RobloxAccountManager.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace RobloxAccountManager.Services
{
    public static class RobloxApiService
    {
        private static readonly HttpClient Http = CreateHttpClient();
        private static readonly Random Rng = new Random();

        private static HttpClient CreateHttpClient()
        {
            var handler = new HttpClientHandler
            {
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
                UseCookies = false
            };
            var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(15) };
            client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/130.0.0.0 Safari/537.36");
            return client;
        }

        public static string ExtractRobloSecurityToken(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return string.Empty;

            Match warningMatch = Regex.Match(raw, @"(_\|WARNING:-DO-NOT-SHARE-THIS\.[^;\s""'<>]+)");
            if (warningMatch.Success)
                return warningMatch.Groups[1].Value.Trim();

            Match cookieMatch = Regex.Match(raw, @"\.ROBLOSECURITY[\t=\s:]+([^;\s""'<>]+)");
            if (cookieMatch.Success)
                return cookieMatch.Groups[1].Value.Trim();

            return raw.Trim().Trim('"', '\'', ';');
        }

        public static List<string> ExtractAllTokensFromText(string text)
        {
            var tokens = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            if (string.IsNullOrWhiteSpace(text)) return tokens;

            var matches = Regex.Matches(text, @"(_\|WARNING:-DO-NOT-SHARE-THIS\.[^;\s""'<>]+)");
            if (matches.Count > 0)
            {
                foreach (Match m in matches)
                {
                    string tok = m.Groups[1].Value.Trim();
                    if (!string.IsNullOrEmpty(tok) && seen.Add(tok))
                        tokens.Add(tok);
                }
                return tokens;
            }

            foreach (string line in text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string tok = ExtractRobloSecurityToken(line);
                if (!string.IsNullOrEmpty(tok) && seen.Add(tok))
                    tokens.Add(tok);
            }
            return tokens;
        }

        public static async Task<(bool ok, long userId, string username, string displayName, string error)> ValidateCookieAsync(string rawCookie)
        {
            string token = ExtractRobloSecurityToken(rawCookie);
            if (string.IsNullOrEmpty(token))
                return (false, 0, string.Empty, string.Empty, L.T("api.empty_cookie"));

            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, "https://users.roblox.com/v1/users/authenticated");
                req.Headers.TryAddWithoutValidation("Cookie", ".ROBLOSECURITY=" + token);

                using var resp = await Http.SendAsync(req);
                string body = await resp.Content.ReadAsStringAsync();

                if (resp.StatusCode == HttpStatusCode.OK)
                {
                    var dict = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(body);
                    long id = dict != null && dict.ContainsKey("id") ? Convert.ToInt64(dict["id"]) : 0;
                    string name = dict != null && dict.ContainsKey("name") ? Convert.ToString(dict["name"]) : string.Empty;
                    string display = dict != null && dict.ContainsKey("displayName") ? Convert.ToString(dict["displayName"]) : name;
                    if (id > 0 && !string.IsNullOrEmpty(name))
                        return (true, id, name, display, string.Empty);
                }

                return (false, 0, string.Empty, string.Empty, L.F("api.cookie_invalid_fmt", (int)resp.StatusCode));
            }
            catch (Exception ex)
            {
                return (false, 0, string.Empty, string.Empty, L.F("api.conn_err_fmt", ex.Message));
            }
        }

        public static async Task<(bool ok, string ticket, string error)> GetCsrfAndAuthTicketAsync(string cookie)
        {
            string token = ExtractRobloSecurityToken(cookie);
            if (string.IsNullOrEmpty(token))
                return (false, string.Empty, L.T("api.empty_cookie"));

            const string referer = "https://www.roblox.com/games/4924922222/Brookhaven-RP";
            try
            {
                string csrf = string.Empty;
                using (var req1 = new HttpRequestMessage(HttpMethod.Post, "https://auth.roblox.com/v1/authentication-ticket/"))
                {
                    req1.Headers.TryAddWithoutValidation("Cookie", ".ROBLOSECURITY=" + token);
                    req1.Headers.TryAddWithoutValidation("Referer", referer);
                    req1.Content = new StringContent("{}", Encoding.UTF8, "application/json");
                    using var resp1 = await Http.SendAsync(req1);

                    if (resp1.Headers.TryGetValues("x-csrf-token", out var vals))
                        csrf = vals.FirstOrDefault() ?? string.Empty;

                    if (string.IsNullOrEmpty(csrf))
                        return (false, string.Empty, L.F("api.no_csrf_fmt", (int)resp1.StatusCode));
                }

                using (var req2 = new HttpRequestMessage(HttpMethod.Post, "https://auth.roblox.com/v1/authentication-ticket/"))
                {
                    req2.Headers.TryAddWithoutValidation("Cookie", ".ROBLOSECURITY=" + token);
                    req2.Headers.TryAddWithoutValidation("Referer", referer);
                    req2.Headers.TryAddWithoutValidation("X-CSRF-TOKEN", csrf);
                    req2.Content = new StringContent("{}", Encoding.UTF8, "application/json");
                    using var resp2 = await Http.SendAsync(req2);

                    if (resp2.Headers.TryGetValues("rbx-authentication-ticket", out var ticketVals))
                    {
                        string ticket = ticketVals.FirstOrDefault() ?? string.Empty;
                        if (!string.IsNullOrEmpty(ticket))
                            return (true, ticket, string.Empty);
                    }

                    return (false, string.Empty, L.F("api.no_ticket_fmt", (int)resp2.StatusCode));
                }
            }
            catch (Exception ex)
            {
                return (false, string.Empty, L.F("api.auth_conn_err_fmt", ex.Message));
            }
        }

        public static async Task<long> GetRobuxAsync(string cookie, long userId)
        {
            if (userId <= 0 || string.IsNullOrEmpty(cookie)) return 0;
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, $"https://economy.roblox.com/v1/users/{userId}/currency");
                req.Headers.TryAddWithoutValidation("Cookie", ".ROBLOSECURITY=" + ExtractRobloSecurityToken(cookie));
                using var resp = await Http.SendAsync(req);
                if (resp.StatusCode != HttpStatusCode.OK) return 0;

                string body = await resp.Content.ReadAsStringAsync();
                var dict = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(body);
                return dict != null && dict.ContainsKey("robux") ? Convert.ToInt64(dict["robux"]) : 0;
            }
            catch { return 0; }
        }

        public static async Task<(bool ok, long userId, string error)> GetUserIdByUsernameAsync(string username)
        {
            if (string.IsNullOrWhiteSpace(username))
                return (false, 0, L.T("api.empty_username"));

            if (long.TryParse(username.Trim(), out long numericId) && numericId > 0)
                return (true, numericId, string.Empty);

            try
            {
                var serializer = new JavaScriptSerializer();
                string payload = serializer.Serialize(new { usernames = new[] { username.Trim() }, excludeBannedUsers = false });
                using var req = new HttpRequestMessage(HttpMethod.Post, "https://users.roblox.com/v1/usernames/users")
                {
                    Content = new StringContent(payload, Encoding.UTF8, "application/json")
                };
                using var resp = await Http.SendAsync(req);
                if (!resp.IsSuccessStatusCode)
                    return (false, 0, $"HTTP {(int)resp.StatusCode}");

                string body = await resp.Content.ReadAsStringAsync();
                var root = serializer.Deserialize<Dictionary<string, object>>(body);
                if (root != null && root.ContainsKey("data") && root["data"] is System.Collections.ArrayList arr && arr.Count > 0)
                {
                    var item = arr[0] as Dictionary<string, object>;
                    if (item != null && item.ContainsKey("id"))
                        return (true, Convert.ToInt64(item["id"]), string.Empty);
                }

                return (false, 0, L.T("api.player_not_found"));
            }
            catch (Exception ex)
            {
                return (false, 0, ex.Message);
            }
        }

        public static async Task<string> GetPlaceNameAsync(long placeId)
        {
            if (placeId <= 0) return string.Empty;
            try
            {
                using var uResp = await Http.GetAsync($"https://apis.roblox.com/universes/v1/places/{placeId}/universe");
                if (!uResp.IsSuccessStatusCode) return string.Empty;

                var serializer = new JavaScriptSerializer();
                var uDict = serializer.Deserialize<Dictionary<string, object>>(await uResp.Content.ReadAsStringAsync());
                long universeId = uDict != null && uDict.ContainsKey("universeId") && uDict["universeId"] != null
                    ? Convert.ToInt64(uDict["universeId"])
                    : 0;
                if (universeId <= 0) return string.Empty;

                using var gResp = await Http.GetAsync($"https://games.roblox.com/v1/games?universeIds={universeId}");
                if (!gResp.IsSuccessStatusCode) return string.Empty;

                var gRoot = serializer.Deserialize<Dictionary<string, object>>(await gResp.Content.ReadAsStringAsync());
                if (gRoot != null && gRoot.ContainsKey("data") && gRoot["data"] is System.Collections.ArrayList arr && arr.Count > 0)
                {
                    var item = arr[0] as Dictionary<string, object>;
                    if (item != null && item.ContainsKey("name"))
                        return Convert.ToString(item["name"]);
                }
            }
            catch { }
            return string.Empty;
        }

        public static async Task<(List<ServerInfo> servers, string nextCursor, string error)> GetPublicServersAsync(
            long placeId, string cursor = "", int limit = 100, bool sortAsc = false)
        {
            var list = new List<ServerInfo>();
            if (placeId <= 0) return (list, string.Empty, L.T("api.invalid_place_id"));

            try
            {
                string sortOrder = sortAsc ? "Asc" : "Desc";
                string url = $"https://games.roblox.com/v1/games/{placeId}/servers/Public?sortOrder={sortOrder}&limit={limit}";
                if (!string.IsNullOrEmpty(cursor))
                    url += "&cursor=" + Uri.EscapeDataString(cursor);

                using var resp = await Http.GetAsync(url);
                if (!resp.IsSuccessStatusCode)
                    return (list, string.Empty, L.F("api.servers_load_fail_fmt", (int)resp.StatusCode));

                var serializer = new JavaScriptSerializer();
                var root = serializer.Deserialize<Dictionary<string, object>>(await resp.Content.ReadAsStringAsync());
                string next = root != null && root.ContainsKey("nextPageCursor") && root["nextPageCursor"] != null
                    ? Convert.ToString(root["nextPageCursor"])
                    : string.Empty;

                if (root != null && root.ContainsKey("data") && root["data"] is System.Collections.ArrayList arr)
                {
                    foreach (object obj in arr)
                    {
                        if (obj is Dictionary<string, object> d)
                        {
                            list.Add(new ServerInfo
                            {
                                Id = d.ContainsKey("id") ? Convert.ToString(d["id"]) : string.Empty,
                                Playing = d.ContainsKey("playing") && d["playing"] != null ? Convert.ToInt32(d["playing"]) : 0,
                                MaxPlayers = d.ContainsKey("maxPlayers") && d["maxPlayers"] != null ? Convert.ToInt32(d["maxPlayers"]) : 0,
                                Ping = d.ContainsKey("ping") && d["ping"] != null ? Convert.ToInt32(d["ping"]) : 0,
                                Fps = d.ContainsKey("fps") && d["fps"] != null ? Convert.ToDouble(d["fps"]) : 0
                            });
                        }
                    }
                }

                return (list, next, string.Empty);
            }
            catch (Exception ex)
            {
                return (list, string.Empty, L.F("api.conn_err_fmt", ex.Message));
            }
        }

        public static async Task<string> GetRandomServerJobIdAsync(long placeId)
        {
            var (servers, _, _) = await GetPublicServersAsync(placeId, "", 100, true);
            var available = servers.Where(s => s.Playing > 0 && s.Playing < s.MaxPlayers && !string.IsNullOrEmpty(s.Id)).ToList();
            if (available.Count == 0) return string.Empty;
            lock (Rng)
                return available[Rng.Next(available.Count)].Id;
        }

        public static async Task UpdatePresencesAsync(List<Account> accounts)
        {
            if (accounts == null || accounts.Count == 0) return;
            long[] ids = accounts.Where(a => a.UserId > 0).Select(a => a.UserId).Distinct().ToArray();
            if (ids.Length == 0) return;

            try
            {
                var serializer = new JavaScriptSerializer();
                string payload = serializer.Serialize(new { userIds = ids });
                using var req = new HttpRequestMessage(HttpMethod.Post, "https://presence.roblox.com/v1/presence/users")
                {
                    Content = new StringContent(payload, Encoding.UTF8, "application/json")
                };
                using var resp = await Http.SendAsync(req);
                if (!resp.IsSuccessStatusCode) return;

                var root = serializer.Deserialize<Dictionary<string, object>>(await resp.Content.ReadAsStringAsync());
                if (root == null || !root.ContainsKey("userPresences") || !(root["userPresences"] is System.Collections.ArrayList arr))
                    return;

                foreach (object obj in arr)
                {
                    if (!(obj is Dictionary<string, object> d)) continue;
                    long uid = d.ContainsKey("userId") ? Convert.ToInt64(d["userId"]) : 0;
                    int type = d.ContainsKey("userPresenceType") ? Convert.ToInt32(d["userPresenceType"]) : 0;
                    string loc = d.ContainsKey("lastLocation") ? Convert.ToString(d["lastLocation"]) : string.Empty;

                    foreach (var acc in accounts.Where(a => a.UserId == uid))
                    {
                        acc.PresenceType = type;
                        acc.LastLocation = loc;
                        acc.PresenceText = L.PresenceName(type);
                    }
                }
            }
            catch { }
        }

        public static async Task<bool> IsRobloxWebReachableAsync(int timeoutMs = 2000)
        {
            try
            {
                var dnsTask = Dns.GetHostAddressesAsync("www.roblox.com");
                var done = await Task.WhenAny(dnsTask, Task.Delay(timeoutMs));
                if (done != dnsTask) return false;
                var ips = await dnsTask;
                if (ips == null || ips.Length == 0) return false;

                using var cts = new System.Threading.CancellationTokenSource(timeoutMs);
                using var client = new HttpClient { Timeout = TimeSpan.FromMilliseconds(timeoutMs) };
                using var req = new HttpRequestMessage(HttpMethod.Get, "https://www.roblox.com/login");
                using var resp = await client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, cts.Token);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}

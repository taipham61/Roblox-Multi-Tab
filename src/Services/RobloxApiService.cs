using RobloxAccountManager.Models;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace RobloxAccountManager.Services
{
    public static class RobloxApiService
    {
        private static readonly HttpClient Http = CreateHttpClient();
        private static readonly Random Rng = new Random();
        private static readonly ConcurrentDictionary<string, string> CsrfCache = new ConcurrentDictionary<string, string>(StringComparer.Ordinal);
        private static readonly SemaphoreSlim TicketGate = new SemaphoreSlim(1, 1);
        private static DateTime _nextTicketUtc = DateTime.MinValue;

        private static HttpClient CreateHttpClient()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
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

        public static async Task<(bool ok, string ticket, string error)> GetCsrfAndAuthTicketAsync(string cookie, long placeId = 0)
        {
            string token = ExtractRobloSecurityToken(cookie);
            if (string.IsNullOrEmpty(token))
                return (false, string.Empty, L.T("api.empty_cookie"));

            const string referer = "https://www.roblox.com/games/4924922222/Brookhaven-RP";

            await TicketGate.WaitAsync();
            try
            {
                DateTime now = DateTime.UtcNow;
                if (_nextTicketUtc > now)
                    await Task.Delay(_nextTicketUtc - now);

                bool retried429 = false;
                while (true)
                {
                    CsrfCache.TryGetValue(token, out string csrf);

                    using var req = new HttpRequestMessage(HttpMethod.Post, "https://auth.roblox.com/v1/authentication-ticket/");
                    req.Headers.TryAddWithoutValidation("Cookie", ".ROBLOSECURITY=" + token);
                    req.Headers.TryAddWithoutValidation("Referer", referer);
                    if (!string.IsNullOrEmpty(csrf))
                        req.Headers.TryAddWithoutValidation("X-CSRF-TOKEN", csrf);
                    req.Content = new StringContent(string.Empty, Encoding.UTF8, "application/json");

                    using var resp = await Http.SendAsync(req);
                    int code = (int)resp.StatusCode;

                    if (resp.Headers.TryGetValues("rbx-authentication-ticket", out var ticketVals))
                    {
                        string ticket = ticketVals.FirstOrDefault() ?? string.Empty;
                        if (!string.IsNullOrEmpty(ticket))
                        {
                            _nextTicketUtc = DateTime.UtcNow.AddMilliseconds(5500);
                            return (true, ticket, string.Empty);
                        }
                    }

                    if (code == 403)
                    {
                        string body = string.Empty;
                        try { body = await resp.Content.ReadAsStringAsync(); } catch { }

                        bool isChallenge = resp.Headers.TryGetValues("rblx-challenge-type", out _)
                            || body.IndexOf("Challenge is required", StringComparison.OrdinalIgnoreCase) >= 0;
                        if (isChallenge)
                        {
                            _nextTicketUtc = DateTime.UtcNow.AddSeconds(20);
                            return (false, string.Empty, L.T("api.ticket_challenge"));
                        }

                        if (resp.Headers.TryGetValues("x-csrf-token", out var vals))
                        {
                            string newCsrf = vals.FirstOrDefault() ?? string.Empty;
                            if (!string.IsNullOrEmpty(newCsrf))
                            {
                                CsrfCache[token] = newCsrf;
                                using var req2 = new HttpRequestMessage(HttpMethod.Post, "https://auth.roblox.com/v1/authentication-ticket/");
                                req2.Headers.TryAddWithoutValidation("Cookie", ".ROBLOSECURITY=" + token);
                                req2.Headers.TryAddWithoutValidation("Referer", referer);
                                req2.Headers.TryAddWithoutValidation("X-CSRF-TOKEN", newCsrf);
                                req2.Content = new StringContent(string.Empty, Encoding.UTF8, "application/json");

                                using var resp2 = await Http.SendAsync(req2);
                                int code2 = (int)resp2.StatusCode;

                                if (resp2.Headers.TryGetValues("rbx-authentication-ticket", out var ticketVals2))
                                {
                                    string ticket2 = ticketVals2.FirstOrDefault() ?? string.Empty;
                                    if (!string.IsNullOrEmpty(ticket2))
                                    {
                                        _nextTicketUtc = DateTime.UtcNow.AddMilliseconds(5500);
                                        return (true, ticket2, string.Empty);
                                    }
                                }

                                if (code2 == 403)
                                {
                                    string body2 = string.Empty;
                                    try { body2 = await resp2.Content.ReadAsStringAsync(); } catch { }
                                    bool isChallenge2 = resp2.Headers.TryGetValues("rblx-challenge-type", out _)
                                        || body2.IndexOf("Challenge is required", StringComparison.OrdinalIgnoreCase) >= 0;
                                    if (isChallenge2)
                                    {
                                        _nextTicketUtc = DateTime.UtcNow.AddSeconds(20);
                                        return (false, string.Empty, L.T("api.ticket_challenge"));
                                    }
                                }

                                if (code2 == 429 && !retried429)
                                {
                                    retried429 = true;
                                    await Task.Delay(6000);
                                    continue;
                                }
                                if (code2 == 429)
                                {
                                    _nextTicketUtc = DateTime.UtcNow.AddSeconds(30);
                                    return (false, string.Empty, L.T("api.ticket_ratelimit"));
                                }

                                _nextTicketUtc = DateTime.UtcNow.AddMilliseconds(5500);
                                return (false, string.Empty, L.F("api.no_ticket_fmt", code2));
                            }
                        }

                        _nextTicketUtc = DateTime.UtcNow.AddMilliseconds(5500);
                        return (false, string.Empty, L.F("api.no_csrf_fmt", code));
                    }

                    if (code == 429)
                    {
                        if (!retried429)
                        {
                            retried429 = true;
                            await Task.Delay(6000);
                            continue;
                        }
                        _nextTicketUtc = DateTime.UtcNow.AddSeconds(30);
                        return (false, string.Empty, L.T("api.ticket_ratelimit"));
                    }

                    _nextTicketUtc = DateTime.UtcNow.AddMilliseconds(5500);
                    return (false, string.Empty, L.F("api.no_ticket_fmt", code));
                }
            }
            catch (Exception ex)
            {
                _nextTicketUtc = DateTime.UtcNow.AddMilliseconds(5500);
                return (false, string.Empty, L.F("api.auth_conn_err_fmt", ex.Message));
            }
            finally
            {
                TicketGate.Release();
            }
        }

        public static async Task<(bool ok, int presenceType, long placeId)> QuerySelfPresenceAsync(string cookie, long userId)
        {
            var res = await QueryUserPresenceDetailAsync(cookie, userId);
            return (res.ok, res.presenceType, res.placeId);
        }

        public static async Task<(bool ok, int presenceType, long placeId, long rootPlaceId, string gameId, string lastLocation)> QueryUserPresenceDetailAsync(string cookie, long targetUserId)
        {
            if (targetUserId <= 0)
                return (false, -1, 0, 0, string.Empty, string.Empty);

            string token = ExtractRobloSecurityToken(cookie);
            try
            {
                var serializer = new JavaScriptSerializer();
                string payload = serializer.Serialize(new { userIds = new[] { targetUserId } });

                for (int attempt = 0; attempt < 2; attempt++)
                {
                    string csrf = string.Empty;
                    if (!string.IsNullOrEmpty(token))
                        CsrfCache.TryGetValue(token, out csrf);

                    using var req = new HttpRequestMessage(HttpMethod.Post, "https://presence.roblox.com/v1/presence/users")
                    {
                        Content = new StringContent(payload, Encoding.UTF8, "application/json")
                    };
                    if (!string.IsNullOrEmpty(token))
                        req.Headers.TryAddWithoutValidation("Cookie", ".ROBLOSECURITY=" + token);
                    if (!string.IsNullOrEmpty(csrf))
                        req.Headers.TryAddWithoutValidation("X-CSRF-TOKEN", csrf);

                    using var resp = await Http.SendAsync(req);
                    if (!string.IsNullOrEmpty(token) && (int)resp.StatusCode == 403 && attempt == 0 && resp.Headers.TryGetValues("x-csrf-token", out var vals))
                    {
                        string newCsrf = vals.FirstOrDefault() ?? string.Empty;
                        if (!string.IsNullOrEmpty(newCsrf))
                        {
                            CsrfCache[token] = newCsrf;
                            continue;
                        }
                    }

                    if (!resp.IsSuccessStatusCode)
                        return (false, -1, 0, 0, string.Empty, string.Empty);

                    var root = serializer.Deserialize<Dictionary<string, object>>(await resp.Content.ReadAsStringAsync());
                    if (root == null || !root.ContainsKey("userPresences") || !(root["userPresences"] is System.Collections.ArrayList arr) || arr.Count == 0)
                        return (false, -1, 0, 0, string.Empty, string.Empty);

                    if (!(arr[0] is Dictionary<string, object> d))
                        return (false, -1, 0, 0, string.Empty, string.Empty);

                    int type = d.ContainsKey("userPresenceType") && d["userPresenceType"] != null ? Convert.ToInt32(d["userPresenceType"]) : -1;
                    long pid = d.ContainsKey("placeId") && d["placeId"] != null ? Convert.ToInt64(d["placeId"]) : 0;
                    long rpid = d.ContainsKey("rootPlaceId") && d["rootPlaceId"] != null ? Convert.ToInt64(d["rootPlaceId"]) : 0;
                    string rawGid = d.ContainsKey("gameId") && d["gameId"] != null ? Convert.ToString(d["gameId"]) : string.Empty;
                    string gid = Guid.TryParse(rawGid, out Guid parsedGid) ? parsedGid.ToString("D") : string.Empty;
                    string loc = d.ContainsKey("lastLocation") && d["lastLocation"] != null ? Convert.ToString(d["lastLocation"]) : string.Empty;
                    return (true, type, pid, rpid, gid, loc);
                }

                return (false, -1, 0, 0, string.Empty, string.Empty);
            }
            catch
            {
                return (false, -1, 0, 0, string.Empty, string.Empty);
            }
        }

        public static async Task<bool> EnableExperienceJoinForEveryoneAsync(string cookie)
        {
            string token = ExtractRobloSecurityToken(cookie);
            if (string.IsNullOrEmpty(token))
                return false;

            try
            {
                var serializer = new JavaScriptSerializer();
                string payload = serializer.Serialize(new
                {
                    whoCanJoinMeInExperiences = "AllUsers",
                    whoCanSeeMyOnlineStatus = "AllUsers"
                });

                for (int attempt = 0; attempt < 2; attempt++)
                {
                    CsrfCache.TryGetValue(token, out string csrf);
                    using var req = new HttpRequestMessage(HttpMethod.Post, "https://apis.roblox.com/user-settings-api/v1/user-settings")
                    {
                        Content = new StringContent(payload, Encoding.UTF8, "application/json")
                    };
                    req.Headers.TryAddWithoutValidation("Cookie", ".ROBLOSECURITY=" + token);
                    req.Headers.TryAddWithoutValidation("Referer", "https://www.roblox.com/");
                    if (!string.IsNullOrEmpty(csrf))
                        req.Headers.TryAddWithoutValidation("X-CSRF-TOKEN", csrf);

                    using var resp = await Http.SendAsync(req);
                    if ((int)resp.StatusCode == 403 && attempt == 0 && resp.Headers.TryGetValues("x-csrf-token", out var vals))
                    {
                        string newCsrf = vals.FirstOrDefault() ?? string.Empty;
                        if (!string.IsNullOrEmpty(newCsrf))
                        {
                            CsrfCache[token] = newCsrf;
                            continue;
                        }
                    }

                    return resp.IsSuccessStatusCode;
                }

                return false;
            }
            catch
            {
                return false;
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

            string trimmed = username.Trim();
            Match profileMatch = Regex.Match(trimmed, @"/users/(\d+)");
            if (profileMatch.Success && long.TryParse(profileMatch.Groups[1].Value, out long profileId) && profileId > 0)
                return (true, profileId, string.Empty);

            string cleaned = trimmed.TrimStart('@').Trim();
            if (string.IsNullOrEmpty(cleaned))
                return (false, 0, L.T("api.empty_username"));

            if (long.TryParse(cleaned, out long numericId) && numericId > 0)
                return (true, numericId, string.Empty);

            try
            {
                var serializer = new JavaScriptSerializer();
                string payload = serializer.Serialize(new { usernames = new[] { cleaned }, excludeBannedUsers = false });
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

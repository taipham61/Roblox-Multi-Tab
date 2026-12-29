using System;
using System.Web.Script.Serialization;

namespace RobloxAccountManager.Models
{
    public class Account
    {
        private static readonly object RngLock = new object();
        private static readonly Random Rng = new Random();

        public long UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string Alias { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Group { get; set; } = "Default";
        public string SecurityToken { get; set; } = string.Empty;
        public string BrowserTrackerId { get; set; } = string.Empty;
        public string SavedPlaceId { get; set; } = string.Empty;
        public string SavedJobId { get; set; } = string.Empty;
        public DateTime LastUsed { get; set; } = DateTime.Now;
        public long Robux { get; set; }

        [ScriptIgnore]
        public string PresenceText { get; set; } = "Unknown";

        [ScriptIgnore]
        public int PresenceType { get; set; } = -1; // -1=unknown, 0=Offline, 1=Online, 2=InGame, 3=InStudio

        [ScriptIgnore]
        public string LastLocation { get; set; } = string.Empty;

        public string EnsureBrowserTrackerId()
        {
            if (string.IsNullOrEmpty(BrowserTrackerId) || BrowserTrackerId.Length < 10)
            {
                lock (RngLock)
                {
                    BrowserTrackerId = Rng.Next(100000, 175000).ToString() + Rng.Next(100000, 999999).ToString();
                }
            }
            return BrowserTrackerId;
        }
    }
}

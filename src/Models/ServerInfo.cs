namespace RobloxAccountManager.Models
{
    public class ServerInfo
    {
        public string Id { get; set; } = string.Empty;
        public int Playing { get; set; }
        public int MaxPlayers { get; set; }
        public int Ping { get; set; }
        public double Fps { get; set; }
    }
}

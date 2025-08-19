namespace GameLobby.Api.Models
{
    public sealed class JoinRequest
    {
        public string? PlayerId { get; set; }
    }

    public sealed class JoinResponse
    {
        public string LobbyId { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
    }

    public sealed class ErrorResponse
    {
        public string Error { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
    }

    public sealed class LobbyStatus
    {
        public string LobbyId { get; set; } = string.Empty;
        public int PlayerCount { get; set; }
        public int Capacity { get; set; }
        public bool IsClosed { get; set; }
        public IReadOnlyList<string> Players { get; set; } = Array.Empty<string>();
    }
}



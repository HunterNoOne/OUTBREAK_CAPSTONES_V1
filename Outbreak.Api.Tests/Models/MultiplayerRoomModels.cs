using System.Collections.Generic;

namespace Outbreak.Api.Tests.Models;

public enum RoomStatus
{
    InLobby,
    InGame,
    Closed
}

public class LobbyPlayer
{
    public string PlayerId { get; set; } = string.Empty;
    public string PlayerName { get; set; } = string.Empty;
    public bool IsHost { get; set; } = false;
    public bool IsReady { get; set; } = false;
    public int PingMs { get; set; } = 30;
    public string Faction { get; set; } = "Survivor";
}

public class RoomSession
{
    public string RoomCode { get; set; } = string.Empty;
    public string HostPlayerId { get; set; } = string.Empty;
    public int MaxPlayers { get; set; } = 4;
    public RoomStatus Status { get; set; } = RoomStatus.InLobby;
    public List<LobbyPlayer> Players { get; set; } = new();
}

public record RoomJoinResult(bool Success, string Message, RoomSession? Room = null);

public record MatchStartResult(bool Success, string Message);


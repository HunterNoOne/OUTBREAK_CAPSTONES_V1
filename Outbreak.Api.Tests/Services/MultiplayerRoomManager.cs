using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Outbreak.Api.Tests.Models;

namespace Outbreak.Api.Tests.Services;

public class MultiplayerRoomManager
{
    private readonly ConcurrentDictionary<string, RoomSession> _rooms = new(StringComparer.OrdinalIgnoreCase);
    private const string RoomCharset = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public RoomSession CreateRoom(string hostPlayerId, string hostPlayerName, int maxPlayers = 4)
    {
        string roomCode = GenerateUniqueRoomCode();
        var host = new LobbyPlayer
        {
            PlayerId = hostPlayerId,
            PlayerName = hostPlayerName,
            IsHost = true,
            IsReady = true,
            PingMs = 25,
            Faction = "Survivor"
        };

        var room = new RoomSession
        {
            RoomCode = roomCode,
            HostPlayerId = hostPlayerId,
            MaxPlayers = maxPlayers,
            Status = RoomStatus.InLobby,
            Players = new List<LobbyPlayer> { host }
        };

        _rooms[roomCode] = room;
        return room;
    }

    public RoomJoinResult JoinRoom(string roomCode, string playerId, string playerName)
    {
        if (string.IsNullOrWhiteSpace(roomCode))
        {
            return new RoomJoinResult(false, "Mã phòng không được để trống.");
        }

        string cleanCode = roomCode.Trim().ToUpperInvariant();
        if (!_rooms.TryGetValue(cleanCode, out var room))
        {
            return new RoomJoinResult(false, "Không tìm thấy phòng! Kiểm tra lại mã Code.");
        }

        if (room.Status != RoomStatus.InLobby)
        {
            return new RoomJoinResult(false, "Phòng đã bắt đầu trận đấu hoặc đã đóng.");
        }

        lock (room)
        {
            if (room.Players.Any(p => p.PlayerId == playerId))
            {
                return new RoomJoinResult(true, "Người chơi đã ở trong phòng.", room);
            }

            if (room.Players.Count >= room.MaxPlayers)
            {
                return new RoomJoinResult(false, "Phòng đã đầy! Không thể tham gia.");
            }

            var player = new LobbyPlayer
            {
                PlayerId = playerId,
                PlayerName = playerName,
                IsHost = false,
                IsReady = false,
                PingMs = 40,
                Faction = "Survivor"
            };

            room.Players.Add(player);
            return new RoomJoinResult(true, "Vào phòng thành công!", room);
        }
    }

    public bool SetPlayerReady(string roomCode, string playerId, bool isReady)
    {
        if (!_rooms.TryGetValue(roomCode.Trim().ToUpperInvariant(), out var room))
            return false;

        lock (room)
        {
            var player = room.Players.FirstOrDefault(p => p.PlayerId == playerId);
            if (player == null || player.IsHost) return false;

            player.IsReady = isReady;
            return true;
        }
    }

    public bool TogglePlayerReady(string roomCode, string playerId)
    {
        if (!_rooms.TryGetValue(roomCode.Trim().ToUpperInvariant(), out var room))
            return false;

        lock (room)
        {
            var player = room.Players.FirstOrDefault(p => p.PlayerId == playerId);
            if (player == null || player.IsHost) return false;

            player.IsReady = !player.IsReady;
            return player.IsReady;
        }
    }

    public IReadOnlyList<LobbyPlayer> GetRoomRoster(string roomCode)
    {
        if (!_rooms.TryGetValue(roomCode.Trim().ToUpperInvariant(), out var room))
            return Array.Empty<LobbyPlayer>();

        lock (room)
        {
            return room.Players.ToList();
        }
    }

    public bool AreAllClientsReady(string roomCode)
    {
        if (!_rooms.TryGetValue(roomCode.Trim().ToUpperInvariant(), out var room))
            return false;

        lock (room)
        {
            var clients = room.Players.Where(p => !p.IsHost).ToList();
            if (clients.Count == 0) return true; // Host solo test mode

            return clients.All(c => c.IsReady);
        }
    }

    public MatchStartResult CanStartMatch(string roomCode, string requestingPlayerId)
    {
        if (!_rooms.TryGetValue(roomCode.Trim().ToUpperInvariant(), out var room))
        {
            return new MatchStartResult(false, "Phòng không tồn tại.");
        }

        if (room.Status != RoomStatus.InLobby)
        {
            return new MatchStartResult(false, "Trận đấu đã được bắt đầu trước đó.");
        }

        if (room.HostPlayerId != requestingPlayerId)
        {
            return new MatchStartResult(false, "Chỉ Host mới có quyền bắt đầu trận đấu.");
        }

        if (!AreAllClientsReady(roomCode))
        {
            return new MatchStartResult(false, "Còn người chơi chưa sẵn sàng.");
        }

        return new MatchStartResult(true, "Điều kiện hợp lệ, có thể bắt đầu trận đấu.");
    }

    public MatchStartResult StartMatch(string roomCode, string requestingPlayerId)
    {
        var check = CanStartMatch(roomCode, requestingPlayerId);
        if (!check.Success)
            return check;

        if (_rooms.TryGetValue(roomCode.Trim().ToUpperInvariant(), out var room))
        {
            lock (room)
            {
                room.Status = RoomStatus.InGame;
            }
            return new MatchStartResult(true, "Bắt đầu trận đấu thành công!");
        }

        return new MatchStartResult(false, "Không tìm thấy phòng.");
    }

    private string GenerateUniqueRoomCode(int length = 6)
    {
        var rnd = Random.Shared;
        while (true)
        {
            var chars = new char[length];
            for (int i = 0; i < length; i++)
            {
                chars[i] = RoomCharset[rnd.Next(RoomCharset.Length)];
            }
            string code = new string(chars);
            if (!_rooms.ContainsKey(code))
                return code;
        }
    }
}


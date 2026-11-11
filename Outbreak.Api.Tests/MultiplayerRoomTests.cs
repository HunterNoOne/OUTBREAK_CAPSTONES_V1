using System.Linq;
using Outbreak.Api.Tests.Models;
using Outbreak.Api.Tests.Services;
using Xunit;

namespace Outbreak.Api.Tests;

/// <summary>
/// STT 4 & STT 5 (Loại test: Integration multiplayer):
/// 4. Tạo phòng, vào phòng; xử lý mã sai/phòng đầy
/// 5. Đồng bộ danh sách người chơi, Ready và điều kiện bắt đầu
/// </summary>
public class MultiplayerRoomTests
{
    private readonly MultiplayerRoomManager _roomManager;

    public MultiplayerRoomTests()
    {
        _roomManager = new MultiplayerRoomManager();
    }

    // ══════════════════════════════════════════════════════════════════════
    // STT 4: TẠO PHÒNG, VÀO PHÒNG; XỬ LÝ MÃ SAI / PHÒNG ĐẦY
    // ══════════════════════════════════════════════════════════════════════

    [Fact]
    public void CreateRoom_ShouldGenerateValidRoomCode_AndSetCreatorAsHost()
    {
        // Act: Host tạo phòng
        var room = _roomManager.CreateRoom("host_user_1", "HostPlayer");

        // Assert:
        Assert.NotNull(room);
        Assert.Equal(6, room.RoomCode.Length); // Mã phòng 6 ký tự
        Assert.Equal("host_user_1", room.HostPlayerId);
        Assert.Equal(RoomStatus.InLobby, room.Status);
        Assert.Single(room.Players);

        var host = room.Players.First();
        Assert.True(host.IsHost);
        Assert.Equal("HostPlayer", host.PlayerName);
    }

    [Fact]
    public void JoinRoom_WithValidRoomCode_ShouldSuccessfullyAddPlayer()
    {
        // Arrange
        var room = _roomManager.CreateRoom("host_1", "HostPlayer");

        // Act: Client tham gia phòng bằng đúng mã
        var joinResult = _roomManager.JoinRoom(room.RoomCode, "client_2", "GuestPlayer2");

        // Assert
        Assert.True(joinResult.Success);
        Assert.NotNull(joinResult.Room);
        Assert.Equal(2, joinResult.Room.Players.Count);

        var joinedClient = joinResult.Room.Players.FirstOrDefault(p => p.PlayerId == "client_2");
        Assert.NotNull(joinedClient);
        Assert.False(joinedClient.IsHost);
        Assert.False(joinedClient.IsReady); // Mặc định client mới vào chưa ready
    }

    [Fact]
    public void JoinRoom_WithInvalidOrNonExistentCode_ShouldReturnFailure()
    {
        // Arrange
        string invalidCode = "NON999";

        // Act: Thử vào với mã phòng không tồn tại
        var joinResult = _roomManager.JoinRoom(invalidCode, "client_fail", "FailedPlayer");

        // Assert
        Assert.False(joinResult.Success);
        Assert.Contains("Không tìm thấy phòng", joinResult.Message);
    }

    [Fact]
    public void JoinRoom_WhenRoomIsFull_ShouldRejectExtraPlayer()
    {
        // Arrange: Tạo phòng tối đa 4 người (1 host + 3 clients)
        var room = _roomManager.CreateRoom("host_1", "HostPlayer", maxPlayers: 4);

        // Lấp đầy 3 chỗ còn lại
        _roomManager.JoinRoom(room.RoomCode, "client_2", "Player2");
        _roomManager.JoinRoom(room.RoomCode, "client_3", "Player3");
        var join4 = _roomManager.JoinRoom(room.RoomCode, "client_4", "Player4");
        Assert.True(join4.Success);
        Assert.Equal(4, room.Players.Count);

        // Act: Người chơi thứ 5 cố gắng tham gia vào phòng đã đủ 4 người
        var join5 = _roomManager.JoinRoom(room.RoomCode, "client_5", "Player5");

        // Assert: Bị từ chối do phòng đã đầy
        Assert.False(join5.Success);
        Assert.Contains("Phòng đã đầy", join5.Message);
        Assert.Equal(4, room.Players.Count); // Vẫn giữ nguyên 4 người
    }

    // ══════════════════════════════════════════════════════════════════════
    // STT 5: ĐỒNG BỘ DANH SÁCH NGƯỜI CHƠI, READY VÀ ĐIỀU KIỆN BẮT ĐẦU
    // ══════════════════════════════════════════════════════════════════════

    [Fact]
    public void SynchronizePlayerRoster_ShouldReturnAllConnectedPlayersAccurately()
    {
        // Arrange
        var room = _roomManager.CreateRoom("host_1", "RoomLeader");
        _roomManager.JoinRoom(room.RoomCode, "client_2", "SurvivorOne");
        _roomManager.JoinRoom(room.RoomCode, "client_3", "SurvivorTwo");

        // Act: Đồng bộ danh sách người chơi từ room manager
        var roster = _roomManager.GetRoomRoster(room.RoomCode);

        // Assert
        Assert.Equal(3, roster.Count);
        Assert.Contains(roster, p => p.PlayerId == "host_1" && p.IsHost);
        Assert.Contains(roster, p => p.PlayerId == "client_2" && !p.IsHost);
        Assert.Contains(roster, p => p.PlayerId == "client_3" && !p.IsHost);
    }

    [Fact]
    public void ToggleReady_ShouldUpdateClientReadyStateCorrectly()
    {
        // Arrange
        var room = _roomManager.CreateRoom("host_1", "HostPlayer");
        _roomManager.JoinRoom(room.RoomCode, "client_2", "ClientPlayer");

        // Act 1: Client bật Sẵn sàng
        bool state1 = _roomManager.TogglePlayerReady(room.RoomCode, "client_2");
        Assert.True(state1);

        var player = room.Players.First(p => p.PlayerId == "client_2");
        Assert.True(player.IsReady);

        // Act 2: Client bấm hủy Sẵn sàng
        bool state2 = _roomManager.TogglePlayerReady(room.RoomCode, "client_2");
        Assert.False(state2);
        Assert.False(player.IsReady);
    }

    [Fact]
    public void StartGame_WhenNotAllClientsReady_ShouldPreventStart()
    {
        // Arrange: Phòng có Host và 2 Client, nhưng chỉ 1 client Ready
        var room = _roomManager.CreateRoom("host_1", "HostPlayer");
        _roomManager.JoinRoom(room.RoomCode, "client_2", "Player2");
        _roomManager.JoinRoom(room.RoomCode, "client_3", "Player3");

        _roomManager.SetPlayerReady(room.RoomCode, "client_2", true);
        _roomManager.SetPlayerReady(room.RoomCode, "client_3", false); // Client 3 chưa sẵn sàng

        // Act: Host thử bắt đầu trận
        var result = _roomManager.StartMatch(room.RoomCode, "host_1");

        // Assert: Không được phép bắt đầu
        Assert.False(result.Success);
        Assert.Contains("Còn người chơi chưa sẵn sàng", result.Message);
        Assert.Equal(RoomStatus.InLobby, room.Status);
    }

    [Fact]
    public void StartGame_WhenNonHostAttemptsStart_ShouldRejectUnauthorizedAction()
    {
        // Arrange: Tất cả client đều đã ready
        var room = _roomManager.CreateRoom("host_1", "HostPlayer");
        _roomManager.JoinRoom(room.RoomCode, "client_2", "Player2");
        _roomManager.SetPlayerReady(room.RoomCode, "client_2", true);

        // Act: Client 2 (không phải Host) cố tình gọi lệnh Start
        var result = _roomManager.StartMatch(room.RoomCode, "client_2");

        // Assert: Bị từ chối quyền
        Assert.False(result.Success);
        Assert.Contains("Chỉ Host mới có quyền", result.Message);
        Assert.Equal(RoomStatus.InLobby, room.Status);
    }

    [Fact]
    public void StartGame_WhenAllClientsReadyAndHostStarts_ShouldTransitionToInGame()
    {
        // Arrange: Host và 2 Client đều đã Ready
        var room = _roomManager.CreateRoom("host_1", "HostPlayer");
        _roomManager.JoinRoom(room.RoomCode, "client_2", "Player2");
        _roomManager.JoinRoom(room.RoomCode, "client_3", "Player3");

        _roomManager.SetPlayerReady(room.RoomCode, "client_2", true);
        _roomManager.SetPlayerReady(room.RoomCode, "client_3", true);

        // Act: Host bấm bắt đầu trận
        var result = _roomManager.StartMatch(room.RoomCode, "host_1");

        // Assert: Bắt đầu thành công và phòng chuyển sang trạng thái InGame
        Assert.True(result.Success);
        Assert.Equal(RoomStatus.InGame, room.Status);
    }
}


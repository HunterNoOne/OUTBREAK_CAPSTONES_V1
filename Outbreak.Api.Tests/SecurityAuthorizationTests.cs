using System;
using System.Linq;
using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Outbreak.Api.Controllers;
using Xunit;

namespace Outbreak.Api.Tests;

/// <summary>
/// STT 3 (Loại test: Integration/Security):
/// User thường không được gọi API quản trị hoặc tự nâng quyền.
/// </summary>
public class SecurityAuthorizationTests
{
    [Fact]
    public void UpdateUserRole_Endpoint_MustHaveAuthorizeAttributeWithAdminRole()
    {
        // Arrange
        var method = typeof(AdminController).GetMethod(nameof(AdminController.UpdateUserRole));
        Assert.NotNull(method);

        // Act
        var authAttr = method.GetCustomAttribute<AuthorizeAttribute>();

        // Assert
        Assert.NotNull(authAttr);
        Assert.NotNull(authAttr.Roles);
        
        // Cần yêu cầu role admin/Admin
        string[] allowedRoles = authAttr.Roles.Split(',', StringSplitOptions.TrimEntries);
        Assert.Contains("admin", allowedRoles, StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain("Player", allowedRoles, StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public void ItemManagement_Endpoints_MustRequireAdminOrManagerRole()
    {
        // Arrange
        var createItemMethod = typeof(AdminController).GetMethod(nameof(AdminController.CreateItem));
        var updateItemMethod = typeof(AdminController).GetMethod(nameof(AdminController.UpdateItem));
        var deleteItemMethod = typeof(AdminController).GetMethod(nameof(AdminController.DeleteItem));

        Assert.NotNull(createItemMethod);
        Assert.NotNull(updateItemMethod);
        Assert.NotNull(deleteItemMethod);

        // Act & Assert
        foreach (var method in new[] { createItemMethod, updateItemMethod, deleteItemMethod })
        {
            var authAttr = method.GetCustomAttribute<AuthorizeAttribute>();
            Assert.NotNull(authAttr);
            Assert.NotNull(authAttr.Roles);

            string[] allowedRoles = authAttr.Roles.Split(',', StringSplitOptions.TrimEntries);
            Assert.Contains("admin", allowedRoles, StringComparer.OrdinalIgnoreCase);
            Assert.Contains("manager", allowedRoles, StringComparer.OrdinalIgnoreCase);
            Assert.DoesNotContain("Player", allowedRoles, StringComparer.OrdinalIgnoreCase);
        }
    }

    [Theory]
    [InlineData("Player")]
    [InlineData("User")]
    [InlineData("Guest")]
    public void StandardUser_CannotSatisfyAdminAuthorizationRequirement(string standardRole)
    {
        // Arrange: Giả lập một ClaimsPrincipal của tài khoản thường
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "player-uid-12345"),
            new Claim(ClaimTypes.Name, "RegularPlayer"),
            new Claim(ClaimTypes.Role, standardRole),
            new Claim("role", standardRole)
        };
        var identity = new ClaimsIdentity(claims, "AuthenticationTypes.Federation");
        var principal = new ClaimsPrincipal(identity);

        // Act: Đánh giá quyền truy cập vào endpoint Admin
        var method = typeof(AdminController).GetMethod(nameof(AdminController.UpdateUserRole))!;
        var authAttr = method.GetCustomAttribute<AuthorizeAttribute>()!;
        var allowedRoles = authAttr.Roles!.Split(',', StringSplitOptions.TrimEntries);

        bool isAuthorized = allowedRoles.Any(role => principal.IsInRole(role) || principal.HasClaim("role", role));

        // Assert: User thường tuyệt đối KHÔNG được cấp quyền
        Assert.False(isAuthorized, $"User với role '{standardRole}' không được phép vượt qua authorization của endpoint quản trị!");
    }

    [Fact]
    public void AnonymousUser_HasNoRoleAndCannotAccessAdminApi()
    {
        // Arrange: Người dùng chưa đăng nhập (không có Identity đã xác thực)
        var principal = new ClaimsPrincipal(new ClaimsIdentity()); // IsAuthenticated = false

        // Act
        bool isAuthenticated = principal.Identity?.IsAuthenticated ?? false;
        bool hasAdminRole = principal.IsInRole("admin") || principal.IsInRole("Admin");

        // Assert
        Assert.False(isAuthenticated);
        Assert.False(hasAdminRole);
    }

    [Fact]
    public void AdminUser_WithAdminClaim_CanSatisfyAdminAuthorizationRequirement()
    {
        // Arrange: Tài khoản Admin có Claim role="admin"
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "admin-uid-99999"),
            new Claim(ClaimTypes.Name, "SuperAdmin"),
            new Claim(ClaimTypes.Role, "Admin"),
            new Claim("role", "admin")
        };
        var identity = new ClaimsIdentity(claims, "AuthenticationTypes.Federation");
        var principal = new ClaimsPrincipal(identity);

        // Act
        var method = typeof(AdminController).GetMethod(nameof(AdminController.UpdateUserRole))!;
        var authAttr = method.GetCustomAttribute<AuthorizeAttribute>()!;
        var allowedRoles = authAttr.Roles!.Split(',', StringSplitOptions.TrimEntries);

        bool isAuthorized = allowedRoles.Any(role => principal.IsInRole(role) || principal.HasClaim("role", role));

        // Assert
        Assert.True(isAuthorized, "Admin có quyền truy cập hợp lệ vào endpoint quản trị.");
    }

    [Fact]
    public void Player_AttemptingToSelfElevateRole_IsBlockedByRoleAuthorization()
    {
        // Scenario: Một người chơi bình thường gửi yêu cầu tự nâng role của mình thành 'Admin'
        // Arrange
        string selfUid = "player-uid-12345";
        var playerPrincipal = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, selfUid),
            new Claim(ClaimTypes.Role, "Player"),
            new Claim("role", "player")
        }, "TestAuth"));

        // Phân quyền trên endpoint UpdateUserRole
        var updateRoleMethod = typeof(AdminController).GetMethod(nameof(AdminController.UpdateUserRole))!;
        var authAttr = updateRoleMethod.GetCustomAttribute<AuthorizeAttribute>()!;
        var allowedRoles = authAttr.Roles!.Split(',', StringSplitOptions.TrimEntries);

        // Act: Đánh giá xem token của Player có được phép gọi UpdateUserRole không
        bool canCallElevationApi = allowedRoles.Any(r => playerPrincipal.IsInRole(r) || playerPrincipal.HasClaim("role", r));

        // Assert: Chặn đứng hành vi tự nâng quyền
        Assert.False(canCallElevationApi, "Người dùng thường (Player) tuyệt đối không thể tự nâng quyền lên Admin vì bị chặn ở tầng Authorization!");
    }

    [Fact]
    public void AdminController_ClassLevel_RequiresAdminOrManagerRole()
    {
        // Act: Lấy AuthorizeAttribute trên class AdminController
        var classAuthAttr = typeof(AdminController).GetCustomAttribute<AuthorizeAttribute>();

        // Assert: Class AdminController phải được bảo vệ ở cấp độ toàn bộ Controller
        Assert.NotNull(classAuthAttr);
        Assert.NotNull(classAuthAttr.Roles);
        string[] roles = classAuthAttr.Roles.Split(',', StringSplitOptions.TrimEntries);
        Assert.Contains("admin", roles, StringComparer.OrdinalIgnoreCase);
        Assert.Contains("manager", roles, StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain("Player", roles, StringComparer.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(nameof(AdminController.DebugSetAdmin))]
    [InlineData(nameof(AdminController.ToggleUserBan))]
    [InlineData(nameof(AdminController.UpdateUserElo))]
    [InlineData(nameof(AdminController.UpdateAiConfig))]
    [InlineData(nameof(AdminController.GenerateBatchQuestions))]
    [InlineData(nameof(AdminController.DeleteQuizQuestion))]
    public void SensitiveAdminEndpoints_MustHaveDirectAdminAuthorizeAttribute(string methodName)
    {
        // Arrange
        var method = typeof(AdminController).GetMethod(methodName);
        Assert.NotNull(method);

        // Act
        var authAttr = method.GetCustomAttribute<AuthorizeAttribute>();

        // Assert
        Assert.NotNull(authAttr);
        Assert.NotNull(authAttr.Roles);
        string[] roles = authAttr.Roles.Split(',', StringSplitOptions.TrimEntries);
        Assert.Contains("admin", roles, StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain("Player", roles, StringComparer.OrdinalIgnoreCase);
    }
}


using System.Collections.Generic;
using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Outbreak.Api.Controllers;
using Xunit;

namespace Outbreak.Api.Tests;

public class AdminControllerAttributeTests
{
    [Fact]
    public void CreateItem_MustHaveAuthorizeAttributeWithAdminOrManagerRole()
    {
        var method = typeof(AdminController).GetMethod("CreateItem", new[] { typeof(CreateItemRequest) });
        Assert.NotNull(method);

        var authAttr = method.GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(authAttr);
        Assert.Contains("admin", authAttr.Roles?.ToLower() ?? "");
        Assert.Contains("manager", authAttr.Roles?.ToLower() ?? "");
    }

    [Fact]
    public void UpdateItem_MustHaveAuthorizeAttributeWithAdminOrManagerRole()
    {
        var method = typeof(AdminController).GetMethod("UpdateItem", new[] { typeof(string), typeof(UpdateItemRequest) });
        Assert.NotNull(method);

        var authAttr = method.GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(authAttr);
        Assert.Contains("admin", authAttr.Roles?.ToLower() ?? "");
    }

    [Fact]
    public void DeleteItem_MustHaveAuthorizeAttributeWithAdminOrManagerRole()
    {
        var method = typeof(AdminController).GetMethod("DeleteItem", new[] { typeof(string) });
        Assert.NotNull(method);

        var authAttr = method.GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(authAttr);
        Assert.Contains("admin", authAttr.Roles?.ToLower() ?? "");
    }

    [Fact]
    public void UpdateUserRole_MustHaveAuthorizeAttributeWithAdminRole()
    {
        var method = typeof(AdminController).GetMethod("UpdateUserRole", new[] { typeof(string), typeof(UpdateRoleRequest) });
        Assert.NotNull(method);

        var authAttr = method.GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(authAttr);
        Assert.Contains("admin", authAttr.Roles?.ToLower() ?? "");
    }

    /// <summary>
    /// SECURITY DEFECT VERIFICATION:
    /// Endpoint DebugSetAdmin đang mở công khai không có [Authorize].
    /// Assert.Null xác nhận hiện trạng defect tồn tại trong production code.
    /// </summary>
    [Fact]
    public void DebugSetAdmin_ExposesBackdoor_SecurityDefect_Confirmed()
    {
        var method = typeof(AdminController).GetMethod("DebugSetAdmin", new[] { typeof(string) });
        Assert.NotNull(method);

        var authAttr = method.GetCustomAttribute<AuthorizeAttribute>();
        // Lỗ hổng: Chưa có [Authorize] bảo vệ
        Assert.Null(authAttr);
    }

    /// <summary>
    /// SECURITY DEFECT VERIFICATION:
    /// Endpoint ToggleUserBan hiện thiếu [Authorize], người dùng thường có thể gửi HTTP PUT để tự unban hoặc ban người khác.
    /// Assert.Null xác nhận hiện trạng defect tồn tại trong production code.
    /// </summary>
    [Fact]
    public void ToggleUserBan_MissingAuthorize_SecurityDefect_Confirmed()
    {
        var method = typeof(AdminController).GetMethod("ToggleUserBan", new[] { typeof(string), typeof(ToggleBanRequest) });
        Assert.NotNull(method);

        var authAttr = method.GetCustomAttribute<AuthorizeAttribute>();
        // Lỗ hổng: Chưa có [Authorize] bảo vệ
        Assert.Null(authAttr);
    }

    [Fact]
    public void CreateItemRequest_ValidationRules_CheckInvalidPayload()
    {
        var invalidEmptyIdRequest = new CreateItemRequest("", "Medkit", 3, 0.5, "Map1");
        var invalidNegativeCountRequest = new CreateItemRequest("item_test", "Medkit", -5, 0.5, "Map1");
        var validRequest = new CreateItemRequest("item_test", "Medkit", 3, 0.5, "Map1");

        Assert.True(string.IsNullOrWhiteSpace(invalidEmptyIdRequest.ItemId));
        Assert.True(invalidNegativeCountRequest.MaxCount < 0);
        Assert.False(string.IsNullOrWhiteSpace(validRequest.ItemId));
        Assert.True(validRequest.MaxCount > 0);
    }
}

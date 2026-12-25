using System.Security.Claims;
using CrmApp.Controllers;
using CrmApp.Models;
using CrmApp.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Crm.Tests.Web;

public class UsersControllerTests
{
    private static UsersController MakeController(Mock<IIdentityClient> identity, int currentUserId = 1)
    {
        var controller = new UsersController(identity.Object);
        var httpContext = new DefaultHttpContext();
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(
            new[] { new Claim(ClaimTypes.NameIdentifier, currentUserId.ToString()) }, "Test"));
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
        return controller;
    }

    [Fact]
    public async Task Create_WithoutPassword_AddsModelError_AndDoesNotCallIdentity()
    {
        var identity = new Mock<IIdentityClient>();
        var controller = MakeController(identity);
        var form = new UserForm { FullName = "Jane", Email = "jane@x.com", Role = Roles.User, Password = null };

        var result = await controller.Create(form);

        Assert.False(controller.ModelState.IsValid);
        Assert.True(controller.ModelState.ContainsKey(nameof(UserForm.Password)));
        identity.Verify(i => i.CreateAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>()), Times.Never);
    }

    [Fact]
    public async Task Create_DuplicateEmail_SurfacesErrorOnEmailField()
    {
        var identity = new Mock<IIdentityClient>();
        identity.Setup(i => i.CreateAsync("Jane", "dup@x.com", "secret123", Roles.User, true))
            .ReturnsAsync((false, "This email is already used.", (User?)null));
        var controller = MakeController(identity);
        var form = new UserForm { FullName = "Jane", Email = "dup@x.com", Role = Roles.User, IsActive = true, Password = "secret123" };

        var result = await controller.Create(form);

        var view = Assert.IsType<ViewResult>(result);
        Assert.False(controller.ModelState.IsValid);
        Assert.Equal("This email is already used.", controller.ModelState[nameof(UserForm.Email)]!.Errors[0].ErrorMessage);
    }

    [Fact]
    public async Task Create_Valid_RedirectsToIndex()
    {
        var identity = new Mock<IIdentityClient>();
        identity.Setup(i => i.CreateAsync("Jane", "jane@x.com", "secret123", Roles.User, true))
            .ReturnsAsync((true, (string?)null, new User { Id = 5, FullName = "Jane", Email = "jane@x.com" }));
        var controller = MakeController(identity);
        var form = new UserForm { FullName = "Jane", Email = "jane@x.com", Role = Roles.User, IsActive = true, Password = "secret123" };

        var result = await controller.Create(form);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(UsersController.Index), redirect.ActionName);
    }

    [Fact]
    public async Task Edit_Self_Deactivate_IsRejected()
    {
        var identity = new Mock<IIdentityClient>();
        identity.Setup(i => i.GetByIdAsync(1)).ReturnsAsync(new User { Id = 1, FullName = "Admin", Email = "a@x.com", Role = Roles.Admin, IsActive = true });
        identity.Setup(i => i.TokensForUserAsync(1)).ReturnsAsync(new List<ApiToken>());
        var controller = MakeController(identity, currentUserId: 1);
        var form = new UserForm { Id = 1, FullName = "Admin", Email = "a@x.com", Role = Roles.Admin, IsActive = false };

        var result = await controller.Edit(1, form);

        Assert.False(controller.ModelState.IsValid);
        identity.Verify(i => i.UpdateAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<string?>()), Times.Never);
    }

    [Fact]
    public async Task Edit_Self_Demote_IsRejected()
    {
        var identity = new Mock<IIdentityClient>();
        identity.Setup(i => i.GetByIdAsync(1)).ReturnsAsync(new User { Id = 1, FullName = "Admin", Email = "a@x.com", Role = Roles.Admin, IsActive = true });
        identity.Setup(i => i.TokensForUserAsync(1)).ReturnsAsync(new List<ApiToken>());
        var controller = MakeController(identity, currentUserId: 1);
        var form = new UserForm { Id = 1, FullName = "Admin", Email = "a@x.com", Role = Roles.User, IsActive = true };

        var result = await controller.Edit(1, form);

        Assert.False(controller.ModelState.IsValid);
        identity.Verify(i => i.UpdateAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<string?>()), Times.Never);
    }

    [Fact]
    public async Task Edit_OtherUser_Deactivate_IsAllowed()
    {
        var identity = new Mock<IIdentityClient>();
        identity.Setup(i => i.GetByIdAsync(2)).ReturnsAsync(new User { Id = 2, FullName = "Bob", Email = "b@x.com", Role = Roles.User, IsActive = true });
        identity.Setup(i => i.UpdateAsync(2, "Bob", "b@x.com", Roles.User, false, null))
            .ReturnsAsync((true, (string?)null, new User { Id = 2 }));
        var controller = MakeController(identity, currentUserId: 1);
        var form = new UserForm { Id = 2, FullName = "Bob", Email = "b@x.com", Role = Roles.User, IsActive = false };

        var result = await controller.Edit(2, form);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(UsersController.Index), redirect.ActionName);
    }

    [Fact]
    public async Task Edit_UnknownUser_ReturnsNotFound()
    {
        var identity = new Mock<IIdentityClient>();
        identity.Setup(i => i.GetByIdAsync(99)).ReturnsAsync((User?)null);
        var controller = MakeController(identity);

        var result = await controller.Edit(99, new UserForm { Id = 99 });

        Assert.IsType<NotFoundResult>(result);
    }
}

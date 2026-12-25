using CrmApp.Controllers;
using CrmApp.Models;
using CrmApp.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Crm.Tests.Web;

public class AccountControllerTests
{
    private static (AccountController Controller, Mock<IAuthenticationService> Auth) MakeController(Mock<IIdentityClient> identity)
    {
        var auth = new Mock<IAuthenticationService>();
        auth.Setup(a => a.SignInAsync(It.IsAny<HttpContext>(), It.IsAny<string?>(), It.IsAny<System.Security.Claims.ClaimsPrincipal>(), It.IsAny<AuthenticationProperties?>()))
            .Returns(Task.CompletedTask);

        var services = new ServiceCollection();
        services.AddSingleton(auth.Object);
        services.AddSingleton<ITempDataDictionaryFactory, TempDataDictionaryFactory>();
        services.AddSingleton<ITempDataProvider>(Mock.Of<ITempDataProvider>());
        var httpContext = new DefaultHttpContext { RequestServices = services.BuildServiceProvider() };

        var controller = new AccountController(identity.Object);
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
        controller.Url = Mock.Of<IUrlHelper>(u => u.IsLocalUrl(It.IsAny<string>()) == false);
        return (controller, auth);
    }

    [Fact]
    public async Task Login_WrongCredentials_AddsModelError_AndDoesNotSignIn()
    {
        var identity = new Mock<IIdentityClient>();
        identity.Setup(i => i.VerifyAsync("bob@x.com", "wrong"))
            .ReturnsAsync(new IdentityClient.VerifyResult(false, "bad credentials", null));
        var (controller, auth) = MakeController(identity);

        var result = await controller.Login(new LoginModel { Email = "bob@x.com", Password = "wrong" }, null);

        Assert.IsType<ViewResult>(result);
        Assert.False(controller.ModelState.IsValid);
        auth.Verify(a => a.SignInAsync(It.IsAny<HttpContext>(), It.IsAny<string?>(), It.IsAny<System.Security.Claims.ClaimsPrincipal>(), It.IsAny<AuthenticationProperties?>()), Times.Never);
    }

    [Fact]
    public async Task Login_CorrectCredentials_SignsInAndRedirectsHome()
    {
        var identity = new Mock<IIdentityClient>();
        var user = new User { Id = 1, FullName = "Bob", Email = "bob@x.com", Role = Roles.User, IsActive = true, PasswordStamp = "stamp1" };
        identity.Setup(i => i.VerifyAsync("bob@x.com", "right"))
            .ReturnsAsync(new IdentityClient.VerifyResult(true, null, user));
        var (controller, auth) = MakeController(identity);

        var result = await controller.Login(new LoginModel { Email = "bob@x.com", Password = "right" }, null);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Index", redirect.ActionName);
        Assert.Equal("Home", redirect.ControllerName);
        auth.Verify(a => a.SignInAsync(It.IsAny<HttpContext>(), It.IsAny<string?>(), It.IsAny<System.Security.Claims.ClaimsPrincipal>(), It.IsAny<AuthenticationProperties?>()), Times.Once);
    }

    [Fact]
    public async Task Setup_WhenUsersAlreadyExist_RedirectsToLogin()
    {
        var identity = new Mock<IIdentityClient>();
        identity.Setup(i => i.AnyAsync()).ReturnsAsync(true);
        var (controller, _) = MakeController(identity);

        var result = await controller.Setup();

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(AccountController.Login), redirect.ActionName);
    }

    [Fact]
    public async Task Setup_Post_WhenNoUsersYet_CreatesFirstAdmin()
    {
        var identity = new Mock<IIdentityClient>();
        identity.Setup(i => i.AnyAsync()).ReturnsAsync(false);
        identity.Setup(i => i.CreateFirstAdminAsync("Owner", "owner@x.com", "secret123"))
            .ReturnsAsync(new User { Id = 1 });
        var (controller, _) = MakeController(identity);

        var result = await controller.Setup(new SetupModel { FullName = "Owner", Email = "owner@x.com", Password = "secret123" });

        Assert.IsType<RedirectToActionResult>(result);
        identity.Verify(i => i.CreateFirstAdminAsync("Owner", "owner@x.com", "secret123"), Times.Once);
    }
}

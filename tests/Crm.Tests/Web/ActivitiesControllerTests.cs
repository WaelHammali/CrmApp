using System.Reflection;
using System.Security.Claims;
using CrmApp.Controllers;
using CrmApp.Models;
using CrmApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;

namespace Crm.Tests.Web;

public class ActivitiesControllerTests
{
    private readonly Mock<ICrmClient> _crm = new();
    private readonly Mock<IIdentityClient> _identity = new();

    private ActivitiesController As(int userId, string role)
    {
        var http = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, userId.ToString()), new Claim(ClaimTypes.Role, role)], "Test"))
        };
        return new ActivitiesController(_crm.Object, _identity.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = http },
            TempData = new TempDataDictionary(http, Mock.Of<ITempDataProvider>())
        };
    }

    [Theory]
    [InlineData("Create")]
    [InlineData("Edit")]
    public void OnlyAdminsAndViceAdmins_CanCreateOrEdit(string action)
    {
        var methods = typeof(ActivitiesController).GetMethods().Where(m => m.Name == action).ToList();
        Assert.Equal(2, methods.Count);
        Assert.All(methods, m => Assert.Equal("Admin,ViceAdmin", m.GetCustomAttribute<AuthorizeAttribute>()?.Roles));
    }

    [Theory]
    [InlineData(2, Roles.User, true)]
    [InlineData(3, Roles.User, false)]
    [InlineData(3, Roles.ViceAdmin, true)]
    [InlineData(3, Roles.Admin, true)]
    public async Task Complete_IsAllowedForTheAssigneeAndManagers(int userId, string role, bool allowed)
    {
        _crm.Setup(c => c.GetActivityAsync(7)).ReturnsAsync(new Activity { Id = 7, AssignedToId = 2, Subject = "Call" });

        var result = await As(userId, role).Complete(7, "Done, client is happy");

        if (!allowed) Assert.IsType<ForbidResult>(result);
        _crm.Verify(c => c.CompleteActivityAsync(7), Times.Exactly(allowed ? 1 : 0));
        _crm.Verify(c => c.AddCommentAsync(7, "Done, client is happy"), Times.Exactly(allowed ? 1 : 0));
    }

    [Fact]
    public async Task AnyUser_CanCommentOnSomeoneElsesTask()
    {
        _crm.Setup(c => c.GetActivityAsync(7)).ReturnsAsync(new Activity { Id = 7, AssignedToId = 2 });

        await As(3, Roles.User).Comment(7, "I can help");

        _crm.Verify(c => c.AddCommentAsync(7, "I can help"), Times.Once);
    }

    [Fact]
    public async Task Create_GivesEachChosenPersonTheirOwnTask()
    {
        var assigned = new List<int>();
        _crm.Setup(c => c.GetClientAsync(1)).ReturnsAsync(new Client { Id = 1 });
        _crm.Setup(c => c.AddActivityAsync(It.IsAny<Activity>())).Callback((Activity a) => assigned.Add(a.AssignedToId)).ReturnsAsync(new Activity());
        _identity.Setup(i => i.GetAllAsync()).ReturnsAsync([new User { Id = 2 }, new User { Id = 3 }, new User { Id = 4 }]);

        await As(1, Roles.ViceAdmin).Create(new Activity { ClientId = 1, Subject = "Call" }, [2, 4]);

        Assert.Equal([2, 4], assigned);
    }
}

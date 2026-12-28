using System.Security.Claims;
using CrmApp.Controllers;
using CrmApp.Models;
using CrmApp.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Crm.Tests.Web;

public class HomeControllerTests
{
    private static HomeController MakeController(Mock<ICrmClient> crm, Mock<IAuditClient> audit, string role = Roles.User)
    {
        var controller = new HomeController(crm.Object, audit.Object);
        var httpContext = new DefaultHttpContext();
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "42"),
            new Claim(ClaimTypes.Name, "Alice Admin"),
            new Claim(ClaimTypes.Role, role),
        }, "Test"));
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
        return controller;
    }

    private static Mock<ICrmClient> MakeCrmMock()
    {
        var crm = new Mock<ICrmClient>();
        crm.Setup(c => c.StatsAsync()).ReturnsAsync(new CrmClient.DashboardStats(3, 5));
        crm.Setup(c => c.OpportunityTotalsAsync()).ReturnsAsync(new List<CrmClient.StageTotal>
        {
            new("Won", 2, 1000m),
        });
        crm.Setup(c => c.OpenActivitiesAsync(42)).ReturnsAsync(new List<Activity>
        {
            new() { Id = 1, Subject = "Follow up" },
        });
        return crm;
    }

    [Fact]
    public async Task Index_FillsAssignedNameFromCurrentUser_AndComposesTotals()
    {
        var crm = MakeCrmMock();
        var audit = new Mock<IAuditClient>();
        var controller = MakeController(crm, audit);

        var result = await controller.Index();

        var view = Assert.IsType<ViewResult>(result);
        var dashboard = Assert.IsType<Dashboard>(view.Model);
        Assert.Equal(3, dashboard.Stats.Clients);
        Assert.Equal(5, dashboard.Stats.Contacts);
        Assert.Single(dashboard.Stages);
        Assert.Equal("Won", dashboard.Stages[0].Stage);
        var tasks = dashboard.MyTasks.ToList();
        Assert.Single(tasks);
        Assert.Equal("Alice Admin", tasks[0].AssignedName);
    }

    [Fact]
    public async Task Index_WhenSignedOut_ShowsLandingPageWithoutLoadingData()
    {
        var crm = new Mock<ICrmClient>(MockBehavior.Strict);
        var controller = MakeController(crm, new Mock<IAuditClient>());
        controller.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity());

        var view = Assert.IsType<ViewResult>(await controller.Index());

        Assert.Equal("Landing", view.ViewName);
    }

    [Fact]
    public async Task Index_AsNonAdmin_DoesNotFetchRecentActivity()
    {
        var crm = MakeCrmMock();
        var audit = new Mock<IAuditClient>();
        var controller = MakeController(crm, audit, role: Roles.User);

        var result = await controller.Index();

        var dashboard = Assert.IsType<Dashboard>(((ViewResult)result).Model);
        Assert.Empty(dashboard.RecentActivity);
        audit.Verify(a => a.SearchAsync(It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<DateTime?>(), It.IsAny<DateTime?>(), It.IsAny<bool?>()), Times.Never);
    }

    [Fact]
    public async Task Index_AsAdmin_FetchesRecentActivity()
    {
        var crm = MakeCrmMock();
        var entries = new List<AuditLogEntry> { new(1, "login", "a@x.com", 1, "User", "1", true, null, DateTime.UtcNow) };
        var audit = new Mock<IAuditClient>();
        audit.Setup(a => a.SearchAsync(null, null, null, null, null)).ReturnsAsync(entries);
        var controller = MakeController(crm, audit, role: Roles.Admin);

        var result = await controller.Index();

        var dashboard = Assert.IsType<Dashboard>(((ViewResult)result).Model);
        Assert.Single(dashboard.RecentActivity);
    }
}

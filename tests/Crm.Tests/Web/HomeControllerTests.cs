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
    [Fact]
    public async Task Index_FillsAssignedNameFromCurrentUser_AndComposesTotals()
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

        var controller = new HomeController(crm.Object);
        var httpContext = new DefaultHttpContext();
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "42"),
            new Claim(ClaimTypes.Name, "Alice Admin"),
        }, "Test"));
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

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
}

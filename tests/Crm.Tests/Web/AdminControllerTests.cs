using CrmApp.Controllers;
using CrmApp.Models;
using CrmApp.Services;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Crm.Tests.Web;

public class AdminControllerTests
{
    [Fact]
    public async Task Audit_WithToDate_IncludesTheWholeDay()
    {
        var audit = new Mock<IAuditClient>();
        DateTime? capturedTo = null;
        audit.Setup(a => a.SearchAsync(null, null, null, It.IsAny<DateTime?>(), null))
            .Callback<string?, string?, DateTime?, DateTime?, bool?>((_, _, _, to, _) => capturedTo = to)
            .ReturnsAsync(new List<AuditLogEntry>());
        var controller = new AdminController(audit.Object, Mock.Of<IHealthClient>());

        await controller.Audit(new AuditSearchForm { To = new DateTime(2026, 1, 1) });

        Assert.Equal(new DateTime(2026, 1, 2), capturedTo);
    }

    [Fact]
    public async Task Audit_ReturnsEntriesFromClient()
    {
        var entries = new List<AuditLogEntry> { new(1, "login", "a@x.com", 1, "User", "1", true, null, DateTime.UtcNow) };
        var audit = new Mock<IAuditClient>();
        audit.Setup(a => a.SearchAsync(It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<DateTime?>(), It.IsAny<DateTime?>(), It.IsAny<bool?>()))
            .ReturnsAsync(entries);
        var controller = new AdminController(audit.Object, Mock.Of<IHealthClient>());

        var result = await controller.Audit(new AuditSearchForm());

        var view = Assert.IsType<ViewResult>(result);
        Assert.Same(entries, view.Model);
    }

    [Fact]
    public async Task Health_ReturnsStatusesFromClient()
    {
        var statuses = new List<ServiceHealth> { new("identity", true, "healthy"), new("crm", false, "timeout") };
        var health = new Mock<IHealthClient>();
        health.Setup(h => h.CheckAllAsync()).ReturnsAsync(statuses);
        var controller = new AdminController(Mock.Of<IAuditClient>(), health.Object);

        var result = await controller.Health();

        var view = Assert.IsType<ViewResult>(result);
        Assert.Same(statuses, view.Model);
    }
}

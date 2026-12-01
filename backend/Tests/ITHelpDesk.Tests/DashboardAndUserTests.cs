using ITHelpDesk.Enums;
using ITHelpDesk.ViewModels;

namespace ITHelpDesk.Tests;

public class DashboardAndUserTests
{
    [Fact]
    public async Task Dashboard_ComputesExactCounts_RoleScoping_ChartData_And_ExcludesDeletedTickets()
    {
        await using var harness = await TestServiceHarness.CreateAsync();
        var admin = await harness.CreateUserAsync("admin@company.test", "Admin", AppRoles.Admin);
        var emp1 = await harness.CreateUserAsync("emp1@company.test", "Employee 1", AppRoles.Employee);
        var emp2 = await harness.CreateUserAsync("emp2@company.test", "Employee 2", AppRoles.Employee);
        var tech1 = await harness.CreateUserAsync("tech1@company.test", "Tech 1", AppRoles.Technician);

        var catId = (await harness.CategoryService.GetAllForSelectAsync()).First().Id;

        // Emp1 Open Critical ticket
        await harness.TicketService.CreateTicketAsync(new CreateTicketViewModel
        {
            Subject = "Database connection timeout",
            Description = "Production reporting queries timing out.",
            CategoryId = catId,
            Priority = TicketPriority.Critical
        }, emp1.Id);

        // Emp2 Assigned High ticket (assigned to Tech1)
        var t2 = (await harness.TicketService.CreateTicketAsync(new CreateTicketViewModel
        {
            Subject = "Wi-Fi drop in conference room",
            Description = "Access point drops connections every 10 minutes.",
            CategoryId = catId,
            Priority = TicketPriority.High
        }, emp2.Id)).Data!;
        await harness.AssignmentService.AssignOrReassignAsync(t2.Id, tech1.Id, null, admin.Id, AppRoles.Admin);

        // Soft-deleted ticket must be excluded everywhere
        var tDeleted = (await harness.TicketService.CreateTicketAsync(new CreateTicketViewModel
        {
            Subject = "Duplicate test request",
            Description = "Created accidentally by user.",
            CategoryId = catId,
            Priority = TicketPriority.Low
        }, emp1.Id)).Data!;
        await harness.TicketService.SoftDeleteTicketAsync(tDeleted.Id, admin.Id);

        // Admin sees all 2 active tickets + Technician Workload chart
        var adminDash = await harness.DashboardService.GetDashboardAsync(admin.Id, AppRoles.Admin);
        Assert.Equal(2, adminDash.TotalTickets);
        Assert.Equal(1, adminDash.OpenTickets);
        Assert.Equal(1, adminDash.AssignedTickets);
        Assert.Equal(1, adminDash.HighPriorityTickets);
        Assert.Equal(1, adminDash.CriticalTickets);
        Assert.NotNull(adminDash.Charts.TechnicianNames);
        Assert.Contains("Tech 1", adminDash.Charts.TechnicianNames!);

        // Employee 1 sees only their 1 active ticket (deleted excluded, Emp2 excluded)
        var emp1Dash = await harness.DashboardService.GetDashboardAsync(emp1.Id, AppRoles.Employee);
        Assert.Equal(1, emp1Dash.TotalTickets);
        Assert.Equal(1, emp1Dash.OpenTickets);
        Assert.Null(emp1Dash.Charts.TechnicianNames);

        // Tech 1 sees only their 1 assigned ticket
        var techDash = await harness.DashboardService.GetDashboardAsync(tech1.Id, AppRoles.Technician);
        Assert.Equal(1, techDash.TotalTickets);
        Assert.Equal(1, techDash.AssignedTickets);
    }

    [Fact]
    public async Task UserManagement_PreventsDisablingOrDemotingLastActiveAdministrator()
    {
        await using var harness = await TestServiceHarness.CreateAsync();
        var soleAdmin = await harness.CreateUserAsync("soleadmin@company.test", "Sole Admin", AppRoles.Admin);

        var deactivateLastAdmin = await harness.UserService.SetAccountStatusAsync(soleAdmin.Id, activate: false);
        Assert.False(deactivateLastAdmin.Succeeded);

        var demoteLastAdmin = await harness.UserService.ChangeUserRoleAsync(soleAdmin.Id, AppRoles.Employee);
        Assert.False(demoteLastAdmin.Succeeded);

        // Once a second active admin exists, deactivating the first is permitted
        var secondAdmin = await harness.CreateUserAsync("admin2@company.test", "Second Admin", AppRoles.Admin);
        Assert.NotNull(secondAdmin);

        var allowedDeactivate = await harness.UserService.SetAccountStatusAsync(soleAdmin.Id, activate: false);
        Assert.True(allowedDeactivate.Succeeded);
    }
}


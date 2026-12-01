using ITHelpDesk.Enums;
using ITHelpDesk.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace ITHelpDesk.Tests;

public class AssignmentPriorityStatusTests
{
    [Fact]
    public async Task Assignment_ValidatesRole_ActiveStatus_Authorization_And_ReassignmentHistory()
    {
        await using var harness = await TestServiceHarness.CreateAsync();
        var admin = await harness.CreateUserAsync("admin@company.test", "Admin One", AppRoles.Admin);
        var employee = await harness.CreateUserAsync("emp@company.test", "Employee One", AppRoles.Employee);
        var activeTech1 = await harness.CreateUserAsync("tech1@company.test", "Tech One", AppRoles.Technician, isActive: true);
        var activeTech2 = await harness.CreateUserAsync("tech2@company.test", "Tech Two", AppRoles.Technician, isActive: true);
        var inactiveTech = await harness.CreateUserAsync("tech3@company.test", "Inactive Tech", AppRoles.Technician, isActive: false);

        var catId = (await harness.CategoryService.GetAllForSelectAsync()).First().Id;
        var ticket = (await harness.TicketService.CreateTicketAsync(new CreateTicketViewModel
        {
            Subject = "VPN authentication failure",
            Description = "Cannot authenticate corporate VPN token.",
            CategoryId = catId,
            Priority = TicketPriority.High
        }, employee.Id)).Data!;

        // 1. Prevent unauthorized assignment by non-Admin
        var unauthorized = await harness.AssignmentService.AssignOrReassignAsync(ticket.Id, activeTech1.Id, null, employee.Id, AppRoles.Employee);
        Assert.True(unauthorized.IsForbidden);

        // 2. Reject invalid (non-Technician) user
        var nonTechAssign = await harness.AssignmentService.AssignOrReassignAsync(ticket.Id, employee.Id, null, admin.Id, AppRoles.Admin);
        Assert.False(nonTechAssign.Succeeded);

        // 3. Reject inactive technician
        var inactiveAssign = await harness.AssignmentService.AssignOrReassignAsync(ticket.Id, inactiveTech.Id, null, admin.Id, AppRoles.Admin);
        Assert.False(inactiveAssign.Succeeded);

        // 4. Valid initial assignment changes Open -> Assigned
        var validAssign = await harness.AssignmentService.AssignOrReassignAsync(ticket.Id, activeTech1.Id, "Initial triage", admin.Id, AppRoles.Admin);
        Assert.True(validAssign.Succeeded);

        var updated = await harness.Context.ActiveTickets.FirstAsync(t => t.Id == ticket.Id);
        Assert.Equal(TicketStatus.Assigned, updated.Status);
        Assert.Equal(activeTech1.Id, updated.AssignedToId);

        // 5. Reassignment preserves previous history and records previous -> new technician
        var reassign = await harness.AssignmentService.AssignOrReassignAsync(ticket.Id, activeTech2.Id, "Load balancing", admin.Id, AppRoles.Admin);
        Assert.True(reassign.Succeeded);

        var timeline = await harness.HistoryService.GetTicketTimelineAsync(ticket.Id);
        Assert.Contains(timeline, h => h.ActionType == TicketActionTypes.Assigned && h.NewValue == "Tech One");
        Assert.Contains(timeline, h => h.ActionType == TicketActionTypes.Reassigned && h.PreviousValue == "Tech One" && h.NewValue == "Tech Two");
    }

    [Fact]
    public async Task Priority_Updates_Validation_And_HistoryRecording()
    {
        await using var harness = await TestServiceHarness.CreateAsync();
        var admin = await harness.CreateUserAsync("admin@company.test", "Admin User", AppRoles.Admin);
        var emp = await harness.CreateUserAsync("emp@company.test", "Emp User", AppRoles.Employee);
        var catId = (await harness.CategoryService.GetAllForSelectAsync()).First().Id;

        var ticket = (await harness.TicketService.CreateTicketAsync(new CreateTicketViewModel
        {
            Subject = "Email sync delayed",
            Description = "Desktop Outlook takes 30 minutes to receive messages.",
            CategoryId = catId,
            Priority = TicketPriority.Low
        }, emp.Id)).Data!;

        // Reject invalid enum value
        var invalidPriority = await harness.PriorityService.UpdatePriorityAsync(ticket.Id, (TicketPriority)99, null, admin.Id, AppRoles.Admin);
        Assert.False(invalidPriority.Succeeded);

        // Valid priority update records history
        var validUpdate = await harness.PriorityService.UpdatePriorityAsync(ticket.Id, TicketPriority.Critical, "Executive mail outage", admin.Id, AppRoles.Admin);
        Assert.True(validUpdate.Succeeded);

        var timeline = await harness.HistoryService.GetTicketTimelineAsync(ticket.Id);
        Assert.Contains(timeline, h =>
            h.ActionType == TicketActionTypes.PriorityChanged &&
            h.PreviousValue == "Low" &&
            h.NewValue == "Critical" &&
            h.ChangedById == admin.Id);
    }

    [Fact]
    public async Task StatusTransitions_ResolutionNotesRequirement_Closure_Reopen_And_PreservedResolutions()
    {
        await using var harness = await TestServiceHarness.CreateAsync();
        var admin = await harness.CreateUserAsync("admin@company.test", "Admin", AppRoles.Admin);
        var emp = await harness.CreateUserAsync("emp@company.test", "Employee", AppRoles.Employee);
        var tech = await harness.CreateUserAsync("tech@company.test", "Technician", AppRoles.Technician);
        var catId = (await harness.CategoryService.GetAllForSelectAsync()).First().Id;

        var ticket = (await harness.TicketService.CreateTicketAsync(new CreateTicketViewModel
        {
            Subject = "Shared network printer offline",
            Description = "3rd floor printer shows offline on print server.",
            CategoryId = catId,
            Priority = TicketPriority.Medium
        }, emp.Id)).Data!;

        // Invalid transition: Open -> Resolved directly must fail
        var invalidOpenToResolved = await harness.StatusService.ChangeStatusAsync(ticket.Id, TicketStatus.Resolved, admin.Id, AppRoles.Admin, "Trying shortcut");
        Assert.False(invalidOpenToResolved.Succeeded);

        //Invalid transition: Open -> Closed must fail
        var invalidOpenToClosed = await harness.StatusService.CloseTicketAsync(ticket.Id, emp.Id, AppRoles.Employee);
        Assert.False(invalidOpenToClosed.Succeeded);

        // Assign -> In Progress
        await harness.AssignmentService.AssignOrReassignAsync(ticket.Id, tech.Id, null, admin.Id, AppRoles.Admin);
        var inProg = await harness.StatusService.StartProgressAsync(ticket.Id, tech.Id, AppRoles.Technician);
        Assert.True(inProg.Succeeded);

        // Required resolution notes check
        var missingNotes = await harness.ResolutionService.ResolveTicketAsync(new ResolveTicketViewModel
        {
            TicketId = ticket.Id,
            ResolutionSummary = "Fixed",
            ResolutionNotes = ""
        }, tech.Id, AppRoles.Technician);
        Assert.False(missingNotes.Succeeded);

        // First valid resolution
        var firstResolve = await harness.ResolutionService.ResolveTicketAsync(new ResolveTicketViewModel
        {
            TicketId = ticket.Id,
            ResolutionSummary = "Restarted print spooler service",
            ResolutionNotes = "Cleared stuck job queue and restarted Windows Print Spooler on PRN-03."
        }, tech.Id, AppRoles.Technician);
        Assert.True(firstResolve.Succeeded);

        // Employee closes ticket
        var closed = await harness.StatusService.CloseTicketAsync(ticket.Id, emp.Id, AppRoles.Employee);
        Assert.True(closed.Succeeded);

        // Reopen without reason fails
        var missingReason = await harness.StatusService.ReopenTicketAsync(ticket.Id, "", emp.Id, AppRoles.Employee);
        Assert.False(missingReason.Succeeded);

        // Reopen with valid reason succeeds
        var reopened = await harness.StatusService.ReopenTicketAsync(ticket.Id, "Printer went offline again after 2 hours.", emp.Id, AppRoles.Employee);
        Assert.True(reopened.Succeeded);

        // Reassign / confirm assignment -> In Progress -> Second resolution preserves BOTH resolution records!
        await harness.AssignmentService.AssignOrReassignAsync(ticket.Id, tech.Id, "Investigate NIC sleep setting", admin.Id, AppRoles.Admin);
        await harness.StatusService.StartProgressAsync(ticket.Id, tech.Id, AppRoles.Technician);
        var secondResolve = await harness.ResolutionService.ResolveTicketAsync(new ResolveTicketViewModel
        {
            TicketId = ticket.Id,
            ResolutionSummary = "Updated static IP and disabled NIC power saving",
            ResolutionNotes = "Reserved static DHCP lease and disabled deep sleep mode on printer NIC."
        }, tech.Id, AppRoles.Technician);
        Assert.True(secondResolve.Succeeded);

        var details = await harness.TicketService.GetTicketDetailsAsync(ticket.Id, emp.Id, AppRoles.Employee);
        Assert.Equal(2, details.Data!.Resolutions.Count);
    }
}


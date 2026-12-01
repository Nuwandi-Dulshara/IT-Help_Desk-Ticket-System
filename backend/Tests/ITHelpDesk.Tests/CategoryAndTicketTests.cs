using ITHelpDesk.Enums;
using ITHelpDesk.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace ITHelpDesk.Tests;

public class CategoryAndTicketTests
{
    [Fact]
    public async Task Category_Crud_DuplicateValidation_And_InUseDeletionProtection()
    {
        await using var harness = await TestServiceHarness.CreateAsync();
        var employee = await harness.CreateUserAsync("emp1@company.test", "Nimal Silva", AppRoles.Employee);

        // 1. Create Category
        var createRes = await harness.CategoryService.CreateAsync(new CategoryFormViewModel
        {
            Name = "Cloud Services",
            Description = "Azure and GCP cloud resources"
        });
        Assert.True(createRes.Succeeded);
        Assert.NotNull(createRes.Data);
        int categoryId = createRes.Data!.Id;

        // 2. Duplicate Category Validation (case-insensitive)
        var dupRes = await harness.CategoryService.CreateAsync(new CategoryFormViewModel
        {
            Name = "cloud services",
            Description = "Duplicate attempt"
        });
        Assert.False(dupRes.Succeeded);

        // 3. Update Category
        var updateRes = await harness.CategoryService.UpdateAsync(new CategoryFormViewModel
        {
            Id = categoryId,
            Name = "Cloud Infrastructure",
            Description = "Updated description"
        });
        Assert.True(updateRes.Succeeded);
        var updated = await harness.CategoryService.GetByIdAsync(categoryId);
        Assert.Equal("Cloud Infrastructure", updated!.Name);
        Assert.NotNull(updated.UpdatedAt);

        // 4. Prevent Deletion When Category Is In Use
        var ticketRes = await harness.TicketService.CreateTicketAsync(new CreateTicketViewModel
        {
            Subject = "Cloud VM unreachable",
            Description = "Unable to SSH into staging instance since morning.",
            CategoryId = categoryId,
            Priority = TicketPriority.High
        }, employee.Id);
        Assert.True(ticketRes.Succeeded);

        var blockedDelete = await harness.CategoryService.DeleteAsync(categoryId);
        Assert.False(blockedDelete.Succeeded);

        // 5. Delete Unused Category Succeeds
        var tempCategory = await harness.CategoryService.CreateAsync(new CategoryFormViewModel
        {
            Name = "Temporary Category"
        });
        var allowedDelete = await harness.CategoryService.DeleteAsync(tempCategory.Data!.Id);
        Assert.True(allowedDelete.Succeeded);
    }

    [Fact]
    public async Task Ticket_Create_Edit_OwnershipRestrictions_Search_Filter_Pagination_And_SoftDelete()
    {
        await using var harness = await TestServiceHarness.CreateAsync();
        var admin = await harness.CreateUserAsync("admin@company.test", "Admin User", AppRoles.Admin);
        var empA = await harness.CreateUserAsync("empA@company.test", "Alice Employee", AppRoles.Employee);
        var empB = await harness.CreateUserAsync("empB@company.test", "Bob Employee", AppRoles.Employee);
        var tech = await harness.CreateUserAsync("tech@company.test", "Thilina Tech", AppRoles.Technician);

        var categories = await harness.CategoryService.GetAllForSelectAsync();
        int hardwareId = categories.First(c => c.Name == "Hardware").Id;
        int softwareId = categories.First(c => c.Name == "Software").Id;

        // Create tickets for pagination & filtering
        var t1 = (await harness.TicketService.CreateTicketAsync(new CreateTicketViewModel
        {
            Subject = "Laptop keyboard broken",
            Description = "Several keys on my ThinkPad stopped responding.",
            CategoryId = hardwareId,
            Priority = TicketPriority.High
        }, empA.Id)).Data!;

        var t2 = (await harness.TicketService.CreateTicketAsync(new CreateTicketViewModel
        {
            Subject = "ERP application crash on export",
            Description = "Exporting monthly finance report crashes desktop client.",
            CategoryId = softwareId,
            Priority = TicketPriority.Critical
        }, empB.Id)).Data!;

        Assert.Equal(TicketStatus.Open, t1.Status);

        // Ownership check: EmpB cannot view or edit EmpA's ticket
        var forbiddenView = await harness.TicketService.GetTicketDetailsAsync(t1.Id, empB.Id, AppRoles.Employee);
        Assert.True(forbiddenView.IsForbidden);

        var forbiddenEdit = await harness.TicketService.UpdateTicketAsync(new EditTicketViewModel
        {
            Id = t1.Id,
            Subject = "Unauthorized change",
            Description = "Attempting unauthorized edit.",
            CategoryId = hardwareId,
            Priority = TicketPriority.Low
        }, empB.Id, AppRoles.Employee);
        Assert.True(forbiddenEdit.IsForbidden);

        // EmpA can edit own Open ticket
        var validEdit = await harness.TicketService.UpdateTicketAsync(new EditTicketViewModel
        {
            Id = t1.Id,
            Subject = "Laptop keyboard and trackpad broken",
            Description = "Both keyboard and trackpad stopped working after dock disconnect.",
            CategoryId = hardwareId,
            Priority = TicketPriority.High
        }, empA.Id, AppRoles.Employee);
        Assert.True(validEdit.Succeeded);

        // Once assigned, EmpA can no longer edit ticket
        await harness.AssignmentService.AssignOrReassignAsync(t1.Id, tech.Id, "Check hardware dock", admin.Id, AppRoles.Admin);
        var blockedNonOpenEdit = await harness.TicketService.UpdateTicketAsync(new EditTicketViewModel
        {
            Id = t1.Id,
            Subject = "Late edit attempt",
            Description = "Should be rejected because ticket is Assigned.",
            CategoryId = hardwareId,
            Priority = TicketPriority.High
        }, empA.Id, AppRoles.Employee);
        Assert.True(blockedNonOpenEdit.IsForbidden);

        // Search, Filter & Pagination
        var searchRes = await harness.TicketService.GetAllTicketsAsync(new TicketFilterViewModel { Search = "ERP" });
        Assert.Single(searchRes.Tickets.Items);
        Assert.Equal(t2.Id, searchRes.Tickets.Items[0].Id);

        var pagedRes = await harness.TicketService.GetAllTicketsAsync(new TicketFilterViewModel { Page = 1 }, pageSize: 1);
        Assert.Equal(2, pagedRes.Tickets.TotalCount);
        Assert.Equal(2, pagedRes.Tickets.TotalPages);
        Assert.Single(pagedRes.Tickets.Items);

        // Soft Delete preserves history and excludes from active lists
        var delRes = await harness.TicketService.SoftDeleteTicketAsync(t2.Id, admin.Id);
        Assert.True(delRes.Succeeded);

        var afterDeleteList = await harness.TicketService.GetAllTicketsAsync(new TicketFilterViewModel());
        Assert.Single(afterDeleteList.Tickets.Items);

        var rawDeletedTicket = await harness.Context.Tickets.Include(t => t.History).FirstAsync(t => t.Id == t2.Id);
        Assert.True(rawDeletedTicket.IsDeleted);
        Assert.Contains(rawDeletedTicket.History, h => h.ActionType == TicketActionTypes.Deleted);
    }
}


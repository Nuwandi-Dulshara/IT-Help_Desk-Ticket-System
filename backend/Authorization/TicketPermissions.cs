using ITHelpDesk.Enums;
using ITHelpDesk.Models;

namespace ITHelpDesk.Authorization;

public static class TicketPermissions
{
    public static bool CanViewTicket(Ticket ticket, string userId, string role)
    {
        if (ticket.IsDeleted)
        {
            return false;
        }

        if (role == AppRoles.Admin)
        {
            return true;
        }

        if (role == AppRoles.Technician)
        {
            return ticket.AssignedToId == userId || ticket.CreatedById == userId;
        }

        return ticket.CreatedById == userId;
    }

    public static bool CanEditTicket(Ticket ticket, string userId, string role)
    {
        if (ticket.IsDeleted)
        {
            return false;
        }

        if (role == AppRoles.Admin)
        {
            return ticket.Status != TicketStatus.Closed;
        }

        // Employees (and creators) can edit permitted fields in their own Open tickets
        return ticket.CreatedById == userId && ticket.Status == TicketStatus.Open;
    }

    public static bool CanResolveTicket(Ticket ticket, string userId, string role)
    {
        if (ticket.IsDeleted || ticket.Status != TicketStatus.InProgress)
        {
            return false;
        }

        return role == AppRoles.Admin
               || (role == AppRoles.Technician && ticket.AssignedToId == userId);
    }

    public static bool CanStartProgress(Ticket ticket, string userId, string role)
    {
        if (ticket.IsDeleted || ticket.Status != TicketStatus.Assigned)
        {
            return false;
        }

        return role == AppRoles.Admin
               || (role == AppRoles.Technician && ticket.AssignedToId == userId);
    }

    public static bool CanCloseTicket(Ticket ticket, string userId, string role)
    {
        if (ticket.IsDeleted || ticket.Status != TicketStatus.Resolved)
        {
            return false;
        }

        return role == AppRoles.Admin || ticket.CreatedById == userId;
    }

    public static bool CanReopenTicket(Ticket ticket, string userId, string role)
    {
        if (ticket.IsDeleted || (ticket.Status != TicketStatus.Resolved && ticket.Status != TicketStatus.Closed))
        {
            return false;
        }

        return role == AppRoles.Admin || ticket.CreatedById == userId;
    }

    public static IReadOnlyList<TicketStatus> GetAllowedNextStatuses(Ticket ticket, string userId, string role)
    {
        if (ticket.IsDeleted)
        {
            return [];
        }

        var allowed = new List<TicketStatus>();

        switch (ticket.Status)
        {
            case TicketStatus.Open:
                // Open -> Assigned happens via Assign Ticket (requires selecting active technician)
                if (role == AppRoles.Admin && !string.IsNullOrEmpty(ticket.AssignedToId))
                {
                    allowed.Add(TicketStatus.Assigned);
                }
                break;

            case TicketStatus.Assigned:
                if (role == AppRoles.Admin || (role == AppRoles.Technician && ticket.AssignedToId == userId))
                {
                    allowed.Add(TicketStatus.InProgress);
                }
                break;

            case TicketStatus.InProgress:
                if (role == AppRoles.Admin || (role == AppRoles.Technician && ticket.AssignedToId == userId))
                {
                    allowed.Add(TicketStatus.Resolved);
                }
                break;

            case TicketStatus.Resolved:
                if (role == AppRoles.Admin || ticket.CreatedById == userId)
                {
                    allowed.Add(TicketStatus.Closed);
                    allowed.Add(TicketStatus.Reopened);
                }
                break;

            case TicketStatus.Closed:
                if (role == AppRoles.Admin || ticket.CreatedById == userId)
                {
                    allowed.Add(TicketStatus.Reopened);
                }
                break;

            case TicketStatus.Reopened:
                if (role == AppRoles.Admin && !string.IsNullOrEmpty(ticket.AssignedToId))
                {
                    allowed.Add(TicketStatus.Assigned);
                }
                break;
        }

        return allowed;
    }

    public static bool IsValidTransition(TicketStatus from, TicketStatus to) => (from, to) switch
    {
        (TicketStatus.Open, TicketStatus.Assigned) => true,
        (TicketStatus.Assigned, TicketStatus.InProgress) => true,
        (TicketStatus.InProgress, TicketStatus.Resolved) => true,
        (TicketStatus.Resolved, TicketStatus.Closed) => true,
        (TicketStatus.Resolved, TicketStatus.Reopened) => true,
        (TicketStatus.Closed, TicketStatus.Reopened) => true,
        (TicketStatus.Reopened, TicketStatus.Assigned) => true,
        _ => false
    };
}


namespace ITHelpDesk.Enums;

public static class AppRoles
{
    public const string Admin = "Admin";
    public const string Technician = "Technician";
    public const string Employee = "Employee";

    public static readonly string[] All = [Admin, Technician, Employee];
}

public static class TicketActionTypes
{
    public const string Created = "Ticket Created";
    public const string Updated = "Ticket Updated";
    public const string Assigned = "Initial Assignment";
    public const string Reassigned = "Technician Reassigned";
    public const string PriorityChanged = "Priority Changed";
    public const string StatusChanged = "Status Changed";
    public const string Resolved = "Ticket Resolved";
    public const string Closed = "Ticket Closed";
    public const string Reopened = "Ticket Reopened";
    public const string Deleted = "Ticket Deleted";
}


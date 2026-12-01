namespace ITHelpDesk.Authentication;

public class SeedAccountEntry
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
}

public class SeedAccountsOptions
{
    public const string SectionName = "SeedAccounts";

    public SeedAccountEntry? Admin { get; set; }
    public SeedAccountEntry? Technician { get; set; }
    public SeedAccountEntry? Employee { get; set; }
}


namespace Animal_Spa.Models;

public sealed record AccountProfile(long Id, string FullName, string Phone, string Status, string? Role)
{
    public string DisplayName => $"{FullName} · {Phone} · #{Id}";
}

public sealed record AccountProfilePage(AccountProfile[] Items, string? NextCursor);
public sealed record CustomerRegistration(long CustomerId);
public sealed record StaffAccount(long StaffId);
public sealed record ActivationCode(string ActivationToken);

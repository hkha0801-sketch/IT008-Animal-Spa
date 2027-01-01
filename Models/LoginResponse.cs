using System;

namespace Animal_Spa.Models
{
    public sealed record LoginResponse(
        string AccessToken,
        string TokenType,
        DateTimeOffset ExpiresAtUtc,
        string Role,
        LoginUser User);

    public sealed record LoginUser(long Id, string FullName, string Phone);
}

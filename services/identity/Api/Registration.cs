namespace Ayence.Identity.Api;

public sealed record RegistrationOptions
{
    public string Mode { get; init; } = "open";
    public string Allowlist { get; init; } = "";

    public bool Open => !Mode.Equals("closed", StringComparison.OrdinalIgnoreCase);

    public bool Allows(string? email)
    {
        if (!Open) return false;
        if (!Mode.Equals("allowlist", StringComparison.OrdinalIgnoreCase)) return true;
        var wanted = (email ?? "").Trim();
        return wanted.Length > 0 && Allowlist.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Any(e => e.Equals(wanted, StringComparison.OrdinalIgnoreCase));
    }

    public static IResult Refused() => Results.Json(new { code = "registration_closed", message = "Registration is closed." }, statusCode: StatusCodes.Status403Forbidden);
}

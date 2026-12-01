using Microsoft.AspNetCore.Identity;

namespace Ayence.Identity.Domain;

public sealed class AppUser : IdentityUser<Guid>
{
    public string DisplayName { get; set; } = "";
    public string Plan { get; set; } = "free";
    public DateTimeOffset CreatedAt { get; set; }
    public string? AcceptedTermsVersion { get; set; }
    public DateTimeOffset? AcceptedTermsAt { get; set; }
    public string? Domain { get; set; }
    public string? Field { get; set; }
    public string? School { get; set; }
    public DateTimeOffset? OnboardedAt { get; set; }
    public DateTimeOffset? PasswordChangedAt { get; set; }
}

public sealed class AiConnection
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public required string Name { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? LastUsedAt { get; set; }
    public string? Client { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
    public bool IsActive(DateTimeOffset now) => RevokedAt is null && ExpiresAt > now;
}

public sealed class RefreshToken
{
    public long Id { get; set; }
    public Guid UserId { get; set; }
    public required string TokenHash { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? LastUsedAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
    public string? ReplacedByHash { get; set; }
    public string? Ip { get; set; }
    public string? UserAgent { get; set; }
    public bool IsActive(DateTimeOffset now) => RevokedAt is null && ExpiresAt > now;
}

public sealed class AuthEvent
{
    public long Id { get; set; }
    public Guid? UserId { get; set; }
    public required string Kind { get; set; }
    public string? Detail { get; set; }
    public string? Ip { get; set; }
    public string? UserAgent { get; set; }
    public DateTimeOffset At { get; set; }
}

public static class AuthEventKinds
{
    public const string Register = "register";
    public const string Login = "login";
    public const string LoginFailed = "login_failed";
    public const string LoginLocked = "login_locked";
    public const string Refresh = "refresh";
    public const string RefreshReuse = "refresh_reuse";
    public const string Logout = "logout";
    public const string PasswordChanged = "password_changed";
    public const string EmailChanged = "email_changed";
    public const string ProfileChanged = "profile_changed";
    public const string SessionRevoked = "session_revoked";
    public const string SessionsRevoked = "sessions_revoked";
    public const string AccountDeleted = "account_deleted";
    public const string PasswordResetRequested = "password_reset_requested";
    public const string PasswordReset = "password_reset";
    public const string EmailVerified = "email_verified";
    public const string GoogleLinked = "google_linked";
    public const string TermsAccepted = "terms_accepted";
    public const string ConnectionCreated = "connection_created";
    public const string ConnectionRevoked = "connection_revoked";
}

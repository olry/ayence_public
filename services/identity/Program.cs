using Ayence.Identity.Api;
using Ayence.Identity.Domain;
using Ayence.Identity.Mail;
using Ayence.Identity.Persistence;
using Ayence.Identity.Security;
using Ayence.Messaging;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults("identity");
builder.AddPostgres<IdentityDb>("Identity");

builder.Services.AddIdentityCore<AppUser>(o =>
    {
        o.User.RequireUniqueEmail = true;
        o.Password.RequiredLength = 10;
        o.Password.RequireDigit = false;
        o.Password.RequireNonAlphanumeric = false;
        o.Password.RequireUppercase = false;
        o.Password.RequireLowercase = false;
        o.Lockout.MaxFailedAccessAttempts = 5;
        o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        o.Lockout.AllowedForNewUsers = true;
    })
    .AddRoles<IdentityRole<Guid>>()
    .AddEntityFrameworkStores<IdentityDb>()
    .AddSignInManager()
    .AddDefaultTokenProviders();
builder.Services.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = TimeSpan.FromHours(2));

var jwt = builder.Configuration.GetOptions<JwtOptions>("Jwt");
var keys = new SigningKeys(builder.Configuration, builder.Environment);
builder.Services.AddSingleton(jwt);
builder.Services.AddSingleton(keys);
builder.Services.AddSingleton<TokenService>();
builder.Services.AddSingleton<DummyPassword>();
builder.Services.AddSingleton(builder.Configuration.GetOptions<CookieOptionsConfig>("Cookie"));
builder.Services.AddSingleton(builder.Configuration.GetOptions<BreachCheckOptions>("Passwords"));
builder.Services.AddSingleton(builder.Configuration.GetOptions<AppOptions>("App"));
builder.Services.AddSingleton(builder.Configuration.GetOptions<RegistrationOptions>("Identity:Registration"));
builder.Services.AddMemoryCache();
var mailOptions = builder.Configuration.GetOptions<MailOptions>("Mail");
builder.Services.AddSingleton(mailOptions);
if (mailOptions.Provider.Equals("smtp", StringComparison.OrdinalIgnoreCase)) builder.Services.AddSingleton<IEmailSender, SmtpEmailSender>();
else builder.Services.AddSingleton<IEmailSender, FileEmailSender>();
var captchaOptions = builder.Configuration.GetOptions<CaptchaOptions>("Captcha");
builder.Services.AddSingleton(captchaOptions);
if (captchaOptions.Provider.Equals("turnstile", StringComparison.OrdinalIgnoreCase))
    builder.Services.AddHttpClient<ICaptcha, TurnstileCaptcha>(c => c.BaseAddress = new Uri("https://challenges.cloudflare.com/"));
else builder.Services.AddSingleton<ICaptcha, NoCaptcha>();
builder.Services.AddSingleton(builder.Configuration.GetOptions<GoogleOptions>("Google"));
builder.Services.AddHttpClient<IGoogleTokens, GoogleTokens>(c => c.BaseAddress = new Uri("https://oauth2.googleapis.com/"));
builder.Services.AddDataProtection();
builder.Services.AddHttpClient<BreachedPasswords>(c =>
{
    c.BaseAddress = new Uri("https://api.pwnedpasswords.com/");
    c.DefaultRequestHeaders.Add("Add-Padding", "true");
    c.DefaultRequestHeaders.UserAgent.ParseAdd("Ayence-Identity");
});

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.MapInboundClaims = false;
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidIssuer = jwt.Issuer,
        ValidAudience = jwt.Audience,
        IssuerSigningKeys = keys.ValidationKeys,
        ClockSkew = TimeSpan.FromSeconds(30),
    };
});
builder.Services.AddAuthorization();
builder.Services.AddMessaging<IdentityDb>(builder.Configuration);
builder.Services.AddHostedService<TokenPruner>();

var app = builder.Build();
await app.MigrateAsync<IdentityDb>();

app.UseServiceDefaults();
app.UseAuthentication();
app.UseAuthorization();
app.MapAuthApi();
app.MapAccountApi();
app.MapRecoveryApi();
app.MapGoogleApi();

app.Run();

public partial class Program { }

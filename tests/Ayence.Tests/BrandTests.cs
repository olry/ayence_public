namespace Ayence.Tests;

public sealed class BrandTests : IdentityTest
{
    protected override void Configure(IWebHostBuilder b)
    {
        base.Configure(b);
        b.UseSetting("App:Name", "Studio");
    }

    [Fact]
    public async Task Mails_carry_the_deployments_name()
    {
        var c = Factory.CreateClient();
        var email = $"brand-{Guid.NewGuid():N}@example.com";
        var registered = await c.PostAsJsonAsync("/v1/register", new { email, password = "correct horse battery", displayName = "Sam", lang = "en" });
        Assert.Equal(HttpStatusCode.Created, registered.StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, await c.PostAsJsonAsync("/v1/password/forgot", new { email, lang = "fr" }).Status());

        Assert.Equal(2, Mail.Sent.Count);
        Assert.Equal("Confirm your email for Studio", Mail.Sent[0].Subject);
        Assert.Equal("Réinitialiser votre mot de passe Studio", Mail.Sent[1].Subject);
        Assert.All(Mail.Sent, m => Assert.DoesNotContain("Ayence", m.Subject + m.Body));
    }
}

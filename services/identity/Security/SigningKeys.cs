using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;

namespace Ayence.Identity.Security;

public sealed class SigningKeys
{
    public RsaSecurityKey Key { get; }
    public RsaSecurityKey? PreviousKey { get; }

    public IEnumerable<SecurityKey> ValidationKeys => PreviousKey is null ? [Key] : [Key, PreviousKey];

    public SigningKeys(IConfiguration config, IHostEnvironment env)
    {
        var path = config["Jwt:KeyPath"] ?? Path.Combine(env.ContentRootPath, "keys", "identity-signing.pem");
        var generate = env.IsDevelopment() || string.Equals(config["Jwt:GenerateKeyIfMissing"], "true", StringComparison.OrdinalIgnoreCase);
        Key = Load(path, generateIfMissing: generate);

        var previous = config["Jwt:PreviousKeyPath"];
        if (!string.IsNullOrEmpty(previous)) PreviousKey = Load(previous, generateIfMissing: false);
    }

    private static RsaSecurityKey Load(string path, bool generateIfMissing)
    {
        var rsa = RSA.Create();
        if (File.Exists(path))
        {
            rsa.ImportFromPem(File.ReadAllText(path));
        }
        else if (generateIfMissing)
        {
            rsa = RSA.Create(2048);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            try
            {
                using var f = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                using var w = new StreamWriter(f);
                w.Write(rsa.ExportRSAPrivateKeyPem());
            }
            catch (IOException) when (File.Exists(path))
            {
                rsa = RSA.Create();
                rsa.ImportFromPem(File.ReadAllText(path));
            }
        }
        else
        {
            throw new InvalidOperationException($"No signing key at '{path}'. Provision Jwt:KeyPath before starting Identity in production.");
        }
        var key = new RsaSecurityKey(rsa);
        key.KeyId = Convert.ToBase64String(SHA256.HashData(rsa.ExportSubjectPublicKeyInfo()))[..16].Replace('+', '-').Replace('/', '_');
        return key;
    }

    public object Jwks() => new { keys = ValidationKeys.OfType<RsaSecurityKey>().Select(Describe).ToArray() };

    private static object Describe(RsaSecurityKey key)
    {
        var p = key.Rsa!.ExportParameters(false);
        return new { kty = "RSA", use = "sig", alg = "RS256", kid = key.KeyId, n = Base64UrlEncoder.Encode(p.Modulus), e = Base64UrlEncoder.Encode(p.Exponent) };
    }
}

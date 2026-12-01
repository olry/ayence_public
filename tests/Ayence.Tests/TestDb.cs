using Npgsql;
using StackExchange.Redis;

namespace Ayence.Tests;

public static class TestDb
{
    private static readonly string Admin =
        Environment.GetEnvironmentVariable("AYENCE_TEST_PG") ?? "Host=localhost;Database=postgres;Username=ayence;Password=ayence";

    private const string RedisConfig = "localhost:6379,abortConnect=false";

    public static Task<ConnectionMultiplexer> Redis() => ConnectionMultiplexer.ConnectAsync(RedisConfig);

    public static string ConnectionString(string dbName) =>
        new NpgsqlConnectionStringBuilder(Admin) { Database = dbName }.ConnectionString;

    public static string StreamName(string dbName) => $"test.{dbName}";

    public static void Drop(string dbName)
    {
        try
        {
            using var redis = ConnectionMultiplexer.Connect(RedisConfig);
            redis.GetDatabase().KeyDelete(StreamName(dbName));
        }
        catch { }
        try
        {
            using var conn = new NpgsqlConnection(Admin);
            conn.Open();
            using var cmd = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{dbName}\" WITH (FORCE)", conn);
            cmd.ExecuteNonQuery();
        }
        catch { }
    }
}

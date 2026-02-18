using Dapper;
using Npgsql;

namespace AspireMetrics.UrlShorten.Jobs;

public sealed class InitiateDatabase
    (NpgsqlDataSource dataSource)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await CreatedDatabase();
            await SeedDatabase();
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
        }
    }

    private async Task CreatedDatabase()
    {

        var db = "url-shorten";

        var sql = "SELECT COUNT(1) FROM pg_database WHERE datname = @dbName";

        await using var connection = await dataSource.OpenConnectionAsync();

        var exits = await connection.ExecuteScalarAsync<int>(sql, new {dbName = db});

        if(exits == 0)
        {
            sql = $"CREATE DATABASE {db}";
            await connection.ExecuteAsync(sql);
        }
    }

    private async Task SeedDatabase()
    {
        var sql = @"
            CREATE TABLE IF NOT EXISTS short_urls(
                id SERIAL PRIMARY KEY,
                code VARCHAR(10) UNIQUE NOT NULL,
                url TEXT NOT NULL
            );

            CREATE INDEX IF NOT EXISTS idx_code ON short_urls(code); 

            CREATE TABLE IF NOT EXISTS url_visits(
                id SERIAL PRIMARY KEY,
                code VARCHAR(10) NOT NULL,
                FOREIGN KEY (code) REFERENCES short_urls(code)
            );

            CREATE INDEX IF NOT EXISTS idx_visit_code ON url_visits(code);

        ";

        await using var connection = await dataSource.OpenConnectionAsync();

        await connection.ExecuteAsync(sql);
    }
}

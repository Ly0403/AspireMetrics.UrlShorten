using Dapper;
using Microsoft.Extensions.Caching.Distributed;
using Npgsql;
using System.Diagnostics.Metrics;

namespace AspireMetrics.UrlShorten.Services;

public sealed class ShortenService(NpgsqlDataSource dataSource, IDistributedCache cache)
{
    private const int MaxRetry = 3;
    private const int ShortUrlLength = 7;
    private const string CharList = "abcdefghijklmnopqrstuvxyz1234567890";

    private static readonly Meter Meter = new("Url.Shorten.Api");

    private static readonly Counter<int> RedirectCounts = Meter.CreateCounter<int>(
        "url.shorten.redirects",
        "The number of successful redirects");

    private static readonly Counter<int> FailureCounts = Meter.CreateCounter<int>(
        "url.shorten.failures",
        "The number of failed redirects");

    public async Task<string> CreateUrl(string url, CancellationToken cancellationToken)
    {
        var shortUrl = "";
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        for (int i = 0; i < MaxRetry; i++)
        {
            try
            {
                shortUrl = CreateShort();
                var sql = "INSERT INTO short_urls(code, url) VALUES(@code, @url)";
                await connection.ExecuteAsync(sql, new {code = shortUrl, url});
                await cache.SetStringAsync(shortUrl, url, cancellationToken);
                break;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                continue;
            }
        }

        return shortUrl;
    }
    public async Task<string?> GetUrl(string url, CancellationToken cancellationToken)
    {
        string? cacheValue = await cache.GetStringAsync(url, cancellationToken);

        if (cacheValue is not null)
        {
            RedirectCounts.Add(1);
            return cacheValue;
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);

        var sql = "SELECT url FROM short_urls WHERE code = @url";
        try
        {
            string? result = await connection.QuerySingleAsync<string?>(sql, new { url });

            if (result is not null)
            {
                sql = "INSERT INTO url_visits(code) VALUES(@code)";
                await connection.ExecuteAsync(sql, new { code = url });
                RedirectCounts.Add(1);
            }
            else
            {
                FailureCounts.Add(1);
            }


            return result;

        }
        catch(Exception ex)
        {
            Console.WriteLine(ex.Message);
            FailureCounts.Add(1);
            return null;
        }
    }

    private static string CreateShort()
    {
        var chars = Enumerable.Range(0, ShortUrlLength)
            .Select(_ => CharList[Random.Shared.Next(CharList.Length)])
            .ToArray();

        return new string(chars);
    }
}

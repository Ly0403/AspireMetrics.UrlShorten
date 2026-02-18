var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder
        .AddPostgres("postgres")
        .WithDataVolume()
        .AddDatabase("url-shorten");

var redis = builder.AddRedis("redis").WithDataVolume();

builder.AddProject<Projects.AspireMetrics_UrlShorten>("aspiremetrics-urlshorten")
    .WithReference(redis).WaitFor(redis)
    .WithReference(postgres).WaitFor(postgres);

builder.Build().Run();

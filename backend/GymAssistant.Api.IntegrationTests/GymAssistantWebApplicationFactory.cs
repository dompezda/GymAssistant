using GymAssistant.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Data.SqlClient;
public class GymAssistantWebApplicationFactory : WebApplicationFactory<Program>
{

    private readonly string _connectionString;
    public GymAssistantWebApplicationFactory(SqlServerFixture fixture)
    {
        var builder = new SqlConnectionStringBuilder(fixture.ConnectionString);

        builder.InitialCatalog = $"GymAssistant_Test_{Guid.NewGuid():N}";

        _connectionString = builder.ConnectionString;
    }

    // protected override void Dispose(bool disposing)
    // {
    //     try
    //     {
    //         if (disposing)
    //         {
    //             using var scope = Services.CreateScope();
    //             var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    //             db.Database.EnsureDeleted();
    //         }
    //     }
    //     finally
    //     {
    //         base.Dispose(disposing);
    //     }
    // }
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender, FakeEmailSender>();
        });
        builder.ConfigureServices((services) =>
        {            
           var dbContextDescriptor = services.SingleOrDefault(
                x => x.ServiceType ==
                    typeof(IDbContextOptionsConfiguration<AppDbContext>));

            if (dbContextDescriptor is not null)
            {
                services.Remove(dbContextDescriptor);
            }

            services.AddDbContext<AppDbContext>(options =>
            {
                options.UseSqlServer(this._connectionString);
            });
            
        });
    
    }
    protected override IHost CreateHost(IHostBuilder builder)
    {
        builder.ConfigureHostConfiguration((config) =>
        {
            var dictionary = new Dictionary<string, string?>
            {
                { "Frontend:Origin", "https://localhost:5173" },
                { "Jwt:Issuer", "https://localhost:5001" },
                { "Jwt:Audience", "https://localhost:5001" },
                { "Jwt:SigningKey", "jakiś-długi-testowy-klucz-minimum-32-bajty" },
            };
            
            config.AddInMemoryCollection(dictionary);
        });
        var host = base.CreateHost(builder);
        using var scope = host.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        dbContext.Database.Migrate();
        return host;
    }

    public HttpClient CreateTrustedClient(WebApplicationFactoryClientOptions? options = null)
    {
        var client = options is null
            ? CreateClient()
            : CreateClient(options);
        var configuration = Services.GetRequiredService<IConfiguration>();
        var origin = configuration["Frontend:Origin"]
            ?? throw new InvalidOperationException("Missing test frontend origin.");
        client.DefaultRequestHeaders.Add("Origin",origin);
        return client;
    }
}
using Testcontainers.MsSql;

public class SqlServerFixture : IAsyncLifetime
{

    public SqlServerFixture()
    {
        _container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();
    }
    public string ConnectionString => _container.GetConnectionString();
    private readonly MsSqlContainer _container;
    public async Task DisposeAsync()
    {
        await _container.DisposeAsync();
    }

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
    }
}
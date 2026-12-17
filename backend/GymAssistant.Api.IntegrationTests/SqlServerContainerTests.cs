using Testcontainers.MsSql;

public class SqlServerContainerTests
{
    [Fact]
    public async Task ShouldStartSqlServerContainer()
    {
        await using var container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

        await container.StartAsync();

        Assert.True(container.State ==
            DotNet.Testcontainers.Containers.TestcontainersStates.Running);
    }
}
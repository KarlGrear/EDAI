namespace EDAI.Tests.Data;

/// <summary>
/// Creates an isolated in-memory SQLite database per test. Dispose to release the connection.
/// </summary>
internal sealed class SqliteDbFixture : IDisposable
{
    private readonly SqliteConnection _connection;

    public SqliteDbFixture()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        Options = new DbContextOptionsBuilder<EdaiDbContext>()
            .UseSqlite(_connection)
            .Options;
        using var ctx = new EdaiDbContext(Options);
        ctx.Database.EnsureCreated();
    }

    public DbContextOptions<EdaiDbContext> Options { get; }

    public IDbContextFactory<EdaiDbContext> Factory => new TestFactory(Options);

    public void Dispose() => _connection.Dispose();

    private sealed class TestFactory : IDbContextFactory<EdaiDbContext>
    {
        private readonly DbContextOptions<EdaiDbContext> _opts;
        public TestFactory(DbContextOptions<EdaiDbContext> opts) => _opts = opts;
        public EdaiDbContext CreateDbContext() => new(_opts);
        public Task<EdaiDbContext> CreateDbContextAsync(CancellationToken _ = default)
            => Task.FromResult(new EdaiDbContext(_opts));
    }
}

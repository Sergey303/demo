using System.Data.Common;
using System.Globalization;

public sealed class Database(string connectionString)
{
    public async Task<DbConnection> Open()
    {
        Type type = Type.GetType("Npgsql.NpgsqlConnection, Npgsql", throwOnError: true)!;
        var connection = (DbConnection)Activator.CreateInstance(type, connectionString)!;
        try { await connection.OpenAsync(); return connection; }
        catch { await connection.DisposeAsync(); throw; }
    }

    public async Task Migrate()
    {
        await using var conn = await Open();
        await using var unit = new Sql(conn, await conn.BeginTransactionAsync());
        await unit.Exec("SELECT pg_advisory_xact_lock(180001)");
        foreach (var file in Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "sql"), "00*.sql").Order())
            await unit.Exec(await File.ReadAllTextAsync(file));
        await unit.Commit();
    }
}

public sealed class Sql(DbConnection connection, DbTransaction? transaction = null) : IAsyncDisposable
{
    DbCommand Command(string query, (string Name, object? Value)[] values)
    {
        var cmd = connection.CreateCommand();
        cmd.Transaction = transaction;
        cmd.CommandText = query;
        cmd.CommandTimeout = 5;
        foreach (var (name, value) in values)
        {
            var parameter = cmd.CreateParameter();
            parameter.ParameterName = name;
            parameter.Value = value ?? DBNull.Value;
            cmd.Parameters.Add(parameter);
        }
        return cmd;
    }
    public async Task<int> Exec(string query, params (string, object?)[] values)
    {
        await using var cmd = Command(query, values);
        return await cmd.ExecuteNonQueryAsync();
    }
    public async Task<List<T>> Read<T>(string query, Func<DbDataReader, T> map, params (string, object?)[] values)
    {
        await using var cmd = Command(query, values);
        await using var reader = await cmd.ExecuteReaderAsync();
        var rows = new List<T>();
        while (await reader.ReadAsync()) rows.Add(map(reader));
        return rows;
    }
    public async Task<bool> Exists(string query, params (string, object?)[] values) =>
        (await Read(query, r => r.GetBoolean(0), values)).Single();

    public async Task Commit()
    {
        if (transaction is null) throw new InvalidOperationException();
        try { await transaction.CommitAsync(); }
        catch (DbException error) { throw new UncertainCommitException(error); }
        catch (TimeoutException error) { throw new UncertainCommitException(error); }
    }
    public async ValueTask DisposeAsync()
    {
        if (transaction != null) await transaction.DisposeAsync();
    }
    public static DateTimeOffset Utc(DbDataReader reader, int index) =>
        new(reader.GetDateTime(index), TimeSpan.Zero);
    public static string Money(decimal value) => value.ToString("0.00", CultureInfo.InvariantCulture);
}

public sealed class UncertainCommitException(Exception cause) : Exception("Commit outcome unknown", cause);
public sealed class DropResponseException : Exception;

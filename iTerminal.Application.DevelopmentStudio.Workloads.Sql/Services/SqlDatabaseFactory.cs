using iTerminal.Application.DevelopmentStudio.Workloads.Sql.Model;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Sql.Services;

/// <summary>Opens the engine of a profile. The password is given for this connection only and is not kept in the profile.</summary>
public static class SqlDatabaseFactory
{
    public static async Task<ISqlDatabase> OpenAsync(SqlConnectionProfile profile, string? password, CancellationToken cancellationToken)
    {
        ISqlDatabase database = profile.Provider switch
        {
            SqlProvider.Sqlite => new SqliteDatabase(profile.Database),
            _ => new SqlServerDatabase(profile, password),
        };
        try
        {
            await database.OpenAsync(cancellationToken);
            return database;
        }
        catch
        {
            await database.DisposeAsync();
            throw;
        }
    }
}

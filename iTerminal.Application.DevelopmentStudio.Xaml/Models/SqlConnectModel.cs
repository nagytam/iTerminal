using iTerminal.Application.DevelopmentStudio.Workloads.Sql.Model;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Application.DevelopmentStudio.Xaml.Models;

/// <summary>
/// The connection form of the SQL studio: a saved connection or a new one, and the password for this session. Its fields are
/// text, so the form reads the same whether it is typed or chosen; <see cref="Authentication"/> is <c>Windows</c> or <c>Login</c>.
/// </summary>
public sealed class SqlConnectModel : ObservableModel
{
    public const string WindowsAuthentication = "Windows";

    public const string LoginAuthentication = "Login";

    public static readonly IReadOnlyList<SqlProvider> Providers = Enum.GetValues<SqlProvider>();

    private SqlProvider _provider;
    private string _name = string.Empty;
    private string _server = string.Empty;
    private string _database = string.Empty;
    private string _userName = string.Empty;
    private string _authentication = WindowsAuthentication;
    private string _trust = "no";
    private string _status = "Enter connects. The password is kept only while the studio is open.";

    public SqlConnectModel(SqlConnectionProfile? existing = null)
    {
        if (existing is null) return;
        _provider = existing.Provider;
        _name = existing.Name;
        _server = existing.Server;
        _database = existing.Database;
        _userName = existing.UserName;
        _authentication = existing.IntegratedSecurity ? WindowsAuthentication : LoginAuthentication;
        _trust = existing.TrustServerCertificate ? "yes" : "no";
    }

    public SqlProvider Provider { get => _provider; set => Set(ref _provider, value); }

    public string Name { get => _name; set => Set(ref _name, value); }

    /// <summary>The server (with an instance or port), or the SQLite file's path.</summary>
    public string Server { get => _server; set => Set(ref _server, value); }

    public string Database { get => _database; set => Set(ref _database, value); }

    public string UserName { get => _userName; set => Set(ref _userName, value); }

    public string Authentication { get => _authentication; set => Set(ref _authentication, value); }

    /// <summary>yes or no: whether an untrusted server certificate is accepted.</summary>
    public string Trust { get => _trust; set => Set(ref _trust, value); }

    public string Status { get => _status; set => Set(ref _status, value); }

    /// <summary>The profile the form describes, or null (with the status line saying why) when a field is missing.</summary>
    public SqlConnectionProfile? Profile()
    {
        if (Provider == SqlProvider.Sqlite)
        {
            if (string.IsNullOrWhiteSpace(Database))
            {
                Status = "Give the SQLite file's path in Database.";
                return null;
            }

            return new SqlConnectionProfile(Name.Trim(), SqlProvider.Sqlite, Database: Database.Trim());
        }

        if (string.IsNullOrWhiteSpace(Server))
        {
            Status = "Give the server in Server.";
            return null;
        }

        bool integrated = !Authentication.Equals(LoginAuthentication, StringComparison.OrdinalIgnoreCase);
        if (!integrated && string.IsNullOrWhiteSpace(UserName))
        {
            Status = "A login needs a user name.";
            return null;
        }

        return new SqlConnectionProfile(
            Name.Trim(),
            SqlProvider.SqlServer,
            Server.Trim(),
            Database.Trim(),
            integrated ? string.Empty : UserName.Trim(),
            integrated,
            Trust.Equals("yes", StringComparison.OrdinalIgnoreCase));
    }
}

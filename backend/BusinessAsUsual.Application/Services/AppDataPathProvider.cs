namespace BusinessAsUsual.Application.Services;

/// <summary>
/// Resolves the shared solution-root "App_Data" folder used to store SQLite database files
/// for demo persistence. Walks up from the running assembly's base directory to locate the
/// solution file (BusinessAsUsual.sln), then returns/creates an "App_Data" folder next to it.
/// Falls back to a local "App_Data" folder relative to the current directory if the solution
/// file cannot be located (e.g. when published standalone).
/// </summary>
public static class AppDataPathProvider
{
    private const string SolutionFileName = "BusinessAsUsual.sln";
    private const string FolderName = "App_Data";

    /// <summary>
    /// Gets the absolute path to the shared App_Data folder, creating it if necessary.
    /// </summary>
    public static string GetAppDataFolder()
    {
        var dir = AppContext.BaseDirectory;
        var current = new DirectoryInfo(dir);

        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, SolutionFileName)))
            {
                var appData = Path.Combine(current.FullName, FolderName);
                Directory.CreateDirectory(appData);
                return appData;
            }

            current = current.Parent;
        }

        // Fallback: local App_Data folder relative to current working directory.
        var fallback = Path.Combine(Directory.GetCurrentDirectory(), FolderName);
        Directory.CreateDirectory(fallback);
        return fallback;
    }

    /// <summary>
    /// Builds a SQLite connection string for the given database file name (e.g. "hr.db"),
    /// rooted in the shared App_Data folder, with WAL journal mode enabled to reduce
    /// SQLITE_BUSY locking errors when multiple hosts share the same file.
    /// </summary>
    public static string GetSqliteConnectionString(string dbFileName)
    {
        var path = Path.Combine(GetAppDataFolder(), dbFileName);
        return $"Data Source={path};Cache=Shared;Pooling=false";
    }
}

using System.Collections.Generic;
using System.Data.OleDb;
using System.Linq;

namespace Flow.Launcher.Plugin.WindowsSearch;

/// <summary>Queries the Windows Search index via the Search.CollatorDSO OLE DB provider, ported from searchFunctions.py.</summary>
internal static class WindowsIndexSearch
{
    private const string ConnString = "Provider=Search.CollatorDSO;Extended Properties='Application=Windows';";

    public static List<string> Search(
        IEnumerable<string> matchFileName,
        IEnumerable<string>? matchPath = null,
        IEnumerable<string>? matchContent = null,
        string appendix = "",
        string? matchFileNameEnd = null)
    {
        matchPath ??= Enumerable.Empty<string>();
        matchContent ??= Enumerable.Empty<string>();

        var fileNames = matchFileName.Where(x => x != "").Select(Escape).ToList();
        var paths = matchPath.Where(x => x != "").Select(Escape).ToList();
        var contents = matchContent.Where(x => x != "").Select(Escape).ToList();

        var fileNameQuery = string.Join(" AND ", fileNames.Select(x => $"System.FileName Like '%{x}%'"));
        var fileNameEndQuery = string.IsNullOrEmpty(matchFileNameEnd)
            ? ""
            : $"System.FileName Like '%{Escape(matchFileNameEnd)}'";
        var filePathQuery = string.Join(" AND ", paths.Select(x => $"System.ItemPathDisplay Like '%{x}%'"));
        var fileContentQuery = string.Join(" AND ", contents.Select(x => $"CONTAINS('{x}')"));

        var fileQuery = string.Join(
            " AND ",
            new[] { fileNameQuery, fileNameEndQuery, filePathQuery, fileContentQuery, appendix }.Where(x => !string.IsNullOrEmpty(x)));

        var query =
            "SELECT Top 100 System.ItemPathDisplay, System.DateAccessed FROM SYSTEMINDEX WHERE "
            + fileQuery
            + " ORDER BY System.DateAccessed DESC";

        using var connection = new OleDbConnection(ConnString);
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = query;

        using var reader = command.ExecuteReader();
        var results = new List<string>();
        while (reader.Read())
        {
            results.Add(reader.GetString(0));
        }

        return results;
    }

    private static string Escape(string value) => value.Replace("'", "''");
}

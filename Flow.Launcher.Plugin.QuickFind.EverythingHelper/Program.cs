using System;
using System.Runtime.InteropServices;
using System.Text;

// Runs in its own process so it gets a fresh instance of the Everything SDK client.
// Flow Launcher's built-in "Explorer" plugin loads its own copy of the Everything SDK
// in-process, and a second SDK client instance in the same process collides with it
// (Everything_QueryW reports success but returns zero results). A separate process
// avoids the collision entirely, matching how the original Python plugin worked
// (Flow Launcher spawned it as its own pythonw.exe process).

const uint EVERYTHING_REQUEST_FILE_NAME = 0x00000001;
const uint EVERYTHING_REQUEST_PATH = 0x00000002;
const uint EVERYTHING_REQUEST_SIZE = 0x00000010;
const uint EVERYTHING_REQUEST_DATE_MODIFIED = 0x00000040;
const uint EVERYTHING_SORT_DATE_MODIFIED_DESCENDING = 14;

try
{
    var query = Console.In.ReadToEnd().TrimEnd('\r', '\n');

    Everything_SetRequestFlags(
        EVERYTHING_REQUEST_FILE_NAME
        | EVERYTHING_REQUEST_PATH
        | EVERYTHING_REQUEST_SIZE
        | EVERYTHING_REQUEST_DATE_MODIFIED);

    Everything_SetSearchW(query);
    Everything_SetSort(EVERYTHING_SORT_DATE_MODIFIED_DESCENDING);

    if (!Everything_QueryW(true))
    {
        var lastError = Everything_GetLastError();
        Console.Error.WriteLine($"Everything_QueryW failed (GetLastError={lastError}) for query [{query}]");
        return 2;
    }

    var numResults = Everything_GetNumResults();
    var buffer = new StringBuilder(260);

    for (var i = 0; i < Math.Min(numResults, 100); i++)
    {
        buffer.Clear();
        Everything_GetResultFullPathNameW(i, buffer, 260);
        Console.Out.WriteLine(buffer.ToString());
    }

    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine(ex.ToString());
    return 1;
}

[DllImport("Everything64.dll", CharSet = CharSet.Unicode)]
static extern void Everything_SetSearchW(string lpSearchString);

[DllImport("Everything64.dll")]
static extern void Everything_SetRequestFlags(uint dwRequestFlags);

[DllImport("Everything64.dll")]
static extern void Everything_SetSort(uint dwSortType);

[DllImport("Everything64.dll")]
[return: MarshalAs(UnmanagedType.Bool)]
static extern bool Everything_QueryW([MarshalAs(UnmanagedType.Bool)] bool bWait);

[DllImport("Everything64.dll")]
static extern int Everything_GetNumResults();

[DllImport("Everything64.dll", CharSet = CharSet.Unicode)]
static extern uint Everything_GetResultFullPathNameW(int nIndex, StringBuilder lpString, uint nMaxCount);

[DllImport("Everything64.dll")]
static extern uint Everything_GetLastError();

using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace InventarioDb.Tests.Infrastructure;

/// <summary>
/// Splits a T-SQL script into batches on lines that contain only <c>GO</c>, the way sqlcmd does.
/// <c>GO n</c> (repeat count) is supported.
/// </summary>
public static partial class SqlBatchSplitter
{
    [GeneratedRegex(@"^\s*GO(?:\s+(?<count>\d+))?\s*(?:--.*)?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex GoLine();

    public static IReadOnlyList<string> Split(string script)
    {
        ArgumentNullException.ThrowIfNull(script);

        var batches = new List<string>();
        var current = new StringBuilder();
        var lines = script.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');

        foreach (var line in lines)
        {
            var match = GoLine().Match(line);
            if (!match.Success)
            {
                current.Append(line).Append('\n');
                continue;
            }

            var count = match.Groups["count"].Success
                ? int.Parse(match.Groups["count"].Value, CultureInfo.InvariantCulture)
                : 1;
            Flush(current, batches, count);
        }

        Flush(current, batches, 1);
        return batches;
    }

    private static void Flush(StringBuilder current, List<string> batches, int count)
    {
        var batch = current.ToString().Trim();
        current.Clear();
        if (batch.Length == 0)
        {
            return;
        }

        for (var i = 0; i < count; i++)
        {
            batches.Add(batch);
        }
    }
}

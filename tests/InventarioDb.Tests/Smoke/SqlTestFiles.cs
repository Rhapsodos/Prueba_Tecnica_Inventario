using InventarioDb.Tests.Infrastructure;

namespace InventarioDb.Tests.Smoke;

/// <summary>
/// Runs every file in database/tests as its own test case. A T-SQL test fails by THROWing.
/// Features add files there; no C# change is needed.
/// </summary>
[Collection(SqlServerGroup.Name)]
public class SqlTestFiles(SqlServerFixture db)
{
    public static TheoryData<string> Files()
    {
        var data = new TheoryData<string>();
        foreach (var file in SqlScriptRunner.OrderedFiles(RepoPaths.SqlTests))
        {
            data.Add(Path.GetFileName(file));
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Files))]
    public async Task Passes(string file) =>
        await SqlScriptRunner.RunFileAsync(db.ConnectionString, Path.Combine(RepoPaths.SqlTests, file));
}

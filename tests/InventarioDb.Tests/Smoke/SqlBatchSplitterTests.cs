using InventarioDb.Tests.Infrastructure;

namespace InventarioDb.Tests.Smoke;

public class SqlBatchSplitterTests
{
    [Fact]
    public void SplitsOnGoLinesOnly()
    {
        const string script = "SELECT 1;\r\nGO\nSELECT 'GO';\n  go  -- end\nCATEGORY_GO();\n";

        var batches = SqlBatchSplitter.Split(script);

        Assert.Equal(["SELECT 1;", "SELECT 'GO';", "CATEGORY_GO();"], batches);
    }

    [Fact]
    public void RepeatsBatchWithGoCount() =>
        Assert.Equal(["PRINT 1;", "PRINT 1;"], SqlBatchSplitter.Split("PRINT 1;\nGO 2\n"));

    [Fact]
    public void IgnoresEmptyBatches() =>
        Assert.Empty(SqlBatchSplitter.Split("GO\n\nGO\n"));
}

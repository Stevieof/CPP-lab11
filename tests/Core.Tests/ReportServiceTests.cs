using Core.Reports;

namespace Core.Tests;

/// <summary>Звіти — чисті функції: однаковий вхід завжди дає однаковий результат.</summary>
public class ReportServiceTests
{
    [Theory]
    [InlineData(10, 2)]   // SKU-LOW (5) і SKU-TINY (2)
    [InlineData(1, 0)]    // нижче 1 немає нікого
    [InlineData(60, 4)]   // усі, крім SKU-BIG
    public void LowStock_CountsOnlyBelowThreshold(int threshold, int expected) =>
        Assert.Equal(expected, ReportService.LowStock(TestData.Items(), threshold).Count);

    [Fact]
    public void LowStock_IsSortedByQuantity() =>
        Assert.Equal(["SKU-TINY", "SKU-LOW"], ReportService.LowStock(TestData.Items(), 10).Select(l => l.Sku));

    [Fact]
    public void TopByQuantity_IsDeterministic_OnEqualQuantities()
    {
        // SKU-MID і SKU-MID2 мають по 50; другий ключ (артикул, Ordinal) ставить SKU-MID першим
        var first = ReportService.TopByQuantity(TestData.Items(), 3).Select(l => l.Sku).ToList();
        var reversed = ReportService.TopByQuantity(Enumerable.Reverse(TestData.Items()), 3).Select(l => l.Sku).ToList();

        Assert.Equal(["SKU-BIG", "SKU-MID", "SKU-MID2"], first);
        Assert.Equal(first, reversed);
    }

    [Fact]
    public void ByUnit_GroupsIgnoringCase()
    {
        GroupSummary kg = Assert.Single(ReportService.ByUnit(TestData.Items()), g => g.Key == "кг");

        Assert.Equal(2, kg.Count);          // "кг" і "КГ" — одна група
        Assert.Equal(105, kg.TotalQuantity);
    }

    [Fact]
    public void Totals_OnEmptySource_ReturnsZeros_WithoutException() =>
        Assert.Equal((0, 0, 0d, 0), ReportService.Totals([]));

    [Fact]
    public void Totals_CountsAverageAsDouble()
    {
        var t = ReportService.Totals(TestData.Items());

        Assert.Equal(207, t.Total);
        Assert.Equal(41.4, t.Average, precision: 2);   // 207 / 5 — дробова частина не губиться
        Assert.Equal(100, t.Max);
    }
}

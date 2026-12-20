using Panex.Services;
using Panex.ViewModels;
using Xunit;

namespace Panex.Tests;

public class PhysicsTableTests
{
    [Theory]
    [InlineData(0, 0, 388, 0, 0)]
    [InlineData(10, 1000, 388, 1, 10)]
    [InlineData(8415, -40, 388, 1, 17)]
    [InlineData(8415, 120, 388, 6, 22)]
    [InlineData(8415, 24, 384, 2, 17)]
    [InlineData(8415, 201572, 388, 8399, 8415)]
    [InlineData(8415, 210000, 388, 8399, 8415)]
    public void VisibleRows_IncludesPartialRowsAndClampsAtBothEnds(
        int count, double offset, double viewport, int first, int last)
    {
        Assert.Equal((first, last), TableColumnSizing.VisibleRows(count, offset, viewport));
    }

    [Theory]
    [InlineData(1040.667, 8)]
    [InlineData(1040, 9)]
    [InlineData(600, 3)]
    public void StandardColumns_FitWithoutHorizontalScrolling(double viewport, int count)
    {
        var (width, total) = TableColumnSizing.Measure(viewport, count);
        Assert.InRange(width, 100, 168);
        Assert.True(width * count + (count - 1) * 10 + 40 <= total);
        Assert.True(total <= viewport);
    }

    [Fact]
    public void WideTable_PreservesReadableColumnsAndAllowsHorizontalScrolling()
    {
        var (width, total) = TableColumnSizing.Measure(1040, 13);
        Assert.Equal(100, width);
        Assert.Equal(1460, total);
    }

    [Fact]
    public void NaturalGrid_KeepsEveryEnergyAndMatchesTheColumnHeaders()
    {
        string data = Path.Combine(AppContext.BaseDirectory, "Data");
        var service = new PeriodicTableService(new(), new());
        service.LoadData(Path.Combine(data, "Isotopes.csv"), Path.Combine(data, "Elements.csv"));
        var material = service.LoadMaterialsFromJson(Path.Combine(data, "Material_NIST-ESTAR.json"))
            .Single(m => m.Name == "1,2-Dichlorobenzene");
        var energies = material.GetMasterEnergyGrid().Where(e => e >= 0.001).Distinct().Order().ToList();
        var table = new DataTableViewModel(service, new BuildupCalculator(service));
        table.UpdateCrossSectionDataTable(material, energies, true, true, true, true, true, true, true, new(), new());

        Assert.True(energies.Count > 8000);
        Assert.Equal(0.001, energies.First());
        Assert.Equal(100000, energies.Last());
        Assert.Equal(8, table.CrossSectionHeaders!.Count);
        Assert.Equal(energies.Select(e => e.ToString("G")), table.CrossSectionData!.Select(row => row.Values[0]));
        Assert.All(table.CrossSectionData!, row => Assert.Equal(table.CrossSectionHeaders.Count, row.Values.Count));
    }
}

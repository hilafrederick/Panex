using Panex.Models;
using Panex.Services;
using Panex.ViewModels;
using Xunit;

namespace Panex.Tests;

public class WorkspaceTests
{
    [Fact]
    public void CustomGrid_SortsDistinctValidValuesWithoutRounding()
    {
        var energies = MainViewModel.ParseValues(
            "1e5, 0.661657\n0.661658 0.661657\t0.001, -1 NaN 1e9999 bad 100001", 0.001, 100000, out bool invalid);
        Assert.True(invalid);
        Assert.Equal(new[] { 0.001, 0.661657, 0.661658, 100000 }, energies);
    }

    [Fact]
    public void Xcom_SingleAndComparisonTablesPreserveBothSidesOfAnEdge()
    {
        var service = new PeriodicTableService(new(), new());
        var element = new Element { Z = 37, Symbol = "Rb", AtomicMass = 85.47 };
        new XcomDataService().LoadCrossSections(new[] { element }, Path.Combine(AppContext.BaseDirectory, "Data", "PA_NIST_XCOM"));
        var material = service.CreateFromElement("Rb", element, 1.53);
        var table = new DataTableViewModel(service, new BuildupCalculator(service));
        var grid = new List<double> { 0.0151996, 0.0151997, 0.01556, 0.661657 };
        table.UpdateCrossSectionDataTable(material, grid, false, false, false, true, false, false, false, new(), new());
        var rows = table.CrossSectionData!;
        Assert.Equal(grid.Select(x => x.ToString("G")), rows.Select(r => r.Values[0]));
        Assert.InRange(double.Parse(rows[0].Values[1]), 2433, 2436);
        Assert.Equal(16970, double.Parse(rows[1].Values[1]));
        Assert.InRange(double.Parse(rows[2].Values[1]), 15975, 15985);
        table.UpdateCrossSectionComparisonTable(new[] { material }, grid, true, false, false, false, false, false);
        Assert.Equal(rows.SelectMany(r => r.Values), table.CrossSectionData!.SelectMany(r => r.Values));
    }

    [Theory]
    [InlineData(0, 1, true, false)]
    [InlineData(-1, 1, false, true)]
    [InlineData(1, 1, false, false)]
    [InlineData(2, 1, true, false)]
    [InlineData(0.001, 1e5, true, true)]
    [InlineData(double.NaN, 1, false, false)]
    [InlineData(0, double.PositiveInfinity, false, false)]
    public void AxisLimits_RejectInvalidRanges(double min, double max, bool log, bool expected) =>
        Assert.Equal(expected, PlotSettings.IsValidRange(min, max, log));

    [Fact]
    public void Crosshair_InterpolatesWithinEachDisplayedLineOnly()
    {
        var curve = new HoverCurveCache { Xs = new[] { 2d, 4d, 8d }, Ys = new[] { 1d, 5d, 10d } };
        Assert.False(curve.TryGetY(1, out _));
        Assert.True(curve.TryGetY(3, out var mid));
        Assert.Equal(3, mid);
        Assert.True(curve.TryGetY(8, out var last));
        Assert.Equal(10, last);
        Assert.False(curve.TryGetY(9, out _));
    }

    [Fact]
    public void MissingDatabase_PreservesActiveCurvesAndEdges()
    {
        var service = new PeriodicTableService(new(), new());
        string data = Path.Combine(AppContext.BaseDirectory, "Data");
        service.LoadData(Path.Combine(data, "Isotopes.csv"), Path.Combine(data, "Elements.csv"));
        var iron = service.GetAllElements().Single(e => e.Symbol == "Fe");
        var curve = iron.GetPhotoatomicCurve(73, 0);
        var edges = iron.AbsorptionEdges.ToArray();
        using var folder = new TemporaryFolder();
        Assert.Throws<InvalidDataException>(() => service.SwitchPhotoatomicLibrary("XCOM", folder.Path));
        Assert.Equal("EPDL", service.CurrentLibrary);
        Assert.Same(curve, iron.GetPhotoatomicCurve(73, 0));
        Assert.Equal(edges, iron.AbsorptionEdges);
        service.SwitchPhotoatomicLibrary("XCOM");
        Assert.True(iron.GetPhotoatomicCurve(73, 0)!.IsXcom);
        service.SwitchPhotoatomicLibrary("EPDL");
        Assert.False(iron.GetPhotoatomicCurve(73, 0)!.IsXcom);
    }

    [Fact]
    public async Task LibraryCommands_SaveRenameCancelAndDeleteInIsolatedFolder()
    {
        var service = new PeriodicTableService(new(), new());
        string data = Path.Combine(AppContext.BaseDirectory, "Data");
        service.LoadData(Path.Combine(data, "Isotopes.csv"), Path.Combine(data, "Elements.csv"));
        using var folder = new TemporaryFolder();
        string file = Path.Combine(folder.Path, "Material_User.json");
        var library = new MaterialLibraryViewModel(service, file);
        var sample = service.CreateFromMixture("Water mix", "H2O 0.9\nNaCl 0.1", 1, true);
        await library.SaveMaterialToLibraryCommand.ExecuteAsync(sample);
        var saved = Assert.Single(service.LoadMaterialsFromJson(file));
        Assert.Equal(4, saved.Composition.Count);
        foreach (var entry in sample.Composition)
            Assert.Equal(entry.Value, saved.Composition[entry.Key], 12);

        library.BeginRenameCustomMaterialCommand.Execute(null);
        library.PendingName = "Unsaved";
        library.CancelRenameCustomMaterialCommand.Execute(null);
        Assert.Equal("Water mix", library.SelectedLibraryMaterial!.Name);
        library.BeginRenameCustomMaterialCommand.Execute(null);
        library.PendingName = "  Saline  ";
        library.SaveCustomMaterialNameCommand.Execute(null);
        Assert.Equal("Saline", Assert.Single(service.LoadMaterialsFromJson(file)).Name);

        library.RequestConfirmation += (_, _, _) => Task.FromResult(true);
        await library.DeleteLibraryMaterialCommand.ExecuteAsync(library.SelectedLibraryMaterial);
        Assert.Empty(library.FilteredLibrary);
        Assert.Empty(service.LoadMaterialsFromJson(file));
        Assert.True(File.Exists(file));
    }

    [Fact]
    public async Task FailedLibraryWrite_PreservesTheOriginalFileAndTheInMemorySelection()
    {
        using var folder = new TemporaryFolder();
        string file = Path.Combine(folder.Path, "Material_User.json");
        File.WriteAllText(file, "[]");
        var original = new Material { Name = "Sample", Category = "My Custom Materials" };
        var library = new MaterialLibraryViewModel(new PeriodicTableService(new(), new()), file);
        library.MaterialLibrary.Add(original);
        library.ShowCustomMaterials = true;
        bool reported = false;
        library.ShowAlert += (_, _) => reported = true;
        library.RequestConfirmation += (_, _, _) => Task.FromResult(true);
        using (File.Open(file, FileMode.Open, FileAccess.Read, FileShare.None))
            await library.SaveMaterialToLibraryCommand.ExecuteAsync(new Material { Name = "Sample" });
        Assert.True(reported);
        Assert.Same(original, Assert.Single(library.MaterialLibrary));
        Assert.Same(original, library.SelectedLibraryMaterial);
        Assert.Equal("[]", File.ReadAllText(file));
        Assert.Single(Directory.GetFiles(folder.Path));
    }

    [Fact]
    public void Export_WritesBothFormatsAndRestoresTheLiveFigure()
    {
        using var folder = new TemporaryFolder();
        using var plot = new ScottPlot.Plot();
        plot.Add.Scatter(new[] { 1d, 2d }, new[] { 5d, 10d });
        plot.FigureBackground.Color = ScottPlot.Colors.Transparent;
        plot.DataBackground.Color = ScottPlot.Colors.White;
        string svg = Path.Combine(folder.Path, "plot.SVG");
        string png = Path.Combine(folder.Path, "plot.png");
        ChartViewModel.Export(plot, svg);
        ChartViewModel.Export(plot, png);
        Assert.Equal("svg", System.Xml.Linq.XDocument.Load(svg).Root!.Name.LocalName);
        Assert.Equal(new byte[] { 137, 80, 78, 71 }, File.ReadAllBytes(png).Take(4));
        using var bitmap = SkiaSharp.SKBitmap.Decode(png);
        Assert.Equal(SkiaSharp.SKColors.White, bitmap.GetPixel(0, 0));
        Assert.Equal(ScottPlot.Colors.Transparent, plot.FigureBackground.Color);
    }

    private sealed class TemporaryFolder : IDisposable
    {
        public string Path { get; } = Directory.CreateTempSubdirectory("PanexTests-").FullName;
        public void Dispose() => Directory.Delete(Path, true);
    }
}

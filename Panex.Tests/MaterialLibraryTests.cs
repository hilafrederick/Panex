using System.Collections.Specialized;
using Panex.Controls;
using Panex.Models;
using Panex.Services;
using Panex.ViewModels;
using Xunit;

namespace Panex.Tests;

public class MaterialLibraryTests
{
    [Fact]
    public void StandardLibrary_LoadsEveryRecordIncludingTheFiveRestoredElements()
    {
        string data = Path.Combine(AppContext.BaseDirectory, "Data");
        var service = new PeriodicTableService(new(), new());
        service.LoadData(Path.Combine(data, "Isotopes.csv"), Path.Combine(data, "Elements.csv"));
        var library = new MaterialLibraryViewModel(service);
        library.LoadLibraries(new[]
        {
            Path.Combine(data, "Material_NIST-ESTAR.json"),
            Path.Combine(data, "Material_PNNL-15870-Rev2.json")
        });
        Assert.Equal(528, library.FilteredLibrary.Count);
        Assert.Equal(117, library.FilteredLibrary.Count(m => m.Reference == "NIST-SRD-124"));

        foreach (var (name, symbol, z) in new[]
        {
            ("Promethium", "Pm", 61), ("Americium", "Am", 95), ("Curium", "Cm", 96),
            ("Berkelium", "Bk", 97), ("Californium", "Cf", 98)
        })
        {
            library.LibrarySearchText = name;
            var material = Assert.Single(library.FilteredLibrary);
            Assert.Same(material, library.SelectedLibraryMaterial);
            var component = Assert.Single(material.Composition);
            Assert.Equal(symbol, component.Key.Symbol);
            Assert.Equal(z, component.Key.Z);
            Assert.Equal(1, component.Value, 12);
            Assert.InRange(material.GetCrossSection(1.0), double.Epsilon, double.MaxValue);
        }
    }

    [Fact]
    public void FilterAndSort_NotifyOncePerNewResultAndKeepTheMatchingSelection()
    {
        var library = new MaterialLibraryViewModel(new PeriodicTableService(new(), new()));
        for (int i = 0; i < 528; i++)
            library.MaterialLibrary.Add(new Material { Name = $"Sample {i:D3}", Density = i });
        var changes = new List<NotifyCollectionChangedAction>();
        library.FilteredLibrary.CollectionChanged += (_, e) => changes.Add(e.Action);
        library.SortLibrary("Name", true);
        var selected = library.FilteredLibrary[311];
        library.SelectedLibraryMaterial = selected;
        library.LibrarySearchText = "  sAMple 3  ";
        Assert.Equal(100, library.FilteredLibrary.Count);
        library.SortLibrary("Density", false);
        Assert.Same(selected, library.SelectedLibraryMaterial);
        Assert.Equal("Sample 399", library.FilteredLibrary.First().Name);
        Assert.Equal("Sample 300", library.FilteredLibrary.Last().Name);
        library.LibrarySearchText = "Sample 3";
        Assert.Equal(3, changes.Count);
        library.LibrarySearchText = "missing";
        Assert.Empty(library.FilteredLibrary);
        Assert.Null(library.SelectedLibraryMaterial);
        library.LibrarySearchText = "";
        Assert.Equal("Sample 527", library.SelectedLibraryMaterial!.Name);
        Assert.Equal(5, changes.Count);
        Assert.All(changes, change => Assert.Equal(NotifyCollectionChangedAction.Reset, change));
    }

    [Theory]
    [InlineData("Name", "Alpha", "Gamma")]
    [InlineData("Category", "Beta", "Alpha")]
    [InlineData("Reference", "Gamma", "Beta")]
    [InlineData("Density", "Beta", "Gamma")]
    public void Sort_WorksInBothDirectionsAndSurvivesLibrarySwitches(string column, string first, string last)
    {
        var library = new MaterialLibraryViewModel(new PeriodicTableService(new(), new()));
        library.MaterialLibrary.Add(new Material { Name = "Alpha", Category = "C", Reference = "B", Density = 2 });
        library.MaterialLibrary.Add(new Material { Name = "Beta", Category = "A", Reference = "C", Density = 1 });
        library.MaterialLibrary.Add(new Material { Name = "Gamma", Category = "B", Reference = "A", Density = 10 });
        library.MaterialLibrary.Add(new Material { Name = "Custom", Category = "My Custom Materials" });
        library.SortLibrary(column, true);
        Assert.Equal(first, library.FilteredLibrary[0].Name);
        library.SortLibrary(column, false);
        Assert.Equal(last, library.FilteredLibrary[0].Name);
        library.ShowCustomMaterials = true;
        Assert.Equal("Custom", Assert.Single(library.FilteredLibrary).Name);
        library.ShowCustomMaterials = false;
        Assert.Equal(last, library.FilteredLibrary[0].Name);
        Assert.Equal(3, library.FilteredLibrary.Count);
    }

    [Theory]
    [InlineData(-120, 0, 6, 9)]
    [InlineData(120, 9, 15, 6)]
    [InlineData(-240, 0, 6, 12)]
    [InlineData(120, 1, 7, 0)]
    [InlineData(-120, 12, 18, 19)]
    [InlineData(120, 0, 6, -1)]
    [InlineData(-120, 13, 19, -1)]
    [InlineData(30, 3, 9, -1)]
    [InlineData(0, 3, 9, -1)]
    [InlineData(-120, 20, -1, -1)]
    public void Wheel_AdvancesThreeRowsPerNotchAndDefersAtEdgesOrForPartialInput(
        int delta, int first, int last, int expected)
    {
        Assert.Equal(expected, MaterialLibraryGrid.WheelTarget(delta, first, last, 20));
    }
}

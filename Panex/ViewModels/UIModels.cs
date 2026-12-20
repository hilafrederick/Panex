using Microsoft.UI.Xaml.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;

namespace Panex.ViewModels;

public class ColumnHeader
{
    public string Title { get; set; } = string.Empty;
    public string DisplayTitle => Title.Replace(" (cm²/g)", "\n(cm²/g)");
}

public sealed class TableColumnSizing : ObservableObject
{
    // One height drives row layout, the total scroll extent and the visible range.
    internal const int RowHeight = 24;

    internal static (double Column, double Total) Measure(double viewport, int columns)
    {
        const double padding = 40, spacing = 10;
        if (columns <= 0) return (0, Math.Max(0, viewport));
        double width = Math.Clamp(Math.Floor((viewport - padding + spacing) / columns - spacing), 100, 168);
        return (width, Math.Max(Math.Floor(viewport), padding + columns * width + (columns - 1) * spacing));
    }

    internal static (int First, int Last) VisibleRows(int count, double offset, double viewport)
    {
        if (count <= 0 || viewport <= 0) return (0, 0);
        double top = Math.Clamp(offset, 0, Math.Max(0, (double)count * RowHeight - viewport));
        return ((int)(top / RowHeight) + 1, Math.Min(count, (int)Math.Ceiling((top + viewport) / RowHeight)));
    }

    private double _width = 118;
    public double Width
    {
        get => _width;
        set => SetProperty(ref _width, value);
    }
}

public class PhysicsTableRow
{
    public string Energy { get; set; } = string.Empty;
    public List<string> Values { get; set; } = new();
}

public class PreviewRow
{
    public string Symbol { get; set; } = string.Empty;
    public string FractionText { get; set; } = string.Empty;
}

public class HoverItem
{
    public string Label { get; set; } = string.Empty;
    public string ValueString { get; set; } = string.Empty;
    public SolidColorBrush ColorBrush { get; set; } = new(Microsoft.UI.Colors.Transparent);
}

public class AbsorptionEdgeRow
{
    public string Element { get; set; } = string.Empty;
    public string Subshell { get; set; } = string.Empty;
    public double EnergyMeV { get; set; }

    public string EnergyKeVString => (EnergyMeV * 1000.0).ToString("F3");
    public string EnergyMeVString => EnergyMeV.ToString("G6");
}

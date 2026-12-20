using CommunityToolkit.WinUI.UI.Controls;
using Microsoft.UI.Xaml.Input;
using System;
using System.Collections;
using System.Collections.Generic;

namespace Panex.Controls;

public sealed class MaterialLibraryGrid : DataGrid
{
    private readonly HashSet<DataGridRow> _rows = new();

    public MaterialLibraryGrid()
    {
        LoadingRow += (_, e) => _rows.Add(e.Row);
        UnloadingRow += (_, e) => _rows.Remove(e.Row);
    }

    protected override void OnPointerWheelChanged(PointerRoutedEventArgs e)
    {
        if (e.Handled) return;

        var wheel = e.GetCurrentPoint(this).Properties;
        if (!wheel.IsHorizontalMouseWheel && ItemsSource is IList items && _rows.Count > 0)
        {
            int first = items.Count, last = -1;
            foreach (var row in _rows)
            {
                int index = row.GetIndex();
                if (index < 0 || index >= items.Count) continue;
                first = Math.Min(first, index);
                last = Math.Max(last, index);
            }

            int target = WheelTarget(wheel.MouseWheelDelta, first, last, items.Count);
            if (target >= 0)
            {
                // Reveal a row beyond the leading edge without changing the selection.
                ScrollIntoView(items[target], null);
                e.Handled = true;
                return;
            }
        }

        // Keep the toolkit's pixel scrolling for precision devices and edge handling.
        base.OnPointerWheelChanged(e);
    }

    internal static int WheelTarget(int delta, int first, int last, int count)
    {
        const int notch = 120, rowsPerNotch = 3;
        if (delta == 0 || delta % notch != 0 || first < 0 || last < first || last >= count)
            return -1;

        int rows = -(delta / notch) * rowsPerNotch;
        if (rows > 0 && last < count - 1) return Math.Min(last + rows, count - 1);
        if (rows < 0 && first > 0) return Math.Max(first + rows, 0);
        return -1;
    }
}

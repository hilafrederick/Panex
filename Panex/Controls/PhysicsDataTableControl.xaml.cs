using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Panex.ViewModels;
using System;
using System.Collections;
using System.Windows.Input;

namespace Panex.Controls
{
    public sealed partial class PhysicsDataTableControl : UserControl
    {
        public static readonly DependencyProperty HeadersSourceProperty =
            DependencyProperty.Register(
                nameof(HeadersSource),
                typeof(object),
                typeof(PhysicsDataTableControl),
                new PropertyMetadata(null, (sender, _) => ((PhysicsDataTableControl)sender).SizeColumns()));

        public static readonly DependencyProperty ItemsSourceProperty =
            DependencyProperty.Register(
                nameof(ItemsSource),
                typeof(object),
                typeof(PhysicsDataTableControl),
                new PropertyMetadata(null, (sender, _) => ((PhysicsDataTableControl)sender).ResetView()));

        public static readonly DependencyProperty CopyCommandProperty =
            DependencyProperty.Register(
                nameof(CopyCommand),
                typeof(ICommand),
                typeof(PhysicsDataTableControl),
                new PropertyMetadata(null));

        public static readonly DependencyProperty ShowEnergyGridConfigProperty =
            DependencyProperty.Register(
                nameof(ShowEnergyGridConfig),
                typeof(bool),
                typeof(PhysicsDataTableControl),
                new PropertyMetadata(true));

        public object? HeadersSource
        {
            get => GetValue(HeadersSourceProperty);
            set => SetValue(HeadersSourceProperty, value);
        }

        public object? ItemsSource
        {
            get => GetValue(ItemsSourceProperty);
            set => SetValue(ItemsSourceProperty, value);
        }

        public ICommand? CopyCommand
        {
            get => (ICommand?)GetValue(CopyCommandProperty);
            set => SetValue(CopyCommandProperty, value);
        }

        public bool ShowEnergyGridConfig
        {
            get => (bool)GetValue(ShowEnergyGridConfigProperty);
            set => SetValue(ShowEnergyGridConfigProperty, value);
        }

        public PhysicsDataTableControl()
        {
            this.InitializeComponent();
            RowLayout.MinItemHeight = TableColumnSizing.RowHeight;
        }

        private void Table_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (sender is ScrollViewer) SizeColumns();
            UpdateNavigation();
        }

        private void ResetView()
        {
            if (DataScroll == null) return;
            // Tables are replaced as complete snapshots. Keep the scroll extent stable as rows are recycled.
            DataRows.Height = (double)RowCount * TableColumnSizing.RowHeight;
            DataScroll.ChangeView(0, 0, null, true);
            UpdateNavigation();
        }

        private int RowCount => (ItemsSource as ICollection)?.Count ?? 0;

        private void SizeColumns()
        {
            // The measured viewport accounts for pixel rounding of both borders at fractional display scales.
            if (DataScroll == null || DataScroll.ViewportWidth <= 0 || HeadersSource is not ICollection headers) return;
            var (column, total) = TableColumnSizing.Measure(DataScroll.ViewportWidth, headers.Count);
            ((TableColumnSizing)Resources["ColumnSizing"]).Width = column;
            TableHeader.Width = DataRows.Width = RowLayout.MinItemWidth = total;
            // Leave the final row clear of the overlaid horizontal scrollbar on wide tables.
            DataRows.Margin = new Thickness(0, 0, 0, total > DataScroll.ViewportWidth ? 16 : 0);
        }

        private void Table_ViewChanged(object sender, ScrollViewerViewChangedEventArgs e) => UpdateNavigation();

        private void UpdateNavigation()
        {
            if (DataScroll == null || RowStatus == null) return;
            int count = RowCount;
            double viewport = DataScroll.ViewportHeight - TableHeader.ActualHeight - DataRows.Margin.Bottom;
            var range = TableColumnSizing.VisibleRows(count, DataScroll.VerticalOffset, viewport);
            bool scrollable = count > 0 && DataScroll.ScrollableHeight > 0;
            RowStatus.Text = scrollable ? $"{range.First:N0}–{range.Last:N0} of {count:N0} rows"
                : count == 1 ? "1 row" : $"{count:N0} rows";
            RowNavigation.Visibility = scrollable ? Visibility.Visible : Visibility.Collapsed;
            FirstRow.IsEnabled = DataScroll.VerticalOffset > 0.5;
            LastRow.IsEnabled = DataScroll.ScrollableHeight - DataScroll.VerticalOffset > 0.5;
        }

        private void ScrollToEdge(bool last) => DataScroll.ChangeView(null, last ? DataScroll.ScrollableHeight : 0, null, true);
        private void FirstRow_Click(object sender, RoutedEventArgs e) => ScrollToEdge(false);
        private void LastRow_Click(object sender, RoutedEventArgs e) => ScrollToEdge(true);
        private void DataRows_Tapped(object sender, TappedRoutedEventArgs e) => DataScroll.Focus(FocusState.Pointer);

        private void Table_PreviewKeyDown(object sender, KeyRoutedEventArgs e)
        {
            if (e.Key is not (Windows.System.VirtualKey.Home or Windows.System.VirtualKey.End)) return;
            ScrollToEdge(e.Key == Windows.System.VirtualKey.End);
            e.Handled = true;
        }

        private void Row_PointerEntered(object sender, PointerRoutedEventArgs e) => SetRowHighlight(sender, true);
        private void Row_PointerExited(object sender, PointerRoutedEventArgs e) => SetRowHighlight(sender, false);

        private static void SetRowHighlight(object sender, bool visible)
        {
            if (sender is Grid row && row.FindName("RowHighlight") is Border highlight)
                highlight.Opacity = visible ? 1 : 0;
        }
    }
}

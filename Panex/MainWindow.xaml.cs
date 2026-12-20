using Microsoft.UI.Input;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media.Animation;
using Panex.ViewModels;
using ScottPlot.WinUI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Windows.Graphics;
using Windows.UI;
using WinUIEx;

namespace Panex
{
    public sealed partial class MainWindow : WindowEx
    {
        private bool _drawerOpen = false;
        private Storyboard? _drawerTransition;
        public MainViewModel ViewModel { get; }

        private Microsoft.UI.Dispatching.DispatcherQueueTimer _repaintTimer;
        private bool _isHoverGlobalEnabled = false;
        private Dictionary<ScottPlot.WinUI.WinUIPlot, ScottPlot.Plottables.VerticalLine> _plotCrosshairs = new();
        private HashSet<ScottPlot.WinUI.WinUIPlot> _initializedPlots = new();

        public MainWindow()
        {
            this.InitializeComponent();
            RootGrid.SizeChanged += (_, e) =>
                CreateDrawer.MaxWidth = Math.Clamp(e.NewSize.Width - 60, 0, 1300);

            var workArea = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Primary).WorkArea;
            double scale = this.GetDpiForWindow() / 96.0;
            double width = Math.Min(1366, workArea.Width / scale);
            double height = Math.Min(768, workArea.Height / scale);
            MinWidth = Math.Min(1024, width);
            MinHeight = Math.Min(600, height);
            this.SetWindowSize(width, height);
            this.CenterOnScreen();

            var iconPath = System.IO.Path.Combine(System.AppContext.BaseDirectory, "Assets", "app.ico");
            if (System.IO.File.Exists(iconPath))
            {
                this.AppWindow.SetIcon(iconPath);
            }

            // Set TitleBar icon explicitly for unpackaged execution
            var logoPath = System.IO.Path.Combine(System.AppContext.BaseDirectory, "Assets", "logo.png");
            if (System.IO.File.Exists(logoPath) && TitleBarIcon != null)
            {
                TitleBarIcon.Source = new Microsoft.UI.Xaml.Media.Imaging.BitmapImage(new Uri(logoPath));
            }

            ConfigureTitleBar();

            // ~30 FPS debounce timer for chart rendering
            _repaintTimer = this.DispatcherQueue.CreateTimer();
            _repaintTimer.Interval = TimeSpan.FromMilliseconds(30);
            _repaintTimer.Tick += (s, e) =>
            {
                _repaintTimer.Stop();
                UpdatePlots();
            };

            ViewModel = (MainViewModel)RootGrid.DataContext;

            LoadThemePreference();

            this.RootGrid.Loaded += async (s, e) =>
            {
                try
                {
                    await ViewModel.InitializeDataAsync();
                }
                catch (Exception ex)
                {
                    ViewModel.IsLoading = false;
                    System.Diagnostics.Debug.WriteLine($"InitializeDataAsync error: {ex}");
                    ShowAlertDialog($"Failed to initialize physics data:\n{ex.Message}", "Initialization Error");
                }
            };

            ViewModel.RequestRepaint += (s, e) =>
            {
                _repaintTimer.Stop();
                _repaintTimer.Start();
            };

            ViewModel.MaterialCreated += (s, e) => CloseDrawer();
            ViewModel.ShowAlert += ShowAlertDialog;
            ViewModel.RequestConfirmation += ShowConfirmationDialog;

            // Disable material selection highlighting when in Compare Mode
            ViewModel.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(ViewModel.IsCompareMode))
                {
                    MaterialListView.SelectionMode = ViewModel.IsCompareMode
                        ? ListViewSelectionMode.None
                        : ListViewSelectionMode.Single;
                    if (!ViewModel.IsCompareMode)
                        MaterialListView.SelectedItem = ViewModel.SelectionAfterCompare;

                    // Cancel the deferred timer and swap plot data immediately
                    // so the plot doesn't redraw stale curves during its resize pass.
                    _repaintTimer.Stop();
                    UpdatePlots();
                }
            };
        }

        private void Header_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            bool compact = e.NewSize.Width < 960;
            Grid.SetRow(ChartToolbar, compact ? 1 : 0);
            Grid.SetColumnSpan(MaterialSummary, compact ? 2 : 1);
            ChartToolbar.Margin = compact ? new Thickness(0, 6, 0, 0) : new Thickness(0);
        }

        private void ConfigureTitleBar()
        {
            this.ExtendsContentIntoTitleBar = true;
            this.SetTitleBar(TitleBarDragRegion);

            if (AppWindowTitleBar.IsCustomizationSupported())
            {
                this.AppWindow.TitleBar.ButtonBackgroundColor = Microsoft.UI.Colors.Transparent;
                this.AppWindow.TitleBar.ButtonInactiveBackgroundColor = Microsoft.UI.Colors.Transparent;

                var currentTheme = Application.Current.RequestedTheme == ApplicationTheme.Dark
                    ? ElementTheme.Dark
                    : ElementTheme.Light;
                UpdateTitleBarTheme(currentTheme);
            }
        }

        private void AppTitleBar_Loaded(object sender, RoutedEventArgs e) => UpdateTitleBarDragRectangles();

        private void AppTitleBar_SizeChanged(object sender, SizeChangedEventArgs e) => UpdateTitleBarDragRectangles();

        private void UpdateTitleBarDragRectangles()
        {
            if (!AppWindowTitleBar.IsCustomizationSupported() || AppTitleBar.XamlRoot == null) return;

            try
            {
                double scale = AppTitleBar.XamlRoot.RasterizationScale;
                int rightInset = this.AppWindow.TitleBar.RightInset;
                if (rightInset > 0)
                {
                    RightPaddingColumn.Width = new GridLength(rightInset / scale);
                }

                var dragTransform = TitleBarDragRegion.TransformToVisual(null);
                var dragBounds = dragTransform.TransformBounds(new Windows.Foundation.Rect(0, 0, TitleBarDragRegion.ActualWidth, TitleBarDragRegion.ActualHeight));

                var dragRect = new RectInt32(
                    (int)Math.Round(dragBounds.X * scale),
                    (int)Math.Round(dragBounds.Y * scale),
                    (int)Math.Max(0, Math.Round(dragBounds.Width * scale)),
                    (int)Math.Max(0, Math.Round(dragBounds.Height * scale))
                );

                this.AppWindow.TitleBar.SetDragRectangles(new[] { dragRect });

                var nonClientInputSrc = InputNonClientPointerSource.GetForWindowId(this.AppWindow.Id);
                var utilTransform = TitleBarUtilitiesPanel.TransformToVisual(null);
                var utilBounds = utilTransform.TransformBounds(new Windows.Foundation.Rect(0, 0, TitleBarUtilitiesPanel.ActualWidth, TitleBarUtilitiesPanel.ActualHeight));

                var passthroughRect = new RectInt32(
                    (int)Math.Round(utilBounds.X * scale),
                    (int)Math.Round(utilBounds.Y * scale),
                    (int)Math.Max(0, Math.Round(utilBounds.Width * scale)),
                    (int)Math.Max(0, Math.Round(utilBounds.Height * scale))
                );

                nonClientInputSrc.SetRegionRects(NonClientRegionKind.Passthrough, new[] { passthroughRect });
            }
            catch
            {
                // Safely ignore if window handle / non-client region is not ready yet
            }
        }

        private void UpdateTitleBarTheme(ElementTheme theme)
        {
            if (AppWindowTitleBar.IsCustomizationSupported())
            {
                var titleBar = this.AppWindow.TitleBar;

                if (theme == ElementTheme.Dark)
                {
                    titleBar.ButtonForegroundColor = Microsoft.UI.Colors.White;
                    titleBar.ButtonHoverForegroundColor = Microsoft.UI.Colors.White;
                    titleBar.ButtonHoverBackgroundColor = Color.FromArgb(25, 255, 255, 255);
                    titleBar.ButtonPressedForegroundColor = Microsoft.UI.Colors.White;
                    titleBar.ButtonPressedBackgroundColor = Color.FromArgb(51, 255, 255, 255);
                }
                else
                {
                    titleBar.ButtonForegroundColor = Microsoft.UI.Colors.Black;
                    titleBar.ButtonHoverForegroundColor = Microsoft.UI.Colors.Black;
                    titleBar.ButtonHoverBackgroundColor = Color.FromArgb(25, 0, 0, 0);
                    titleBar.ButtonPressedForegroundColor = Microsoft.UI.Colors.Black;
                    titleBar.ButtonPressedBackgroundColor = Color.FromArgb(51, 0, 0, 0);
                }
            }

            if (ThemeToggleIcon != null && ThemeToggleText != null)
            {
                if (theme == ElementTheme.Dark)
                {
                    ThemeToggleIcon.Glyph = "\uE708"; // Moon icon (Dark active)
                    ThemeToggleText.Text = "Dark";
                }
                else
                {
                    ThemeToggleIcon.Glyph = "\uE706"; // Sun icon (Light active)
                    ThemeToggleText.Text = "Light";
                }
            }
        }

        private void RootGrid_KeyDown(object sender, KeyRoutedEventArgs e)
        {
            if (e.Key == Windows.System.VirtualKey.Escape && _drawerOpen)
            {
                CloseDrawer();
                e.Handled = true;
            }
        }

        private void MenuLibrary_Click(object sender, RoutedEventArgs e)
        {
            string active = ViewModel.ChangeDatabaseLibrary(ReferenceEquals(sender, MenuXcom) ? "XCOM" : "EPDL");
            MenuEpdl.IsChecked = active == "EPDL";
            MenuXcom.IsChecked = active == "XCOM";
            ActiveDatabaseText.Text = active == "XCOM" ? MenuXcom.Text : MenuEpdl.Text;
        }

        private void OpenDrawerNewButton_Click(object sender, RoutedEventArgs e)
        {
            ViewModel.IsLoadMode = false;
            OpenDrawer();
        }

        private void OpenDrawerLoadButton_Click(object sender, RoutedEventArgs e)
        {
            ViewModel.IsLoadMode = true;
            OpenDrawer();
        }

        private void CloseDrawerButton_Click(object sender, RoutedEventArgs e) => CloseDrawer();

        private void DrawerScrim_PointerPressed(object sender, PointerRoutedEventArgs e) => CloseDrawer();

        private void OpenDrawer()
        {
            if (_drawerOpen) return;
            _drawerOpen = true;
            CreateDrawer.Visibility = Visibility.Visible;
            DrawerScrim.IsHitTestVisible = true;
            AnimateDrawer("OpenDrawer");
        }

        private void AnimateDrawer(string storyboardName)
        {
            // A quick dismissal or reopen should continue from the current opacity.
            if (_drawerTransition != null)
            {
                double opacity = CreateDrawer.Opacity;
                _drawerTransition.Stop();
                CreateDrawer.Opacity = opacity;
                DrawerScrim.Opacity = opacity * 0.5;
            }
            _drawerTransition = (Storyboard)RootGrid.Resources[storyboardName];
            _drawerTransition.Begin();
        }

        private void OpenDrawerStoryboard_Completed(object sender, object e)
        {
            if (!_drawerOpen) return;

            CreateDrawer.Opacity = 1;
            DrawerScrim.Opacity = 0.5;
            _drawerTransition?.Stop();
            _drawerTransition = null;
            if (ViewModel.IsLoadMode) LibrarySearchBox.Focus(FocusState.Programmatic);
            else if (ViewModel.SelectedInputTabIndex == 0) ElementSearchBox.Focus(FocusState.Programmatic);
            else if (ViewModel.SelectedInputTabIndex == 1) FormulaBox.Focus(FocusState.Programmatic);
            else MixtureBox.Focus(FocusState.Programmatic);
        }

        private void CloseDrawer()
        {
            if (!_drawerOpen) return;
            _drawerOpen = false;
            ViewModel.IsRenamingCustomMaterial = false;
            DrawerScrim.IsHitTestVisible = false;
            AnimateDrawer("CloseDrawer");
        }

        private void CloseDrawerStoryboard_Completed(object sender, object e)
        {
            if (_drawerOpen) return;

            CreateDrawer.Visibility = Visibility.Collapsed;
            CreateDrawer.Opacity = 0;
            DrawerScrim.Opacity = 0;
            _drawerTransition?.Stop();
            _drawerTransition = null;
        }

        private void DrawerBody_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            // Reserve space for the library tabs, search box and composition preview.
            LibraryGrid.MaxHeight = Math.Max(200, e.NewSize.Height - 232);
        }

        private void LibraryDataGrid_Sorting(object sender, CommunityToolkit.WinUI.UI.Controls.DataGridColumnEventArgs e)
        {
            if (e.Column.Tag is not string sortTag) return;
            bool ascending = e.Column.SortDirection != CommunityToolkit.WinUI.UI.Controls.DataGridSortDirection.Ascending;
            foreach (var column in LibraryGrid.Columns)
            {
                if (column != e.Column) column.SortDirection = null;
            }
            e.Column.SortDirection = ascending
                ? CommunityToolkit.WinUI.UI.Controls.DataGridSortDirection.Ascending
                : CommunityToolkit.WinUI.UI.Controls.DataGridSortDirection.Descending;

            ViewModel.SortLibrary(sortTag, ascending);
            if (ViewModel.FilteredLibrary.Count > 0)
                LibraryGrid.ScrollIntoView(ViewModel.FilteredLibrary[0], null);
        }

        private async void OnTabChanged(object sender, SelectionChangedEventArgs e)
        {
            bool isTabChange = e.AddedItems.FirstOrDefault() is TabViewItem ||
                               e.RemovedItems.FirstOrDefault() is TabViewItem;

            if (!isTabChange) return;

            HoverTooltip.Visibility = Microsoft.UI.Xaml.Visibility.Collapsed;

            // Hide all plots while swapping tabs to prevent ghosting of stale data
            CrossSectionPlot.Opacity = 0;
            MacPlot.Opacity = 0;
            LacPlot.Opacity = 0;
            DepthPlot.Opacity = 0;
            ZeffPlot.Opacity = 0;
            BuildupPlot.Opacity = 0;
            ZeqPlot.Opacity = 0;

            try
            {
                await Task.Delay(50);

                if (ViewModel.ShowGrid) ViewModel.UpdateTablesCommand.Execute(null);
                else UpdatePlots();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"OnTabChanged error: {ex}");
            }
            finally
            {
                CrossSectionPlot.Opacity = 1;
                MacPlot.Opacity = 1;
                LacPlot.Opacity = 1;
                DepthPlot.Opacity = 1;
                ZeffPlot.Opacity = 1;
                BuildupPlot.Opacity = 1;
                ZeqPlot.Opacity = 1;
            }
        }

        private void MaterialListPanel_PointerPressed(object sender, PointerRoutedEventArgs e)
        {
            if (e.OriginalSource is FrameworkElement el)
            {
                if (el.DataContext is not Models.Material)
                {
                    ViewModel.SelectedMaterial = null;
                }
            }
        }

        private void Plot_Loaded(object sender, RoutedEventArgs e)
        {
            if (sender is ScottPlot.WinUI.WinUIPlot plot)
            {
                if (_initializedPlots.Contains(plot)) return;
                _initializedPlots.Add(plot);

                plot.UserInputProcessor.Disable();
                plot.Menu?.Clear();

                var menu = new MenuFlyout();
                var saveItem = new MenuFlyoutItem
                {
                    Text = "Export Chart",
                    Icon = new FontIcon { Glyph = "\uE74E" }
                };
                saveItem.Click += SaveSvg_Click;

                var settingsItem = new MenuFlyoutItem
                {
                    Text = "Chart Settings",
                    Icon = new FontIcon { Glyph = "\uE713" }
                };
                settingsItem.Click += (s, args) =>
                {
                    HiddenSettingsButton.Flyout.ShowAt(HiddenSettingsButton, new Microsoft.UI.Xaml.Controls.Primitives.FlyoutShowOptions
                    {
                        Placement = Microsoft.UI.Xaml.Controls.Primitives.FlyoutPlacementMode.BottomEdgeAlignedRight
                    });
                };

                menu.Items.Add(saveItem);
                menu.Items.Add(settingsItem);
                plot.ContextFlyout = menu;

                plot.PointerPressed += Plot_PointerPressed;
                plot.PointerMoved += Plot_PointerMoved;
                plot.PointerExited += Plot_PointerExited;

                UpdateSpecificPlot(plot);
            }
        }

        private void CrosshairToggleButton_Click(object sender, RoutedEventArgs e)
        {
            _isHoverGlobalEnabled = CrosshairToggleButton.IsChecked == true;
            if (!_isHoverGlobalEnabled)
            {
                HideCrosshairAndTooltip();
            }
        }

        private void HideCrosshairAndTooltip(WinUIPlot? specificPlot = null)
        {
            HoverTooltip.Visibility = Microsoft.UI.Xaml.Visibility.Collapsed;

            if (specificPlot != null)
            {
                if (_plotCrosshairs.TryGetValue(specificPlot, out var vLine))
                {
                    vLine.IsVisible = false;
                    specificPlot.Refresh();
                }
                return;
            }

            foreach (var kvp in _plotCrosshairs)
            {
                kvp.Value.IsVisible = false;
                kvp.Key.Refresh();
            }
        }

        private void Plot_PointerPressed(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e)
        {
            if (sender is ScottPlot.WinUI.WinUIPlot plotControl)
            {
                var props = e.GetCurrentPoint(plotControl).Properties;
                if (props.IsLeftButtonPressed)
                {
                    _isHoverGlobalEnabled = !_isHoverGlobalEnabled;
                    if (CrosshairToggleButton != null)
                    {
                        CrosshairToggleButton.IsChecked = _isHoverGlobalEnabled;
                    }

                    if (!_isHoverGlobalEnabled)
                    {
                        HideCrosshairAndTooltip(plotControl);
                    }
                    else
                    {
                        Plot_PointerMoved(sender, e);
                    }
                }
            }
        }

        private void Plot_PointerExited(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e)
        {
            HoverTooltip.Visibility = Microsoft.UI.Xaml.Visibility.Collapsed;
            if (sender is ScottPlot.WinUI.WinUIPlot plotControl)
            {
                if (_plotCrosshairs.TryGetValue(plotControl, out var vLine))
                {
                    vLine.IsVisible = false;
                    plotControl.Refresh();
                }
            }
        }

        private void Plot_PointerMoved(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e)
        {
            if (sender is ScottPlot.WinUI.WinUIPlot plotControl && (ViewModel.SelectedMaterial != null || ViewModel.IsCompareMode))
            {
                if (!_isHoverGlobalEnabled) return;

                var position = e.GetCurrentPoint(plotControl).Position;

                // Apply Windows Display Scaling (DPI) so ScottPlot calculates the exact physical pixel
                double scale = plotControl.XamlRoot?.RasterizationScale ?? 1.0;
                ScottPlot.Pixel mousePixel = new ScottPlot.Pixel(position.X * scale, position.Y * scale);
                ScottPlot.Coordinates mouseCoords = plotControl.Plot.GetCoordinates(mousePixel);

                PlotSettings? settings = null;
                if (plotControl == CrossSectionPlot) settings = ViewModel.CrossSectionSettings;
                else if (plotControl == MacPlot) settings = ViewModel.MacSettings;
                else if (plotControl == LacPlot) settings = ViewModel.LacSettings;
                else if (plotControl == DepthPlot) settings = ViewModel.DepthsSettings;
                else if (plotControl == ZeffPlot) settings = ViewModel.ZeffSettings;
                else if (plotControl == ZeqPlot) settings = ViewModel.ZeqSettings;
                else if (plotControl == BuildupPlot) settings = ViewModel.BuildupSettings;

                if (settings == null || !ViewModel.HoverDataMap.TryGetValue(settings, out var curves) || curves.Count == 0)
                {
                    HoverTooltip.Visibility = Microsoft.UI.Xaml.Visibility.Collapsed;
                    return;
                }

                double closestX = mouseCoords.X;
                if (!double.IsFinite(closestX) || closestX < plotControl.Plot.Axes.Bottom.Min ||
                    closestX > plotControl.Plot.Axes.Bottom.Max || mouseCoords.Y < plotControl.Plot.Axes.Left.Min ||
                    mouseCoords.Y > plotControl.Plot.Axes.Left.Max)
                {
                    HideCrosshairAndTooltip(plotControl);
                    return;
                }

                var hoverData = new List<HoverItem>();
                foreach (var curve in curves)
                {
                    // Evaluate each visible line at the same cursor energy, in plot coordinates.
                    if (!curve.TryGetY(closestX, out double yVal)) continue;
                    double displayY = settings.IsYLog ? Math.Pow(10, yVal) : yVal;

                    hoverData.Add(new HoverItem
                    {
                        Label = curve.Label,
                        ValueString = displayY.ToString("E4"),
                        ColorBrush = new Microsoft.UI.Xaml.Media.SolidColorBrush(curve.UiColor)
                    });
                }

                if (hoverData.Count == 0)
                {
                    HideCrosshairAndTooltip(plotControl);
                    return;
                }

                double displayX = settings.IsXLog ? Math.Pow(10, closestX) : closestX;
                HoverHeader.Text = $"Energy {displayX:G7} MeV";

                HoverItems.ItemsSource = hoverData;
                HoverTooltip.Visibility = Microsoft.UI.Xaml.Visibility.Visible;

                var relativePos = e.GetCurrentPoint(RootGrid).Position;

                HoverTooltip.UpdateLayout();
                double tooltipWidth = HoverTooltip.ActualWidth;
                double tooltipHeight = HoverTooltip.ActualHeight;

                double newX = relativePos.X + 20;
                double newY = relativePos.Y + 20;

                if (newX + tooltipWidth > RootGrid.ActualWidth) newX = relativePos.X - tooltipWidth - 20;
                if (newY + tooltipHeight > RootGrid.ActualHeight) newY = relativePos.Y - tooltipHeight - 20;

                Canvas.SetLeft(HoverTooltip, Math.Max(0, newX));
                Canvas.SetTop(HoverTooltip, Math.Max(0, newY));

                ScottPlot.Plottables.VerticalLine? vLine;
                if (!_plotCrosshairs.TryGetValue(plotControl, out vLine) || !plotControl.Plot.GetPlottables().Contains(vLine))
                {
                    vLine = plotControl.Plot.Add.VerticalLine(0, 1, ScottPlot.Colors.Gray);
                    vLine.LinePattern = ScottPlot.LinePattern.Dashed;
                    _plotCrosshairs[plotControl] = vLine;
                }

                vLine.X = closestX;
                vLine.IsVisible = true;
                plotControl.Refresh();
            }
        }

        private WinUIPlot GetActivePlot()
        {
            return ViewModel.SelectedMainTabIndex switch
            {
                0 => CrossSectionPlot,
                1 => MacPlot,
                2 => LacPlot,
                3 => DepthPlot,
                4 => ZeffPlot,
                5 => ViewModel.IsBuildupPlotActive ? BuildupPlot : ZeqPlot,
                _ => CrossSectionPlot
            };
        }

        private void UpdatePlots()
        {
            UpdateSpecificPlot(GetActivePlot());
        }

        private void UpdateSpecificPlot(WinUIPlot plot)
        {
            if (plot == null) return;

            if (plot == CrossSectionPlot) ViewModel.PlotTo(plot.Plot);
            else if (plot == MacPlot) ViewModel.PlotMacTo(plot.Plot);
            else if (plot == LacPlot) ViewModel.PlotLacTo(plot.Plot);
            else if (plot == DepthPlot) ViewModel.PlotDepthTo(plot.Plot);
            else if (plot == ZeffPlot) ViewModel.PlotZeffTo(plot.Plot);
            else if (plot == ZeqPlot) ViewModel.PlotZeqTo(plot.Plot);
            else if (plot == BuildupPlot) ViewModel.PlotBuildupTo(plot.Plot);

            plot.Refresh();
        }

        private readonly System.Threading.SemaphoreSlim _dialogSemaphore = new(1, 1);

        private async void ShowAlertDialog(string message, string title)
        {
            try
            {
                await ShowQueuedDialogAsync(title, message, null, "OK");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"ShowAlertDialog error: {ex}");
            }
        }

        private async Task<bool> ShowConfirmationDialog(string title, string message, string primaryButtonText)
        {
            try
            {
                return await ShowQueuedDialogAsync(title, message, primaryButtonText, "Cancel");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"ShowConfirmationDialog error: {ex}");
                return false;
            }
        }

        private Task<bool> ShowQueuedDialogAsync(string title, string message, string? primaryButtonText, string closeButtonText)
        {
            var tcs = new TaskCompletionSource<bool>();
            bool enqueued = this.DispatcherQueue.TryEnqueue(async () =>
            {
                bool acquired = false;
                try
                {
                    await _dialogSemaphore.WaitAsync();
                    acquired = true;

                    var xamlRoot = this.Content?.XamlRoot;
                    if (xamlRoot == null)
                    {
                        tcs.TrySetResult(false);
                        return;
                    }

                    var dialog = new ContentDialog
                    {
                        RequestedTheme = RootGrid.ActualTheme,
                        Title = title,
                        Content = message,
                        CloseButtonText = closeButtonText,
                        XamlRoot = xamlRoot
                    };

                    if (!string.IsNullOrEmpty(primaryButtonText))
                    {
                        dialog.PrimaryButtonText = primaryButtonText;
                        dialog.DefaultButton = ContentDialogButton.Close;
                    }

                    var result = await dialog.ShowAsync();
                    tcs.TrySetResult(result == ContentDialogResult.Primary);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"ContentDialog error: {ex}");
                    tcs.TrySetResult(false);
                }
                finally
                {
                    if (acquired) _dialogSemaphore.Release();
                }
            });

            if (!enqueued)
                tcs.TrySetResult(false);

            return tcs.Task;
        }

        private void ThemeToggle_Click(object sender, RoutedEventArgs e)
        {
            if (ViewModel.IsDarkMode)
            {
                ThemeLight_Click(sender, e);
            }
            else
            {
                ThemeDark_Click(sender, e);
            }
        }

        private void ThemeLight_Click(object sender, RoutedEventArgs e)
        {
            RootGrid.RequestedTheme = ElementTheme.Light;
            ViewModel.IsDarkMode = false;
            UpdateTitleBarTheme(ElementTheme.Light);
            UpdateAllPlots();
            SaveThemePreference("Light");
        }

        private void ThemeDark_Click(object sender, RoutedEventArgs e)
        {
            RootGrid.RequestedTheme = ElementTheme.Dark;
            ViewModel.IsDarkMode = true;
            UpdateTitleBarTheme(ElementTheme.Dark);
            UpdateAllPlots();
            SaveThemePreference("Dark");
        }

        private readonly string _themeFilePath = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Panex", "theme.txt");

        private void LoadThemePreference()
        {
            try
            {
                if (System.IO.File.Exists(_themeFilePath))
                {
                    string theme = System.IO.File.ReadAllText(_themeFilePath).Trim();
                    if (theme == "Dark")
                    {
                        RootGrid.RequestedTheme = ElementTheme.Dark;
                        if (ViewModel != null) ViewModel.IsDarkMode = true;
                        UpdateTitleBarTheme(ElementTheme.Dark);
                    }
                    else
                    {
                        RootGrid.RequestedTheme = ElementTheme.Light;
                        if (ViewModel != null) ViewModel.IsDarkMode = false;
                        UpdateTitleBarTheme(ElementTheme.Light);
                    }
                }
                else
                {
                    bool isDark = Application.Current.RequestedTheme == ApplicationTheme.Dark;
                    if (ViewModel != null) ViewModel.IsDarkMode = isDark;
                    UpdateTitleBarTheme(isDark ? ElementTheme.Dark : ElementTheme.Light);
                }
            }
            catch { /* Silently fail and use OS default if file can't be read */ }
        }

        private void SaveThemePreference(string theme)
        {
            try
            {
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(_themeFilePath)!);
                System.IO.File.WriteAllText(_themeFilePath, theme);
            }
            catch { /* Silently fail if file can't be written */ }
        }

        private void UpdateAllPlots()
        {
            UpdateSpecificPlot(CrossSectionPlot);
            UpdateSpecificPlot(MacPlot);
            UpdateSpecificPlot(LacPlot);
            UpdateSpecificPlot(DepthPlot);
            UpdateSpecificPlot(ZeffPlot);
            UpdateSpecificPlot(ZeqPlot);
            UpdateSpecificPlot(BuildupPlot);
        }

        private void MaterialListView_KeyDown(object sender, KeyRoutedEventArgs e)
        {
            if (e.Key == Windows.System.VirtualKey.Delete)
            {
                if (ViewModel.CanDeleteMaterial)
                {
                    ViewModel.DeleteMaterialCommand.Execute(null);
                    e.Handled = true;
                }
            }
        }

        private async void SaveSvg_Click(object sender, RoutedEventArgs e)
        {
            var activePlot = GetActivePlot();
            if (activePlot == null) return;

            try
            {
                var picker = new Windows.Storage.Pickers.FileSavePicker();
                var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
                WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);

                picker.SuggestedStartLocation = Windows.Storage.Pickers.PickerLocationId.PicturesLibrary;
                picker.FileTypeChoices.Add("Scalable Vector Graphics", new List<string>() { ".svg" });
                picker.FileTypeChoices.Add("PNG Image", new List<string>() { ".png" });

                string tabSuffix = ViewModel.SelectedMainTabIndex switch
                {
                    0 => "CrossSection",
                    1 => "MassAttenuation",
                    2 => "LinearAttenuation",
                    3 => "Depths",
                    4 => "EffectiveZ",
                    5 => ViewModel.IsBuildupPlotActive ? "Buildup" : "EquivalentZ",
                    _ => "Plot"
                };
                string materialName = ViewModel.IsCompareMode
                    ? "Comparison"
                    : (ViewModel.SelectedMaterial?.Name ?? "Panex");
                var invalidChars = System.IO.Path.GetInvalidFileNameChars();
                string safeMaterialName = string.Concat(materialName.Select(c => Array.IndexOf(invalidChars, c) >= 0 ? '_' : c)).Trim();
                if (string.IsNullOrWhiteSpace(safeMaterialName)) safeMaterialName = "Panex";
                picker.SuggestedFileName = $"{safeMaterialName}_{tabSuffix}";

                var file = await picker.PickSaveFileAsync();
                if (file != null)
                {
                    HideCrosshairAndTooltip(activePlot);
                    ChartViewModel.Export(activePlot.Plot, file.Path);
                    activePlot.Refresh();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"SaveSvg_Click error: {ex}");
                ShowAlertDialog($"Could not export chart:\n{ex.Message}", "Export Error");
            }
        }

        private void DrawerDragHandle_DragDelta(object sender, Microsoft.UI.Xaml.Controls.Primitives.DragDeltaEventArgs e)
        {
            if (!_drawerOpen) return;

            double maxWidth = CreateDrawer.MaxWidth;
            CreateDrawer.Width = Math.Clamp(CreateDrawer.ActualWidth - e.HorizontalChange, Math.Min(520, maxWidth), maxWidth);
        }
    }
}

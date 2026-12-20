using CommunityToolkit.Mvvm.ComponentModel;
using System;

namespace Panex.ViewModels
{
    public partial class CurveStyle : ObservableObject
    {
        private readonly Action _repaint;

        private readonly Windows.UI.Color _defaultColor;
        private Windows.UI.Color _themeColor;
        private readonly ScottPlot.LinePattern _defaultPattern;
        private readonly double _defaultLineWidth;

        [ObservableProperty]
        private string name = string.Empty;

        [ObservableProperty]
        private Windows.UI.Color uiColor;

        [ObservableProperty]
        private ScottPlot.LinePattern selectedPattern;

        [ObservableProperty]
        private double lineWidth;

        public ScottPlot.LinePattern[] AvailablePatterns { get; } = new[]
        {
            ScottPlot.LinePattern.Solid,
            ScottPlot.LinePattern.Dashed,
            ScottPlot.LinePattern.Dotted,
            ScottPlot.LinePattern.DenselyDashed,
        };

        public ScottPlot.Color SpColor => ScottPlot.Color.FromARGB((uint)((UiColor.A << 24) | (UiColor.R << 16) | (UiColor.G << 8) | UiColor.B));

        public CurveStyle(string name, Windows.UI.Color defaultColor, ScottPlot.LinePattern defaultPattern, Action repaint)
        {
            Name = name;
            _repaint = repaint;

            _defaultColor = defaultColor;
            _defaultPattern = defaultPattern;
            _defaultLineWidth = 2.0;

            UiColor = _themeColor = defaultColor;
            SelectedPattern = defaultPattern;
            LineWidth = _defaultLineWidth;
        }

        // Keep custom colors intact when switching between the light and dark plot backgrounds.
        public void ApplyTheme(bool dark)
        {
            bool useDefault = UiColor == _themeColor;
            _themeColor = (_defaultColor.R, _defaultColor.G, _defaultColor.B) switch
            {
                (0, 0, 0) => dark ? Microsoft.UI.Colors.WhiteSmoke : Microsoft.UI.Colors.Black,
                (255, 0, 0) => dark ? Microsoft.UI.Colors.Salmon : Microsoft.UI.Colors.Crimson,
                (0, 0, 255) => dark ? Microsoft.UI.Colors.DeepSkyBlue : Microsoft.UI.Colors.RoyalBlue,
                (0, 128, 0) => dark ? Microsoft.UI.Colors.MediumSpringGreen : Microsoft.UI.Colors.SeaGreen,
                (128, 0, 128) or (139, 0, 139) => dark ? Microsoft.UI.Colors.Plum : _defaultColor,
                (0, 255, 255) => dark ? Microsoft.UI.Colors.Cyan : Microsoft.UI.Colors.DarkCyan,
                (0, 128, 128) or (0, 139, 139) => dark ? Microsoft.UI.Colors.Turquoise : _defaultColor,
                (0, 0, 128) => dark ? Microsoft.UI.Colors.LightSteelBlue : _defaultColor,
                (165, 42, 42) => dark ? Microsoft.UI.Colors.SandyBrown : _defaultColor,
                _ => _defaultColor
            };
            if (useDefault) UiColor = _themeColor;
        }

        public void ResetToDefaults()
        {
            UiColor = _themeColor;
            SelectedPattern = _defaultPattern;
            LineWidth = _defaultLineWidth;
        }

        partial void OnUiColorChanged(Windows.UI.Color value) => _repaint?.Invoke();
        partial void OnSelectedPatternChanged(ScottPlot.LinePattern value) => _repaint?.Invoke();
        partial void OnLineWidthChanged(double value)
        {
            if (!double.IsFinite(value)) { LineWidth = _defaultLineWidth; return; }
            _repaint();
        }
    }
}

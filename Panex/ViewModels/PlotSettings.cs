using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.ObjectModel;

namespace Panex.ViewModels
{
    public partial class PlotSettings : ObservableObject
    {
        private readonly Action _repaint;

        private readonly bool _defaultIsXLog;
        private readonly bool _defaultIsYLog;
        private bool _defaultShowMinorGrid;

        [ObservableProperty] private bool isXLog;
        [ObservableProperty] private bool isYLog;
        [ObservableProperty] private bool showMajorGrid = true;
        [ObservableProperty] private bool showMinorGrid;

        [ObservableProperty] private bool useCustomXLimits;
        [ObservableProperty] private double xMin = 0.001;
        [ObservableProperty] private double xMax = 100000.0;

        [ObservableProperty] private bool useCustomYLimits;
        [ObservableProperty] private double yMin = 0.0001;
        [ObservableProperty] private double yMax = 10000.0;

        public ObservableCollection<CurveStyle> CurveStyles { get; } = new();

        public bool HasCustomXRange => UseCustomXLimits && IsValidRange(XMin, XMax, IsXLog);
        public bool HasCustomYRange => UseCustomYLimits && IsValidRange(YMin, YMax, IsYLog);
        public string RangeHint => (UseCustomXLimits && !HasCustomXRange) || (UseCustomYLimits && !HasCustomYRange)
            ? "Using automatic limits. The minimum must be below the maximum. Log limits must be positive." : "";

        internal static bool IsValidRange(double min, double max, bool log) =>
            double.IsFinite(min) && double.IsFinite(max) && double.IsFinite(max - min) && min < max &&
            (!log || (min > 0 && Math.Log10(min) < Math.Log10(max)));

        public PlotSettings(bool isXLog, bool isYLog, Action repaint)
        {
            _repaint = repaint;

            _defaultIsXLog = isXLog;
            _defaultIsYLog = isYLog;

            IsXLog = isXLog;
            IsYLog = isYLog;
        }

        // Capture after initialization so Reset restores this plot's minor grid setting
        public void CaptureDefaults()
        {
            _defaultShowMinorGrid = ShowMinorGrid;
        }

        [RelayCommand]
        private void ResetToDefaults()
        {
            IsXLog = _defaultIsXLog;
            IsYLog = _defaultIsYLog;
            ShowMinorGrid = _defaultShowMinorGrid;
            ShowMajorGrid = true;

            UseCustomXLimits = false;
            UseCustomYLimits = false;
            XMin = 0.001;
            XMax = 100000;
            YMin = 0.0001;
            YMax = 10000;

            foreach (var style in CurveStyles)
            {
                style.ResetToDefaults();
            }
        }

        private void RangeChanged()
        {
            OnPropertyChanged(nameof(RangeHint));
            _repaint();
        }

        partial void OnIsXLogChanged(bool value) => RangeChanged();
        partial void OnIsYLogChanged(bool value) => RangeChanged();
        partial void OnShowMajorGridChanged(bool value) => _repaint?.Invoke();
        partial void OnShowMinorGridChanged(bool value) => _repaint?.Invoke();
        partial void OnUseCustomXLimitsChanged(bool value) => RangeChanged();
        partial void OnXMinChanged(double value) => RangeChanged();
        partial void OnXMaxChanged(double value) => RangeChanged();
        partial void OnUseCustomYLimitsChanged(bool value) => RangeChanged();
        partial void OnYMinChanged(double value) => RangeChanged();
        partial void OnYMaxChanged(double value) => RangeChanged();
    }
}

using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Controls;
using System.Runtime.InteropServices;

namespace ScreenOCR.Views
{
    /// <summary>
    /// Fullscreen transparent overlay (covering all monitors) that lets the user
    /// drag-select a rectangular region. Returns the selected region in DEVICE PIXELS
    /// (physical screen coordinates), ready for GDI screen capture.
    /// </summary>
    public partial class RegionSelectorWindow : Window
    {
        private Point _startPoint;
        private bool _isSelecting;

        /// <summary>The selected region in device pixels, or null if cancelled.</summary>
        public System.Drawing.Rectangle? SelectedRegion { get; private set; }

        // ── Win32 for accurate virtual screen bounds in device pixels ──
        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int nIndex);

        private const int SM_XVIRTUALSCREEN = 76;
        private const int SM_YVIRTUALSCREEN = 77;
        private const int SM_CXVIRTUALSCREEN = 78;
        private const int SM_CYVIRTUALSCREEN = 79;

        public RegionSelectorWindow()
        {
            InitializeComponent();

            // Cover the entire virtual screen (all monitors) using device pixels,
            // then convert to WPF units (DIPs) for window placement.
            int vx = GetSystemMetrics(SM_XVIRTUALSCREEN);
            int vy = GetSystemMetrics(SM_YVIRTUALSCREEN);
            int vw = GetSystemMetrics(SM_CXVIRTUALSCREEN);
            int vh = GetSystemMetrics(SM_CYVIRTUALSCREEN);

            // Use the primary screen's DPI for the WPF window placement.
            // PerMonitorV2 in the manifest makes WPF handle per-monitor DPI for input coords.
            var source = System.Windows.PresentationSource.FromVisual(this);
            double dpiScale = 1.0;
            if (source?.CompositionTarget != null)
                dpiScale = source.CompositionTarget.TransformToDevice.M11;
            else
                dpiScale = GetPrimaryDpiScale();

            Left = vx / dpiScale;
            Top = vy / dpiScale;
            Width = vw / dpiScale;
            Height = vh / dpiScale;

            _dpiScale = dpiScale;
            _virtualOriginX = vx;
            _virtualOriginY = vy;

            Loaded += (_, _) => CenterHint();
            KeyDown += OnKeyDown;
            MouseDown += OnMouseDown;
            MouseMove += OnMouseMove;
            MouseUp += OnMouseUp;
        }

        private double _dpiScale;
        private int _virtualOriginX;
        private int _virtualOriginY;

        private double GetPrimaryDpiScale()
        {
            using var g = System.Drawing.Graphics.FromHwnd(IntPtr.Zero);
            return g.DpiX / 96.0;
        }

        private void CenterHint()
        {
            Canvas.SetLeft(HintBorder, (ActualWidth - HintBorder.ActualWidth) / 2);
            Canvas.SetTop(HintBorder, 40);
        }

        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                SelectedRegion = null;
                DialogResult = false;
            }
        }

        private void OnMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton != MouseButtonState.Pressed) return;

            _startPoint = e.GetPosition(RootCanvas);
            _isSelecting = true;

            HintBorder.Visibility = Visibility.Collapsed;
            SelectionRect.Visibility = Visibility.Visible;
            SizeLabel.Visibility = Visibility.Visible;

            Canvas.SetLeft(SelectionRect, _startPoint.X);
            Canvas.SetTop(SelectionRect, _startPoint.Y);
            SelectionRect.Width = 0;
            SelectionRect.Height = 0;

            CaptureMouse();
        }

        private void OnMouseMove(object sender, MouseEventArgs e)
        {
            if (!_isSelecting) return;

            var current = e.GetPosition(RootCanvas);

            double x = Math.Min(_startPoint.X, current.X);
            double y = Math.Min(_startPoint.Y, current.Y);
            double w = Math.Abs(current.X - _startPoint.X);
            double h = Math.Abs(current.Y - _startPoint.Y);

            Canvas.SetLeft(SelectionRect, x);
            Canvas.SetTop(SelectionRect, y);
            SelectionRect.Width = w;
            SelectionRect.Height = h;

            // Update size label — show device-pixel size for accuracy
            int devW = (int)Math.Round(w * _dpiScale);
            int devH = (int)Math.Round(h * _dpiScale);
            SizeText.Text = $"{devW} × {devH}";

            // Position label above/below selection depending on space
            double labelX = x;
            double labelY = y - 28;
            if (labelY < 0) labelY = y + h + 6;
            Canvas.SetLeft(SizeLabel, labelX);
            Canvas.SetTop(SizeLabel, labelY);
        }

        private void OnMouseUp(object sender, MouseButtonEventArgs e)
        {
            if (!_isSelecting) return;
            _isSelecting = false;
            ReleaseMouseCapture();

            var current = e.GetPosition(RootCanvas);

            double x = Math.Min(_startPoint.X, current.X);
            double y = Math.Min(_startPoint.Y, current.Y);
            double w = Math.Abs(current.X - _startPoint.X);
            double h = Math.Abs(current.Y - _startPoint.Y);

            if (w < 3 || h < 3)
            {
                // Too small — treat as cancel, reset for another try
                SelectionRect.Visibility = Visibility.Collapsed;
                SizeLabel.Visibility = Visibility.Collapsed;
                HintBorder.Visibility = Visibility.Visible;
                return;
            }

            // Convert from WPF DIPs (relative to overlay window) to absolute device pixels
            int devX = _virtualOriginX + (int)Math.Round(x * _dpiScale);
            int devY = _virtualOriginY + (int)Math.Round(y * _dpiScale);
            int devW = (int)Math.Round(w * _dpiScale);
            int devH = (int)Math.Round(h * _dpiScale);

            SelectedRegion = new System.Drawing.Rectangle(devX, devY, devW, devH);
            DialogResult = true;
        }

        /// <summary>
        /// Shows the overlay and returns the selected region, or null if cancelled.
        /// </summary>
        public static System.Drawing.Rectangle? PromptForRegion()
        {
            var window = new RegionSelectorWindow();
            var result = window.ShowDialog();
            return result == true ? window.SelectedRegion : null;
        }
    }
}

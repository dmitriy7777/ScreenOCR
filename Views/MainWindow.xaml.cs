using System.Windows;
using ScreenOCR.Services;
using ScreenOCR.ViewModels;

namespace ScreenOCR.Views
{
    public partial class MainWindow : Window
    {
        private MainViewModel _vm = null!;
        private GlobalHotkeyService? _hotkey;

        public MainWindow()
        {
            InitializeComponent();
            _vm = new MainViewModel(this);
            DataContext = _vm;

            Loaded += OnLoaded;
            Closed += OnClosed;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            // Register Ctrl+Shift+S as global hotkey (id=1)
            // VK_S = 0x53
            _hotkey = new GlobalHotkeyService(
                this,
                id: 1,
                modifiers: GlobalHotkeyService.MOD_CONTROL | GlobalHotkeyService.MOD_SHIFT,
                virtualKey: 0x53,
                onPressed: () => _vm.CaptureAndRecognize());
        }

        private void OnClosed(object? sender, System.EventArgs e)
        {
            _hotkey?.Dispose();
            _vm.Dispose();
        }
    }
}

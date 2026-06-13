using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace ScreenOCR.Services
{
    /// <summary>
    /// Registers a global hotkey (works even when the app is not focused)
    /// using the Win32 RegisterHotKey API.
    /// </summary>
    public class GlobalHotkeyService : IDisposable
    {
        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private const int WM_HOTKEY = 0x0312;

        // Modifier flags
        public const uint MOD_CONTROL = 0x0002;
        public const uint MOD_SHIFT = 0x0004;
        public const uint MOD_ALT = 0x0001;

        private readonly int _id;
        private readonly HwndSource _source;
        private readonly Action _onPressed;

        public GlobalHotkeyService(Window window, int id, uint modifiers, uint virtualKey, Action onPressed)
        {
            _id = id;
            _onPressed = onPressed;

            var helper = new WindowInteropHelper(window);
            // Ensure the window has a HWND (window must be loaded/shown first)
            var hwnd = helper.EnsureHandle();
            _source = HwndSource.FromHwnd(hwnd)!;
            _source.AddHook(HwndHook);

            if (!RegisterHotKey(hwnd, _id, modifiers, virtualKey))
            {
                // Registration can fail if another app already owns this combination.
                // The app remains usable via the on-screen button.
            }
        }

        private IntPtr HwndHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_HOTKEY && wParam.ToInt32() == _id)
            {
                _onPressed();
                handled = true;
            }
            return IntPtr.Zero;
        }

        public void Dispose()
        {
            var hwnd = _source.Handle;
            UnregisterHotKey(hwnd, _id);
            _source.RemoveHook(HwndHook);
        }
    }
}

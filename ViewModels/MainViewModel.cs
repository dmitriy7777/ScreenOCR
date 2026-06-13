using System;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media.Imaging;
using ScreenOCR.Models;
using ScreenOCR.Services;
using ScreenOCR.Views;

namespace ScreenOCR.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged, IDisposable
    {
        private readonly OcrService _ocr = new();
        private Bitmap? _lastScreenshot;

        public OcrLanguage[] Languages => OcrLanguage.Available;

        private OcrLanguage _selectedLanguage = OcrLanguage.Available[0];
        public OcrLanguage SelectedLanguage
        {
            get => _selectedLanguage;
            set { _selectedLanguage = value; OnPropertyChanged(); }
        }

        private BitmapSource? _previewImage;
        public BitmapSource? PreviewImage
        {
            get => _previewImage;
            set { _previewImage = value; OnPropertyChanged(); OnPropertyChanged(nameof(HasPreview)); }
        }

        public bool HasPreview => _previewImage != null;

        private string _recognizedText = "";
        public string RecognizedText
        {
            get => _recognizedText;
            set { _recognizedText = value; OnPropertyChanged(); }
        }

        private string _statusText = "Готово. Нажмите «Сделать скриншот» или Ctrl+Shift+S";
        public string StatusText
        {
            get => _statusText;
            set { _statusText = value; OnPropertyChanged(); }
        }

        private string _confidenceText = "";
        public string ConfidenceText
        {
            get => _confidenceText;
            set { _confidenceText = value; OnPropertyChanged(); }
        }

        private bool _autoCopyToClipboard = true;
        public bool AutoCopyToClipboard
        {
            get => _autoCopyToClipboard;
            set { _autoCopyToClipboard = value; OnPropertyChanged(); }
        }

        public RelayCommand CaptureCommand { get; }
        public RelayCommand CopyTextCommand { get; }

        private readonly Window _ownerWindow;

        public MainViewModel(Window ownerWindow)
        {
            _ownerWindow = ownerWindow;
            CaptureCommand = new RelayCommand(CaptureAndRecognize);
            CopyTextCommand = new RelayCommand(CopyText, () => !string.IsNullOrWhiteSpace(RecognizedText));
        }

        /// <summary>
        /// Opens the region selector overlay, captures the chosen area,
        /// runs OCR with the selected language, and shows results.
        /// </summary>
        public void CaptureAndRecognize()
        {
            try
            {
                // Hide main window temporarily so it doesn't appear in the screenshot
                _ownerWindow.Hide();
                System.Threading.Thread.Sleep(150); // give the OS time to redraw

                var region = RegionSelectorWindow.PromptForRegion();

                _ownerWindow.Show();
                _ownerWindow.Activate();

                if (region == null)
                {
                    StatusText = "Выбор области отменён.";
                    return;
                }

                StatusText = "Захват экрана...";

                _lastScreenshot?.Dispose();
                _lastScreenshot = ScreenCaptureService.CaptureRegion(region.Value);

                PreviewImage = ScreenCaptureService.ToBitmapSource(_lastScreenshot);

                StatusText = $"Распознавание текста ({SelectedLanguage.DisplayName})...";

                var (text, confidence) = _ocr.RecognizeWithConfidence(_lastScreenshot, SelectedLanguage.Code);

                RecognizedText = text;
                ConfidenceText = confidence > 0 ? $"уверенность: {confidence:0}%" : "";

                if (string.IsNullOrWhiteSpace(text))
                {
                    StatusText = "Текст не найден в выбранной области.";
                }
                else
                {
                    StatusText = $"Готово · {text.Length} символов · {SelectedLanguage.DisplayName}";

                    if (AutoCopyToClipboard)
                    {
                        Clipboard.SetText(text);
                        StatusText += " · скопировано в буфер";
                    }
                }
            }
            catch (Exception ex)
            {
                _ownerWindow.Show();
                StatusText = $"Ошибка: {ex.Message}";
                MessageBox.Show(ex.Message, "Ошибка OCR",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void CopyText()
        {
            if (!string.IsNullOrWhiteSpace(RecognizedText))
            {
                Clipboard.SetText(RecognizedText);
                StatusText = "Текст скопирован в буфер обмена.";
            }
        }

        public void Dispose()
        {
            _ocr.Dispose();
            _lastScreenshot?.Dispose();
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}

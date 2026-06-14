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
        private Rectangle? _fixedRegion;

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
            set
            {
                _recognizedText = value;
                OnPropertyChanged();
                CopyTextCommand?.RaiseCanExecuteChanged();
            }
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

        public bool HasFixedRegion => _fixedRegion.HasValue;

        public string FixedRegionText => _fixedRegion is { } region
            ? $"Фиксированная область: {region.Width} × {region.Height}"
            : "Фиксированная область не выбрана";

        public RelayCommand CaptureCommand { get; }
        public RelayCommand SelectFixedRegionCommand { get; }
        public RelayCommand CaptureFixedRegionCommand { get; }
        public RelayCommand ClearFixedRegionCommand { get; }
        public RelayCommand CopyTextCommand { get; }
        public RelayCommand ExitCommand { get; }

        private readonly Window _ownerWindow;

        public MainViewModel(Window ownerWindow)
        {
            _ownerWindow = ownerWindow;
            CaptureCommand = new RelayCommand(CaptureAndRecognize);
            SelectFixedRegionCommand = new RelayCommand(SelectFixedRegion);
            CaptureFixedRegionCommand = new RelayCommand(CaptureFixedRegion);
            ClearFixedRegionCommand = new RelayCommand(ClearFixedRegion, () => HasFixedRegion);
            CopyTextCommand = new RelayCommand(CopyText, () => !string.IsNullOrWhiteSpace(RecognizedText));
            ExitCommand = new RelayCommand(_ownerWindow.Close);
        }

        /// <summary>
        /// Opens the region selector overlay, captures the chosen area,
        /// runs OCR with the selected language, and shows results.
        /// </summary>
        public void CaptureAndRecognize()
        {
            try
            {
                var region = PromptForRegionWithHiddenWindow();

                if (region == null)
                {
                    StatusText = "Выбор области отменён.";
                    return;
                }

                CaptureAndRecognizeRegion(region.Value);
            }
            catch (Exception ex)
            {
                ShowOcrError(ex);
            }
        }

        private void SelectFixedRegion()
        {
            try
            {
                var region = PromptForRegionWithHiddenWindow();

                if (region == null)
                {
                    StatusText = "Выбор фиксированной области отменён.";
                    return;
                }

                _fixedRegion = region.Value;
                OnPropertyChanged(nameof(HasFixedRegion));
                OnPropertyChanged(nameof(FixedRegionText));
                CaptureFixedRegionCommand.RaiseCanExecuteChanged();
                ClearFixedRegionCommand.RaiseCanExecuteChanged();

                StatusText = $"Фиксированная область выбрана: {_fixedRegion.Value.Width} × {_fixedRegion.Value.Height}.";
            }
            catch (Exception ex)
            {
                ShowOcrError(ex);
            }
        }

        private void CaptureFixedRegion()
        {
            if (_fixedRegion == null)
            {
                SelectFixedRegion();

                if (_fixedRegion == null)
                {
                    return;
                }
            }

            try
            {
                CaptureAndRecognizeRegion(_fixedRegion.Value);
            }
            catch (Exception ex)
            {
                ShowOcrError(ex);
            }
        }

        private void ClearFixedRegion()
        {
            _fixedRegion = null;
            OnPropertyChanged(nameof(HasFixedRegion));
            OnPropertyChanged(nameof(FixedRegionText));
            CaptureFixedRegionCommand.RaiseCanExecuteChanged();
            ClearFixedRegionCommand.RaiseCanExecuteChanged();
            StatusText = "Фиксированная область сброшена.";
        }

        private Rectangle? PromptForRegionWithHiddenWindow()
        {
            // Hide main window temporarily so it doesn't appear in the screenshot.
            _ownerWindow.Hide();
            System.Threading.Thread.Sleep(150); // give the OS time to redraw

            try
            {
                return RegionSelectorWindow.PromptForRegion();
            }
            finally
            {
                _ownerWindow.Show();
                _ownerWindow.Activate();
            }
        }

        private void CaptureAndRecognizeRegion(Rectangle region)
        {
            StatusText = "Захват экрана...";

            _lastScreenshot?.Dispose();
            _lastScreenshot = ScreenCaptureService.CaptureRegion(region);

            PreviewImage = ScreenCaptureService.ToBitmapSource(_lastScreenshot);

            StatusText = $"Распознавание текста ({SelectedLanguage.DisplayName})...";

            var (text, confidence) = _ocr.RecognizeWithConfidence(_lastScreenshot, SelectedLanguage.Code);

            RecognizedText = text;
            ConfidenceText = confidence > 0 ? $"уверенность: {confidence:0}%" : "";
            CopyTextCommand.RaiseCanExecuteChanged();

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

        private void ShowOcrError(Exception ex)
        {
            _ownerWindow.Show();
            StatusText = $"Ошибка: {ex.Message}";
            MessageBox.Show(ex.Message, "Ошибка OCR",
                MessageBoxButton.OK, MessageBoxImage.Warning);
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

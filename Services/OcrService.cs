using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using Tesseract;

namespace ScreenOCR.Services
{
    public class OcrService : IDisposable
    {
        private TesseractEngine? _engine;
        private string _currentLang = "";
        private readonly string _tessDataPath;

        public OcrService()
        {
            // tessdata folder is copied next to the executable
            _tessDataPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tessdata");
        }

        /// <summary>
        /// Recognizes text from a bitmap using the specified language code (e.g. "eng", "rus", "ukr").
        /// Lazily (re)initializes the Tesseract engine if the language changed.
        /// </summary>
        public string Recognize(Bitmap bitmap, string languageCode)
        {
            EnsureEngine(languageCode);

            using var pix = ConvertToPix(bitmap);
            using var page = _engine!.Process(pix);
            return page.GetText()?.Trim() ?? "";
        }

        /// <summary>
        /// Recognizes text and also returns mean confidence (0-100).
        /// </summary>
        public (string text, float confidence) RecognizeWithConfidence(Bitmap bitmap, string languageCode)
        {
            EnsureEngine(languageCode);

            using var pix = ConvertToPix(bitmap);
            using var page = _engine!.Process(pix);
            var text = page.GetText()?.Trim() ?? "";
            var confidence = page.GetMeanConfidence() * 100f;
            return (text, confidence);
        }

        private void EnsureEngine(string languageCode)
        {
            if (_engine != null && _currentLang == languageCode)
                return;

            _engine?.Dispose();

            if (!Directory.Exists(_tessDataPath))
                throw new DirectoryNotFoundException(
                    $"Папка tessdata не найдена: {_tessDataPath}\n" +
                    "Скачайте файлы .traineddata с https://github.com/tesseract-ocr/tessdata " +
                    "и положите в папку tessdata рядом с .exe");

            var trainedDataFile = Path.Combine(_tessDataPath, $"{languageCode}.traineddata");
            if (!File.Exists(trainedDataFile))
                throw new FileNotFoundException(
                    $"Файл языка не найден: {trainedDataFile}\n" +
                    $"Скачайте {languageCode}.traineddata с https://github.com/tesseract-ocr/tessdata " +
                    "и положите в папку tessdata.");

            _engine = new TesseractEngine(_tessDataPath, languageCode, EngineMode.Default);
            _currentLang = languageCode;
        }

        /// <summary>
        /// Converts a System.Drawing.Bitmap to a Tesseract Pix object via PNG bytes.
        /// </summary>
        private static Pix ConvertToPix(Bitmap bitmap)
        {
            using var ms = new MemoryStream();
            bitmap.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
            ms.Position = 0;
            return Pix.LoadFromMemory(ms.ToArray());
        }

        public void Dispose()
        {
            _engine?.Dispose();
        }
    }
}

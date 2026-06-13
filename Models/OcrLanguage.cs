namespace ScreenOCR.Models
{
    /// <summary>
    /// Represents an OCR language option.
    /// Code = Tesseract language code (tessdata filename without .traineddata)
    /// </summary>
    public class OcrLanguage
    {
        public string Code { get; set; } = "";
        public string DisplayName { get; set; } = "";

        public override string ToString() => DisplayName;

        public static readonly OcrLanguage[] Available = new[]
        {
            new OcrLanguage { Code = "eng", DisplayName = "English" },
            new OcrLanguage { Code = "rus", DisplayName = "Русский" },
            new OcrLanguage { Code = "ukr", DisplayName = "Українська" },
            new OcrLanguage { Code = "deu", DisplayName = "Deutsch" },
            new OcrLanguage { Code = "fra", DisplayName = "Français" },
            new OcrLanguage { Code = "spa", DisplayName = "Español" },
            new OcrLanguage { Code = "ita", DisplayName = "Italiano" },
            new OcrLanguage { Code = "pol", DisplayName = "Polski" },
            new OcrLanguage { Code = "nor", DisplayName = "Norsk" },
            new OcrLanguage { Code = "chi_sim", DisplayName = "中文 (简体)" },
            new OcrLanguage { Code = "jpn", DisplayName = "日本語" },
            new OcrLanguage { Code = "kor", DisplayName = "한국어" },
            new OcrLanguage { Code = "ara", DisplayName = "العربية" },
            new OcrLanguage { Code = "tur", DisplayName = "Türkçe" },
            new OcrLanguage { Code = "por", DisplayName = "Português" },
        };
    }
}

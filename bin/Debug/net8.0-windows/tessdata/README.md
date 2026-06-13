# Файлы языков для Tesseract OCR

Сюда нужно положить файлы `*.traineddata` для языков, которые вы хотите распознавать.

## Где скачать

Лучше брать из репозитория **tessdata_fast** (быстрые, компактные модели):
https://github.com/tesseract-ocr/tessdata_fast

Или **tessdata_best** для максимальной точности (файлы крупнее):
https://github.com/tesseract-ocr/tessdata_best

## Минимальный набор для этого приложения

Скачайте напрямую (правой кнопкой → Сохранить как, или через браузер):

- https://github.com/tesseract-ocr/tessdata_fast/raw/main/eng.traineddata
- https://github.com/tesseract-ocr/tessdata_fast/raw/main/rus.traineddata
- https://github.com/tesseract-ocr/tessdata_fast/raw/main/ukr.traineddata

Положите скачанные файлы прямо в эту папку (`tessdata/`).

## Добавление других языков

Список кодов языков (eng, rus, ukr, deu, fra, spa, ita, pol, nor, chi_sim,
jpn, kor, ara, tur, por и т.д.) соответствует кодам в `Models/OcrLanguage.cs`.
Скачайте соответствующий `<код>.traineddata` с того же репозитория и положите сюда.

## Важно

Файлы `.traineddata` копируются в выходную папку при сборке (см. `.csproj`,
`CopyToOutputDirectory = PreserveNewest`). После добавления новых файлов
пересоберите проект (`dotnet build`).

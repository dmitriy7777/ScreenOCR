# ScreenOCR

WPF-приложение для .NET 8: выделяете область экрана, делаете скриншот по кнопке
(или горячей клавише), приложение распознаёт текст на выбранном языке через Tesseract OCR.

## Возможности

- Выделение произвольной области экрана (overlay на весь виртуальный экран, поддержка нескольких мониторов)
- Захват скриншота выделенной области
- OCR-распознавание текста с выбором языка (русский, украинский, английский, и др.)
- Глобальная горячая клавиша **Ctrl+Shift+S** — работает даже когда окно приложения не в фокусе
- Автокопирование распознанного текста в буфер обмена
- Показ уверенности распознавания (confidence)
- Редактируемое поле с результатом — можно подправить текст перед копированием

---

## Установка

### 1. Требования
- Windows 10/11
- .NET 8 SDK: https://dotnet.microsoft.com/download

### 2. Скачайте языковые модели Tesseract

См. подробности в `tessdata/README.md`. Минимум для русского/украинского/английского:

```
tessdata/eng.traineddata
tessdata/rus.traineddata
tessdata/ukr.traineddata
```

Скачать можно отсюда: https://github.com/tesseract-ocr/tessdata_fast

### 3. Сборка и запуск

```bash
dotnet restore
dotnet build
dotnet run
```

---

## Как использовать

1. Запустите приложение
2. Выберите язык распознавания в выпадающем списке (можно менять перед каждым скриншотом)
3. Нажмите **«📷 Сделать скриншот»** или горячую клавишу **Ctrl+Shift+S**
4. Окно приложения временно скроется, экран затемнится
5. Зажмите левую кнопку мыши и выделите нужную область — отпустите кнопку
6. Esc — отмена выбора
7. Приложение автоматически распознает текст и покажет результат
8. Текст можно отредактировать и скопировать кнопкой «📋 Копировать»

---

## Добавление новых языков

1. Добавьте код языка в `Models/OcrLanguage.cs`:
```csharp
new OcrLanguage { Code = "fin", DisplayName = "Suomi" },
```
2. Скачайте соответствующий `fin.traineddata` в папку `tessdata/`
3. Пересоберите проект

Полный список кодов языков Tesseract:
https://github.com/tesseract-ocr/tessdata_fast (имена файлов без `.traineddata`)

---

## Архитектура

```
ScreenOCR/
├── Models/
│   └── OcrLanguage.cs           # Список поддерживаемых языков OCR
├── Services/
│   ├── ScreenCaptureService.cs  # Захват экрана через GDI (CopyFromScreen)
│   ├── OcrService.cs            # Распознавание текста через Tesseract
│   └── GlobalHotkeyService.cs   # Глобальная горячая клавиша (Win32 RegisterHotKey)
├── ViewModels/
│   ├── MainViewModel.cs         # MVVM-логика: захват → OCR → отображение
│   └── RelayCommand.cs          # ICommand-обёртка для биндинга кнопок
├── Views/
│   ├── MainWindow.xaml(.cs)     # Главное окно
│   └── RegionSelectorWindow.xaml(.cs)  # Полноэкранный overlay для выбора области
└── tessdata/                     # Языковые модели Tesseract (.traineddata)
```

### Как это работает

1. **RegionSelectorWindow** — прозрачное окно поверх всех окон и мониторов.
   Пользователь тащит мышью прямоугольник; координаты пересчитываются
   из WPF DIPs в физические пиксели экрана с учётом DPI (важно на
   мониторах с масштабированием 125%/150%/200%).

2. **ScreenCaptureService** — берёт физические координаты и делает
   `Graphics.CopyFromScreen(...)`, получая `System.Drawing.Bitmap`.

3. **OcrService** — оборачивает Tesseract: лениво инициализирует движок
   под нужный язык (`TesseractEngine(tessdataPath, languageCode)`),
   конвертирует Bitmap → Pix и вызывает `Process()`.

4. **GlobalHotkeyService** — регистрирует системную горячую клавишу
   через `RegisterHotKey`/`WM_HOTKEY`, работает даже когда окно
   приложения свёрнуто или не в фокусе.

---

## Расширение

- **Другой движок OCR**: вместо Tesseract можно подключить Azure Computer
  Vision / Google Cloud Vision API — просто замените `OcrService` на
  HTTP-клиент, интерфейс (`Recognize(bitmap, lang)`) останется тем же.
- **История скриншотов**: добавить `ObservableCollection<ScreenshotResult>`
  в `MainViewModel` и список в UI.
- **Сохранение скриншота на диск**: `bitmap.Save(path, ImageFormat.Png)`
  в `ScreenCaptureService`.
- **Изменение горячей клавиши**: коды виртуальных клавиш —
  https://learn.microsoft.com/windows/win32/inputdev/virtual-key-codes,
  модификаторы — константы `MOD_*` в `GlobalHotkeyService`.

using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows;
using System.Windows.Media.Imaging;

namespace ScreenOCR.Services
{
    public static class ScreenCaptureService
    {
        /// <summary>
        /// Captures a screenshot of the given rectangle in screen (device) pixels.
        /// </summary>
        public static Bitmap CaptureRegion(Rectangle region)
        {
            if (region.Width <= 0 || region.Height <= 0)
                throw new ArgumentException("Region must have positive width and height.");

            var bitmap = new Bitmap(region.Width, region.Height, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bitmap))
            {
                g.CopyFromScreen(region.X, region.Y, 0, 0, region.Size, CopyPixelOperation.SourceCopy);
            }
            return bitmap;
        }

        /// <summary>
        /// Converts System.Drawing.Bitmap to WPF BitmapSource for preview display.
        /// </summary>
        public static BitmapSource ToBitmapSource(Bitmap bitmap)
        {
            using var memory = new System.IO.MemoryStream();
            bitmap.Save(memory, ImageFormat.Png);
            memory.Position = 0;

            var bitmapImage = new BitmapImage();
            bitmapImage.BeginInit();
            bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
            bitmapImage.StreamSource = memory;
            bitmapImage.EndInit();
            bitmapImage.Freeze();
            return bitmapImage;
        }

        /// <summary>
        /// Converts WPF logical coordinates (DIPs) to device pixels, accounting for DPI scaling.
        /// Needed because CopyFromScreen works in physical pixels.
        /// </summary>
        public static Rectangle DipRectToDevicePixels(Rect dipRect, double dpiScale)
        {
            return new Rectangle(
                (int)Math.Round(dipRect.X * dpiScale),
                (int)Math.Round(dipRect.Y * dpiScale),
                (int)Math.Round(dipRect.Width * dpiScale),
                (int)Math.Round(dipRect.Height * dpiScale)
            );
        }
    }
}

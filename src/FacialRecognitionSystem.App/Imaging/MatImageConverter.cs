using System.Windows.Media;
using System.Windows.Media.Imaging;
using Emgu.CV;
using Emgu.CV.CvEnum;

namespace FacialRecognitionSystem.App.Imaging;

/// <summary>
/// Converts OpenCV <see cref="Mat"/> frames into WPF-renderable <see cref="BitmapSource"/> instances.
/// </summary>
public static class MatImageConverter
{
    /// <summary>
    /// Converts a BGR <see cref="Mat"/> frame into a frozen, thread-safe <see cref="BitmapSource"/> suitable
    /// for binding to a WPF <c>Image</c> control.
    /// </summary>
    /// <param name="mat">The BGR frame to convert. Not mutated or retained; the returned bitmap owns its own copy of the pixel data.</param>
    /// <returns>A frozen <see cref="BitmapSource"/> that can be safely handed across threads (e.g. via the dispatcher).</returns>
    public static BitmapSource ToBitmapSource(Mat mat)
    {
        using var bgra = new Mat();
        CvInvoke.CvtColor(mat, bgra, ColorConversion.Bgr2Bgra);

        var bitmap = BitmapSource.Create(
            bgra.Width, bgra.Height, 96, 96, PixelFormats.Bgra32, null,
            bgra.DataPointer, bgra.Step * bgra.Height, bgra.Step);
        bitmap.Freeze();
        return bitmap;
    }
}

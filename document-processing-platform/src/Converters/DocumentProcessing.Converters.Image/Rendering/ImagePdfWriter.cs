using DocumentProcessing.Converters.Image.Options;
using DocumentProcessing.Core.Errors;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using SkiaSharp;

namespace DocumentProcessing.Converters.Image.Rendering;

internal sealed class ImagePdfWriter(ImageConversionOptions options)
{
    public byte[] Write(IEnumerable<ImageFrame> frames, CancellationToken cancellationToken)
    {
        using PdfDocument document = new();
        foreach (ImageFrame frame in frames)
        {
            cancellationToken.ThrowIfCancellationRequested();
            double width = frame.Width * 72d / ValidDpi(frame.DpiX);
            double height = frame.Height * 72d / ValidDpi(frame.DpiY);
            if (width > options.MaxPageDimensionPoints || height > options.MaxPageDimensionPoints)
                throw new ConverterOperationException(ConversionErrorCodes.ImageLimitExceeded, "Image physical size exceeds the PDF page limit.");
            bool swapped = (int)frame.Origin >= 5;
            PdfPage page = document.AddPage();
            page.Width = XUnit.FromPoint(swapped ? height : width);
            page.Height = XUnit.FromPoint(swapped ? width : height);
            using XGraphics graphics = XGraphics.FromPdfPage(page);
            XMatrix transform = frame.Origin switch
            {
                SKEncodedOrigin.TopRight => new(-1, 0, 0, 1, width, 0),
                SKEncodedOrigin.BottomRight => new(-1, 0, 0, -1, width, height),
                SKEncodedOrigin.BottomLeft => new(1, 0, 0, -1, 0, height),
                SKEncodedOrigin.LeftTop => new(0, 1, 1, 0, 0, 0),
                SKEncodedOrigin.RightTop => new(0, 1, -1, 0, height, 0),
                SKEncodedOrigin.RightBottom => new(0, -1, -1, 0, height, width),
                SKEncodedOrigin.LeftBottom => new(0, -1, 1, 0, 0, width),
                _ => XMatrix.Identity
            };
            graphics.MultiplyTransform(transform);
            using MemoryStream source = new(frame.Content, writable: false);
            using XImage image = XImage.FromStream(source);
            graphics.DrawImage(image, 0, 0, width, height);
        }
        if (document.PageCount == 0)
            throw new ConverterOperationException(ConversionErrorCodes.SourceFileCorrupted, "Image contains no pages.");
        cancellationToken.ThrowIfCancellationRequested();
        using MemoryStream output = new();
        document.Save(output, false);
        cancellationToken.ThrowIfCancellationRequested();
        return output.ToArray();
    }

    private double ValidDpi(double value) =>
        value > 0 && !double.IsNaN(value) && !double.IsInfinity(value) ? value : options.DefaultDpi;
}

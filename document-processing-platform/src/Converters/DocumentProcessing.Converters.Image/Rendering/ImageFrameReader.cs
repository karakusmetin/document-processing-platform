using BitMiracle.LibTiff.Classic;
using DocumentProcessing.Contracts.Converter;
using DocumentProcessing.Converters.Image.Options;
using DocumentProcessing.Core.Errors;
using PdfSharp.Drawing;
using SkiaSharp;

namespace DocumentProcessing.Converters.Image.Rendering;

internal sealed class ImageFrameReader(ImageConversionOptions options)
{
    public IEnumerable<ImageFrame> Read(byte[] content, DocumentType sourceType, CancellationToken cancellationToken)
    {
        if (sourceType is DocumentType.Tiff or DocumentType.Tif)
        {
            foreach (ImageFrame frame in ReadTiff(content, cancellationToken))
                yield return frame;
        }
        else
            yield return ReadSingle(content, sourceType, cancellationToken);
    }

    private ImageFrame ReadSingle(byte[] content, DocumentType sourceType, CancellationToken cancellationToken)
    {
        using SKData data = SKData.CreateCopy(content);
        using SKCodec? codec = SKCodec.Create(data);
        if (codec is null || !Matches(codec.EncodedFormat, sourceType))
            throw Corrupt();
        using SKColorSpace colorSpace = SKColorSpace.CreateSrgb();
        SKImageInfo info = new(codec.Info.Width, codec.Info.Height, SKColorType.Rgba8888, SKAlphaType.Unpremul, colorSpace);
        ValidatePixels(info.Width, info.Height);
        cancellationToken.ThrowIfCancellationRequested();
        using SKBitmap bitmap = new(info);
        SKCodecResult decoded = codec.GetPixels(info, bitmap.GetPixels());
        if (decoded != SKCodecResult.Success)
            throw Corrupt();
        cancellationToken.ThrowIfCancellationRequested();
        double dpiX;
        double dpiY;
        try
        {
            if (codec.EncodedFormat == SKEncodedImageFormat.Gif)
            {
                // Match EdiTT's Bitmap display copy: first frame only, without OCR.
                // GIF has no physical DPI and PDFsharp Core cannot import its original bytes.
                dpiX = options.DefaultDpi;
                dpiY = options.DefaultDpi;
            }
            else
            {
                using MemoryStream original = new(content, writable: false);
                using XImage image = XImage.FromStream(original);
                dpiX = image.HorizontalResolution;
                dpiY = image.VerticalResolution;
            }
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or NotSupportedException)
        {
            throw Corrupt(ex);
        }
        // Keep JPEG compression intact; PNG normalization is lossless and retains transparency.
        byte[] encoded;
        if (codec.EncodedFormat == SKEncodedImageFormat.Jpeg)
            encoded = content;
        else
        {
            using SKImage image = SKImage.FromBitmap(bitmap);
            using SKData png = image.Encode(SKEncodedImageFormat.Png, 100);
            encoded = png.ToArray();
        }
        return new ImageFrame(encoded, info.Width, info.Height, dpiX, dpiY, codec.EncodedOrigin);
    }

    private IEnumerable<ImageFrame> ReadTiff(byte[] content, CancellationToken cancellationToken)
    {
        using MemoryStream stream = new(content, writable: false);
        using Tiff? tiff = Tiff.ClientOpen("image", "r", stream, new TiffStream());
        if (tiff is null)
            throw Corrupt();
        long totalPixels = 0;
        int pages = 0;
        do
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (++pages > options.MaxPages)
                throw Limit();
            FieldValue[]? widthField = tiff.GetField(TiffTag.IMAGEWIDTH);
            FieldValue[]? heightField = tiff.GetField(TiffTag.IMAGELENGTH);
            if (widthField is null || heightField is null)
                throw Corrupt();
            int width = widthField[0].ToInt();
            int height = heightField[0].ToInt();
            ValidatePixels(width, height);
            totalPixels += (long)width * height;
            if (totalPixels > options.MaxTotalPixels)
                throw Limit();
            double dpiX = tiff.GetField(TiffTag.XRESOLUTION)?[0].ToDouble() ?? double.NaN;
            double dpiY = tiff.GetField(TiffTag.YRESOLUTION)?[0].ToDouble() ?? double.NaN;
            ResUnit unit = (ResUnit)tiff.GetFieldDefaulted(TiffTag.RESOLUTIONUNIT)[0].ToInt();
            if (unit == ResUnit.CENTIMETER) { dpiX *= 2.54; dpiY *= 2.54; }
            if (unit == ResUnit.NONE) { dpiX = options.DefaultDpi; dpiY = options.DefaultDpi; }
            SKEncodedOrigin origin = (SKEncodedOrigin)tiff.GetFieldDefaulted(TiffTag.ORIENTATION)[0].ToInt();
            if ((int)origin < 1 || (int)origin > 8)
                throw Corrupt();
            // Apply all orientations once, in the PDF transform; decode raw TIFF rows here.
            tiff.SetField(TiffTag.ORIENTATION, Orientation.TOPLEFT);
            int[] raster = new int[checked(width * height)];
            if (!tiff.ReadRGBAImageOriented(width, height, raster, Orientation.TOPLEFT, stopOnError: true))
                throw Corrupt();
            byte[] png = EncodeTiffPage(raster, width, height, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            yield return new ImageFrame(png, width, height, dpiX, dpiY, origin);
            if (tiff.LastDirectory())
                yield break;
            if (!tiff.ReadDirectory())
                throw Corrupt();
        } while (true);
    }

    private byte[] EncodeTiffPage(int[] raster, int width, int height, CancellationToken cancellationToken)
    {
        // LibTiff's RGBA reader returns associated (premultiplied) color channels.
        using SKBitmap bitmap = new(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul));
        Span<byte> pixels = bitmap.GetPixelSpan();
        for (int index = 0; index < raster.Length; index++)
        {
            if (index % width == 0) cancellationToken.ThrowIfCancellationRequested();
            int value = raster[index];
            pixels[index * 4] = (byte)Tiff.GetR(value);
            pixels[index * 4 + 1] = (byte)Tiff.GetG(value);
            pixels[index * 4 + 2] = (byte)Tiff.GetB(value);
            pixels[index * 4 + 3] = (byte)Tiff.GetA(value);
        }
        using SKImage image = SKImage.FromBitmap(bitmap);
        using SKData png = image.Encode(SKEncodedImageFormat.Png, 100);
        return png.ToArray();
    }

    private void ValidatePixels(int width, int height)
    {
        if (width <= 0 || height <= 0)
            throw Corrupt();
        long pixels = (long)width * height;
        if (pixels > options.MaxPixelsPerPage || pixels > options.MaxTotalPixels)
            throw Limit();
    }

    private bool Matches(SKEncodedImageFormat format, DocumentType type) => (format, type) switch
    {
        (SKEncodedImageFormat.Jpeg, DocumentType.Jpeg or DocumentType.Jpg) => true,
        (SKEncodedImageFormat.Png, DocumentType.Png) => true,
        (SKEncodedImageFormat.Bmp, DocumentType.Bmp) => true,
        (SKEncodedImageFormat.Gif, DocumentType.Gif) => true,
        _ => false
    };

    private ConverterOperationException Corrupt(Exception? inner = null) => inner is null
        ? new(ConversionErrorCodes.SourceFileCorrupted, "Image content is corrupt or does not match its format.")
        : new(ConversionErrorCodes.SourceFileCorrupted, "Image content is corrupt or does not match its format.", inner);

    private ConverterOperationException Limit() =>
        new(ConversionErrorCodes.ImageLimitExceeded, "Image dimensions or page count exceed the configured limits.");
}

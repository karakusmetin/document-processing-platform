using SkiaSharp;

namespace DocumentProcessing.Converters.Image.Rendering;

internal sealed record ImageFrame(byte[] Content, int Width, int Height, double DpiX, double DpiY, SKEncodedOrigin Origin);

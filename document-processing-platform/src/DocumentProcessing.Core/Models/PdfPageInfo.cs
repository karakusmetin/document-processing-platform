namespace DocumentProcessing.Core.Models;

/// <summary>PDF page dimensions in points, after applying the page rotation.</summary>
/// <param name="Number">The one-based page number.</param>
/// <param name="Width">The rotated MediaBox width, rounded to the nearest whole point.</param>
/// <param name="Height">The rotated MediaBox height, rounded to the nearest whole point.</param>
/// <param name="Rotation">The clockwise rotation normalized to the range 0–359 degrees.</param>
public sealed record PdfPageInfo(int Number, int Width, int Height, int Rotation);

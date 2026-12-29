using System.Collections.ObjectModel;
using DocumentProcessing.Contracts.Converter;

namespace DocumentProcessing.Core.Models;

public sealed record FileFormat(string Name, string MediaType, string DefaultExtension)
{
    public static readonly FileFormat Pdf = new("pdf", "application/pdf", ".pdf");
    public static readonly FileFormat Text = new("txt", "text/plain", ".txt");
    public static readonly FileFormat Html = new("html", "text/html", ".html");
    public static readonly FileFormat Csv = new("csv", "text/csv", ".csv");
    public static readonly FileFormat Cms = new("p7s", "application/pkcs7-signature", ".p7s");
    public static readonly FileFormat Unknown = new("unknown", "application/octet-stream", string.Empty);

    public static IReadOnlyDictionary<DocumentType, FileFormat> OfficeFormats { get; } =
        new ReadOnlyDictionary<DocumentType, FileFormat>(new Dictionary<DocumentType, FileFormat>
        {
            [DocumentType.Doc] = new("doc", "application/msword", ".doc"),
            [DocumentType.Docx] = new("docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document", ".docx"),
            [DocumentType.Rtf] = new("rtf", "application/rtf", ".rtf"),
            [DocumentType.Xls] = new("xls", "application/vnd.ms-excel", ".xls"),
            [DocumentType.Xlsx] = new("xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", ".xlsx"),
            [DocumentType.Ppt] = new("ppt", "application/vnd.ms-powerpoint", ".ppt"),
            [DocumentType.Pptx] = new("pptx", "application/vnd.openxmlformats-officedocument.presentationml.presentation", ".pptx")
        });

    public static IReadOnlyDictionary<DocumentType, FileFormat> TextFormats { get; } =
        new ReadOnlyDictionary<DocumentType, FileFormat>(new Dictionary<DocumentType, FileFormat>
        {
            [DocumentType.Txt] = Text,
            [DocumentType.Csv] = Csv
        });

    public static IReadOnlyDictionary<DocumentType, FileFormat> ImageFormats { get; } =
        new ReadOnlyDictionary<DocumentType, FileFormat>(new Dictionary<DocumentType, FileFormat>
        {
            [DocumentType.Jpeg] = new("jpeg", "image/jpeg", ".jpeg"),
            [DocumentType.Jpg] = new("jpg", "image/jpeg", ".jpg"),
            [DocumentType.Png] = new("png", "image/png", ".png"),
            [DocumentType.Bmp] = new("bmp", "image/bmp", ".bmp"),
            [DocumentType.Gif] = new("gif", "image/gif", ".gif"),
            [DocumentType.Tiff] = new("tiff", "image/tiff", ".tiff"),
            [DocumentType.Tif] = new("tif", "image/tiff", ".tif")
        });

    public static IReadOnlyDictionary<DocumentType, FileFormat> ConvertibleFormats { get; } =
        new ReadOnlyDictionary<DocumentType, FileFormat>(OfficeFormats
            .Concat(TextFormats)
            .Concat(ImageFormats)
            .Concat(new Dictionary<DocumentType, FileFormat> { [DocumentType.Html] = Html })
            .ToDictionary(pair => pair.Key, pair => pair.Value));
}

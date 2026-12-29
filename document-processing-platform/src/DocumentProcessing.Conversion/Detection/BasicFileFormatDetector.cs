using System.IO.Compression;
using System.Xml.Linq;
using DocumentProcessing.Contracts.Converter;
using DocumentProcessing.Core.Abstractions;
using DocumentProcessing.Core.Models;

namespace DocumentProcessing.Conversion.Detection;

public sealed class BasicFileFormatDetector : IFileFormatDetector
{
    public async Task<FileFormat> DetectAsync(Stream source, string declaredFileName, CancellationToken cancellationToken)
    {
        if (!source.CanSeek) throw new InvalidOperationException("Format detection requires a seekable stream.");
        long position = source.Position;
        try
        {
            byte[] header = new byte[32];
            int read = 0;
            while (read < header.Length)
            {
                int count = await source.ReadAsync(header, read, header.Length - read, cancellationToken);
                if (count == 0) break;
                read += count;
            }
            if (read >= 5 && header.AsSpan(0, 5).SequenceEqual("%PDF-"u8)) return FileFormat.Pdf;
            int cmsOidOffset = 2;
            if (read >= 2 && (header[1] & 0x80) != 0)
                cmsOidOffset += header[1] & 0x7F;
            bool cmsHeader = read >= cmsOidOffset + 11 && header[0] == 0x30 &&
                header.AsSpan(cmsOidOffset, 11).SequenceEqual(new byte[] { 6, 9, 42, 134, 72, 134, 247, 13, 1, 7, 2 });
            if (cmsHeader || string.Equals(Path.GetExtension(declaredFileName), ".p7s", StringComparison.OrdinalIgnoreCase))
                return FileFormat.Cms;
            FileFormat? declared = FileFormat.ConvertibleFormats.Values.FirstOrDefault(f =>
                string.Equals(f.DefaultExtension, Path.GetExtension(declaredFileName), StringComparison.OrdinalIgnoreCase));
            if (declared is null) return FileFormat.Unknown;
            if (declared == FileFormat.Html)
            {
                string prefix = System.Text.Encoding.UTF8.GetString(header, 0, read).TrimStart('\uFEFF', ' ', '\r', '\n', '\t');
                return System.Text.RegularExpressions.Regex.IsMatch(prefix, @"^<(?:!doctype\s+html|html|body|div|p|h[1-6]|table|section|article|style|span)(?=[\s>])",
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant)
                    ? declared : FileFormat.Unknown;
            }
            if (FileFormat.ImageFormats.Values.Contains(declared))
            {
                bool imageMatches = declared.Name switch
                {
                    "jpg" or "jpeg" => read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
                    "png" => read >= 8 && header.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
                    "bmp" => read >= 2 && header[0] == 0x42 && header[1] == 0x4D,
                    "gif" => read >= 6 && (header.AsSpan(0, 6).SequenceEqual("GIF87a"u8) || header.AsSpan(0, 6).SequenceEqual("GIF89a"u8)),
                    "tif" or "tiff" => read >= 4 &&
                        (header.AsSpan(0, 4).SequenceEqual(new byte[] { 0x49, 0x49, 42, 0 }) ||
                         header.AsSpan(0, 4).SequenceEqual(new byte[] { 0x4D, 0x4D, 0, 42 })),
                    _ => false
                };
                return imageMatches ? declared : FileFormat.Unknown;
            }
            if (declared == FileFormat.Text || declared == FileFormat.Csv)
                return Array.IndexOf(header, (byte)0, 0, read) >= 0 ? FileFormat.Unknown : declared;
            if (read >= 5 && header.AsSpan(0, 5).SequenceEqual("{\\rtf"u8))
                return declared.Name == "rtf" ? declared : FileFormat.Unknown;
            // Legacy Office shares an OLE signature; the import engine performs document validation.
            if (read >= 8 && header.AsSpan(0, 8).SequenceEqual(new byte[] { 0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1 }))
                return declared.Name is "doc" or "xls" or "ppt" ? declared : FileFormat.Unknown;
            if (read < 4 || !header.AsSpan(0, 4).SequenceEqual(new byte[] { 0x50, 0x4B, 0x03, 0x04 })) return FileFormat.Unknown;
            source.Position = position;
            using ZipArchive archive = new(source, ZipArchiveMode.Read, leaveOpen: true);
            ZipArchiveEntry? types = archive.GetEntry("[Content_Types].xml");
            if (types is null || types.Length > 1024 * 1024) return FileFormat.Unknown;
            using Stream typesStream = types.Open();
#if NETSTANDARD2_0
            using MemoryStream typesBuffer = new();
            await typesStream.CopyToAsync(typesBuffer, 81920, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            typesBuffer.Position = 0;
            XDocument xml = XDocument.Load(typesBuffer, LoadOptions.None);
#else
            XDocument xml = await XDocument.LoadAsync(typesStream, LoadOptions.None, cancellationToken);
#endif
            // Some producers keep legacy extensions while writing OOXML content.
            // Accept only the same Office family after validating its package part and MIME type.
            (string part, string type, DocumentType documentType) = declared.Name switch
            {
                "doc" or "docx" => ("word/document.xml", "application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml", DocumentType.Docx),
                "xls" or "xlsx" => ("xl/workbook.xml", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml", DocumentType.Xlsx),
                "ppt" or "pptx" => ("ppt/presentation.xml", "application/vnd.openxmlformats-officedocument.presentationml.presentation.main+xml", DocumentType.Pptx),
                _ => (string.Empty, string.Empty, DocumentType.Unknown)
            };
            XNamespace ns = "http://schemas.openxmlformats.org/package/2006/content-types";
            bool matches = part.Length > 0 && archive.GetEntry(part) is not null &&
                xml.Root?.Elements(ns + "Override").Any(e => (string?)e.Attribute("PartName") == "/" + part &&
                    (string?)e.Attribute("ContentType") == type) == true;
            return matches ? FileFormat.OfficeFormats[documentType] : FileFormat.Unknown;
        }
        catch (Exception ex) when (ex is InvalidDataException or System.Xml.XmlException) { return FileFormat.Unknown; }
        finally { source.Position = position; }
    }

}

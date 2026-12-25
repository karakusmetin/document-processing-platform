using DocumentProcessing.Contracts.Converter;
using DocumentProcessing.Conversion.Providers;
using DocumentProcessing.Converters.Image;
using DocumentProcessing.Converters.Image.Options;
using DocumentProcessing.Core.Errors;
using DocumentProcessing.Core.Models;
using Microsoft.Extensions.Options;
using Xunit;

namespace DocumentProcessing.UnitTests;

public sealed class ImageInputLimitTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Adapter_RejectsOversizedImageBeforeReadingWholeSource(bool seekable)
    {
        ImageConverter image = new(Options.Create(new ImageConversionOptions { MaxInputBytes = 10 }));
        ConverterProviderAdapter adapter = new([image]);
        using CountingStream source = new(new byte[1000], seekable);

        ConverterOperationException error = await Assert.ThrowsAsync<ConverterOperationException>(() =>
            adapter.ConvertAsync(source, FileFormat.ImageFormats[DocumentType.Png], "display-copy", CancellationToken.None));

        Assert.Equal(ConversionErrorCodes.ImageLimitExceeded, error.ErrorCode);
        Assert.InRange(source.BytesRead, 0, seekable ? 0 : 11);
    }

    private sealed class CountingStream(byte[] content, bool seekable) : Stream
    {
        private readonly MemoryStream _inner = new(content);
        public int BytesRead { get; private set; }
        public override bool CanSeek => seekable;
        public override bool CanRead => true;
        public override bool CanWrite => false;
        public override long Length => _inner.Length;
        public override long Position { get => _inner.Position; set => _inner.Position = value; }
        public override int Read(byte[] buffer, int offset, int count)
        {
            int read = _inner.Read(buffer, offset, count);
            BytesRead += read;
            return read;
        }
        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            int read = Read(buffer, offset, count);
            return Task.FromResult(read);
        }
        public override long Seek(long offset, SeekOrigin origin) => _inner.Seek(offset, origin);
        public override void Flush() { }
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        protected override void Dispose(bool disposing) { if (disposing) _inner.Dispose(); base.Dispose(disposing); }
    }
}

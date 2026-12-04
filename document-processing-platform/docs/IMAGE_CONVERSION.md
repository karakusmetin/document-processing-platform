# Görsel dosyalarının PDF gösterim kopyası

`DocumentProcessing.Converters.Image` yönetilen paket sürümü `0.1.0-preview.7` ile JPEG/JPG, PNG, BMP, GIF ve klasik çok sayfalı TIFF/TIF dosyalarını PDF'ye dönüştürür. WebP, BigTIFF, SVG, HEIC ve OCR kapsam dışındadır. P7S kapsayıcısını açma işi Image motorunda değil, Conversion paketindeki CMS sağlayıcısındadır.

## Kullanım

```csharp
services.AddImageConversion(configuration);
services.AddDocumentConversion();
```

Namespace: `DocumentProcessing.Converters.Image.DependencyInjection`. Dosya kaynağı ve artifact store mevcut host tarafından kaydedilir. Yalnızca görsel işleyen bir host'un Office motorunu kaydetmesi gerekmez. `ImageConverter`, Office ve Text ile aynı `ConverterProviderBase` sözleşmesini kullanır. EdiTT, Oracle ve Business bağımlılığı yoktur.

Worker ile Console/Polling/NuGet örneklerinde kayıt eklenmiştir. Mevcut NuGet örneği Office'i de kaydeder; yalnızca görsel kullanımı için gereken tek converter paketi Image'dır.

## Görünüm ve sınırlar

- Her kaynak görüntü/TIFF sayfası bir PDF sayfasıdır. Sabit A4'e sıkıştırılmaz; en-boy oranı korunur.
- GIF için EdiTT'nin OCR'sız `Bitmap → Image.GetInstance(..., Bmp) → PDF` yoluyla uyumlu ilk kare gösterimi kullanılır. Animasyonun bütün kareleri ayrı sayfalara aktarılmaz. Statik, animasyonlu ve saydam GIF test edilir.
- Fiziksel boyut: `piksel * 72 / DPI`. JPEG/PNG/BMP çözünürlüğünü PDFsharp okur; metadata yoksa onun 72 DPI davranışı geçerlidir. TIFF'in inç/santimetre birimleri okunur; geçersiz veya eksik çözünürlük için `DefaultDpi` kullanılır.
- Sekiz EXIF yönü (ayna dahil) PDF dönüşüm matrisiyle uygulanır. JPEG'in sıkıştırılmış byte'ları korunur; PNG/BMP/TIFF kayıpsız PNG ara temsiliyle yazılır. TIFF alfa kanalları associated-alpha semantiğiyle işlenir.
- Kareler sırayla açılır. Piksel ve sayfa sınırı aşılırsa görüntü küçültülmez, `IMAGE_LIMIT_EXCEEDED` döner. Sonraki TIFF dizini bozuksa eksik PDF başarılı sayılmaz.
- Ortak adapter, motorun `IConverterInputLimit` sınırını dosyanın tamamını belleğe almadan uygular. Seekable kaynak hiç kopyalanmadan, diğer kaynak en fazla sınır+1 byte okunarak reddedilir.
- İptal çözümlemeden önce, TIFF sayfaları/satırları arasında ve PDF kaydından önce/sonra kontrol edilir. Devam eden tek native codec çağrısı zorla kesilmez; bu API kesin süre/CPU izolasyonu sağlamaz.
- TIFF varyantları codec desteğiyle sınırlıdır; desteklenmeyen sıkıştırma ve bozuk içerik hata üretir. 16-bit/HDR, CMYK ve ICC renk doğruluğu için bu sürüm baskı provası garantisi vermez; çıktı raster yolu 8-bit RGB/RGBA'dır.

Varsayılan host ayarları:

```json
"ImageConversion": {
  "MaxInputBytes": 67108864,
  "MaxPages": 200,
  "MaxPixelsPerPage": 25000000,
  "MaxTotalPixels": 200000000,
  "DefaultDpi": 72,
  "MaxPageDimensionPoints": 14400
}
```

## Kurulum ve paketleme

Sunucuda ImageMagick, Ghostscript, LibreOffice, WPF veya System.Drawing kurulumu gerekmez. PDFsharp 6.2.4, SkiaSharp 4.159.0 ve LibTiff.NET 2.4.660 paket bağımlılıklarıyla taşınır. SkiaSharp'ın Windows native dosyaları ve Linux NoDependencies native paketi build/publish çıktısına dahil edilir; yalnızca converter DLL'sini kopyalamak yeterli değildir. Hedef işletim sistemi/mimarisine uygun tam publish çıktısını dağıtın.

Mevcut hedefler `netstandard2.0` ve `net10.0`'dır; EdiTT'nin net48 tüketimi netstandard2.0 üzerinden çalışır. Windows x64 üzerinde gerçek codec ve paket tüketimi doğrulanır. Linux dosyalarının pakette olması Linux'ta çalıştırma kanıtı değildir.

Paket lisansları: PDFsharp **6.2.4 MIT**, SkiaSharp MIT, LibTiff.NET BSD. PDFsharp'ın sonraki sürümleri farklı lisans koşulları taşıyabilir; otomatik major/minor yükseltme yapılmamalıdır. Üçüncü taraf lisans bildirimleri dağıtımla korunmalıdır.

## Doğrulama

```powershell
dotnet test tests/DocumentProcessing.UnitTests/DocumentProcessing.UnitTests.csproj
dotnet build src/Converters/DocumentProcessing.Converters.Image/DocumentProcessing.Converters.Image.csproj -c Release
```

Sentetik örnekler `tests/fixtures/images` altındadır; müşteri belgesi içermez. JPEG/PNG/BMP, alfa PNG/TIFF, sekiz EXIF yönü, çok sayfalı raw/LZW/Deflate TIFF, CCITT Group 4, bozuk devam dizini, DPI, kaynak byte'larının korunması, limitler ve iptal denetlenir. Görsel doğrulama PDF'yi yeniden render ederek renklerin ve sayfa sırasının kontrolünü de kapsar.

4 Aralık 2026 doğrulaması: 126 birim testi başarılı. Yalnızca NuGet paketlerini kullanan net48 ve net10 uygulamalarında 26'şar sentetik dosya çevrildi. Her iki hedefin çıktılarında JPEG/TIFF'in sekiz yönü, TIFF sayfa sırası, yarı saydam TIFF rengi ve özgün JPEG byte'ları doğrulandı. Bunlar küçük sentetik örneklerdir; üretim dosyaları için hız veya bütün TIFF varyantları için doğruluk garantisi değildir.

`tests/scripts/verify_image_rendering.py <pdf-klasörü>`, bu sentetik girdilerle üretilen PDF'leri pypdfium2/Pillow/pypdf kullanarak yeniden render eder. Çıktı adı `<kaynak-adı>.pdf` olmalıdır (örneğin `orientation-1.jpg.pdf`). Bu Python araçları geliştirici doğrulaması içindir; sunucu motorunun bağımlılığı değildir.

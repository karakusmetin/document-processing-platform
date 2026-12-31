# Document Processing Platform

Document Processing Platform, EdiTT Converter servislerinin de kullandığı ortak belge çevrim motorudur. Desteklenen dosyaları PDF’ye çevirir ve çıktıyı doğrular. Uygulamalar motoru NuGet, HTTP veya arka plan iş akışları üzerinden kullanabilir.

## Başlangıç noktaları

- [Confluence için uygulama tanıtımı](docs/CONFLUENCE.md) ve [Bitbucket CI kurulumu](docs/Development/BitbucketCI.md)
- [Kaynak koddan NuGet üretimi](NUGET-PAKETLEME.txt) ve [tüketici kurulumu](docs/NUGET.md)
- [Geliştirici rehberi](docs/Development/README.md) ve [ajan talimatları](AGENTS.md)
- [Mimari](docs/Development/Mimari.md), [motorlar](docs/Development/Motorlar.md) ve [yeni motor ekleme](docs/Development/MotorEkleme.md)
- [Geliştirme planı](docs/Development/Plan.md) ve [belge güncelleme tablosu](docs/Development/Bakim.md)

Komutları DocumentProcessing.sln yanında çalıştırın. API üzerinden tek dosya denemek için [HTTP örneğini](docs/Development/Girisler.md) kullanın. Aşağıdaki Docker adımları RabbitMQ akışını hazırlar.

## RabbitMQ akışı

`ConversionRequested` mesajını RabbitMQ üzerinden alan Windows Worker Service'in kaynak dosyayı çözmesi, dönüşümü gerçekleştirmesi, çıktıyı doğrulaması ve `ConversionCompleted` veya `ConversionFailed` olayı yayınlaması.

## Gereksinimler

- .NET SDK 10
- RabbitMQ modu için RabbitMQ 4.x. RabbitMQ entegrasyon testleri için Docker Desktop.
- Windows üzerinde servis kurulumu için yönetici yetkisi

## Başlangıç

```powershell
if (!(Test-Path .env)) { Copy-Item .env.example .env }
docker compose --env-file .env -f deploy/docker-compose.yml up -d
dotnet restore
dotnet build -c Release
dotnet test -c Release
```

Worker:

```powershell
dotnet run --project src/DocumentProcessing.Worker
```

HTTP API (yerel web arayüzü için):

```powershell
dotnet run --project src/DocumentProcessing.Api --launch-profile http
```

API `http://localhost:5080` adresinde açılır. `POST /api/conversions/pdf` uç noktası
`multipart/form-data` içindeki `file` alanını mevcut `IConversionOrchestrator` akışına gönderir
ve başarılı dönüşümde PDF dosyasını yanıt olarak döndürür.

Office dönüşümleri için `runtimes/libreoffice/win-x64` altında paketlenmiş LibreOffice runtime'ı
bulunmalıdır. Text ve Image motorları ek native kurulum gerektirmez.

Örnek publisher:

```powershell
dotnet run --project samples/DocumentProcessing.Sample.Publisher -- "C:\Docs\sample.pdf"
```

## İlk milestone kabul kriteri

1. Publisher `ConversionRequested` mesajı yayınlar.
2. Worker mesajı manual-ack ile alır.
3. Kaynak dosyayı izin verilen storage alias üzerinden çözer.
4. İlk vertical slice için PDF dosyasını doğrular ve artifact alanına kopyalar.
5. `ConversionCompleted` yayınlandıktan ve publisher confirm alındıktan sonra request ack edilir.
6. Kalıcı hata durumunda `ConversionFailed` yayınlanır ve mesaj DLQ'ya yönlendirilir.

## Solution yapısı

- `src` üretim projeleri. `Api` web yüklemelerini HTTP üzerinden orchestrator'a bağlar. `Converters` Office, Text, Html ve Image motor projelerini, `RabbitMq` mesajlaşma altyapısını içerir. `Conversion` formatı tespit edip motoru seçer. `Core` ve `Contracts` arayüzleri ve modelleri taşır. `Storage` dosya erişimini, `Polling` tablodan iş alan döngüyü, `Worker` ise RabbitMQ ve yerel süreç modlarının çalıştırılmasını sağlar.
- `tests` birim ve entegrasyon testleri. RabbitMQ entegrasyon testleri Docker kullanır.
- `samples` elle deneme uygulamaları. Console tek dosyada motoru çağırır. Polling yerel klasörü işler. Publisher RabbitMQ’ya test isteği gönderir. NuGet örneği paketleri .NET Framework 4.8 ve .NET 10 üzerinden kullanır.

[NuGet paketlerini üretme ve uygulama içinden kullanma](docs/NUGET.md)

[Görsel dosyalarını PDF'ye dönüştürme ve dağıtım](docs/IMAGE_CONVERSION.md)

[Format kapsamı, çift yön ve paket güncelleme davranışı](docs/FORMAT_SUPPORT.md)

[EdiTT pilotunda yayın ve yapılandırma](docs/EDITT_PILOT.md)

## Katkı süreci

[Dal seçimi](docs/Development/Branching.md), [commit biçimi](docs/Development/CommitConvention.md) ve [kabul listesi](docs/Development/DefinationOfDone.md) üzerinden ilerleyin.

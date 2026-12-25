# BAYKUS Convert Web

Angular 22 tabanlı belge yükleme ve PDF dönüşüm arayüzü.

## Yerel çalıştırma

Önce `.NET` API'yi başlatın:

```powershell
cd C:\repository\converter_documentprocessing\document-processing-platform
dotnet run --project src\DocumentProcessing.Api --launch-profile http
```

Ardından ikinci terminalde Angular uygulamasını başlatın:

```powershell
cd C:\repository\converter_documentprocessing\web\document-processing-web
npm start
```

Arayüz `http://localhost:4200`, API ise `http://localhost:5080` adresinde çalışır.
Angular geliştirme sunucusu `/api` isteklerini `proxy.conf.json` üzerinden API'ye yönlendirir.

## Kontroller

```powershell
npm run build
npm test
```

## Dönüşüm akışı

1. Kullanıcı desteklenen dosyayı seçer veya sürükleyip bırakır.
2. Angular dosyayı `POST /api/conversions/pdf` isteğiyle gönderir.
3. API dosyayı doğrular ve mevcut `IConversionOrchestrator` akışını çalıştırır.
4. Başarılı PDF yanıtı tarayıcıda otomatik olarak indirilir.

Office formatlarının yerelde dönüştürülmesi için backend yayınında paketlenmiş LibreOffice runtime'ı gerekir.

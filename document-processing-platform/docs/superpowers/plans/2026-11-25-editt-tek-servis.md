# EdiTT tek Windows servisi uygulama planı

EdiTT solution içinde yeni bir .NET Framework 4.8 Windows servisi bulunacak. EdiTT iş katmanına doğrudan erişecek. Yeni .NET 10 converter, her servis başlangıcında bir kez aynı kurulum paketinden yerel alt süreç olarak başlatılacak. Harici converter servisi kurulumu gerekmeyecek. Mevcut Tika HTTP entegrasyonu EdiTT iş akışının parçası olarak kalacak.

## 1. Yerel converter modu

- YeniConverter içinde mevcut Worker hostuna `Worker:Mode=Local` ekle. Program mevcut motor kayıtlarını ve `IConversionOrchestrator` uygulamasını kullanır.
- EdiTT servisi alt sürece `Worker__Mode=Local`, `LocalConversion__WorkspaceRoot=<iş alanı>` ve `DOTNET_ENVIRONMENT=LocalConversion` verir. Tek satır JSON ile iş istenir. Giriş `input/<JobId N biçimi>/source`, çıktı `output/<JobId N biçimi>/display.pdf` konumundadır. `SourceFileName` format tespiti için geçer.
- Başlangıç çıktısı `{"Ready":true}`. İstek alanları `JobId`, `SourceFileName`. Yanıt alanları `JobId`, `IsSuccess`, `ErrorCode`, `ErrorMessage`, `Retryable`, `Provider`, `Pages`. Başarılı sonuçta her sayfanın `Number`, `Width`, `Height`, `Rotation` alanı bulunur. Hizmet logları stderr’e gider.
- Aynı alt süreç ikinci işi alabilmeli. EOF ve kapanma sırasında motor kapanmalı. LibreOffice ısınması ve JSON mesajları gerçek dosyalarla doğrulanmalı.

## 2. EdiTT Windows servisi

- `STBEbys.sln` altında `STBEbys.DocumentProcessingWorker` adlı .NET Framework 4.8 projeyi ekle. Doğrudan EdiTT Business, Common ve Data referanslarını kullan. Önceki converter executable’ı kuruluma girmez.
- `EdittHelper` EdiTT’nin NHibernate oturumu ve servis kullanıcısıyla mevcut sorgudan işi alır, File Access ile kaynak okur. Başarıda PDF ve sayfaları `SaveDokumanIsleme` ile kaydeder. Çevrim hatasını mevcut durum ve sayaçla yazar. PDF, Office ve metin belgeleri pilot kapsamındadır.
- Her işin geçici dosyaları ayrıdır. Başarıdan önce hâlâ aynı kaydın sahiplenildiğini doğrula. Servis kapanırken kesilen iş sonuca zorlanmaz.
- Başarıyla kaydedilen iş için mevcut ayar açıksa Tika içerik durumunu bekliyor yap ve EdiTT’nin mevcut Tika helper’ını çağır. Tika hatası PDF dönüşüm durumunu değiştirmez.
- Mevcut test DB ve File Access ayarları servise operatör tarafından verilir. Kaynak depoda erişim kurulumu veya veri güncellemesi deneme amaçlı burada yapılmaz.

## 3. Doğrulama

- Converter çözümünün Release testlerini çalıştır.
- EdiTT servisini .NET Framework 4.8 hedefinde derle.
- Windows yayınındaki converter sürecine iki gerçek dosyayı aynı süreçte gönder. PDF çıktılarını ve sayfa sonuçlarını kontrol et.
- Gerçek EdiTT veritabanı ve dosya deposuyla kurulum ayrı saha doğrulamasıdır.

# NuGet ve .NET Standard 2.0 uygulama planı

## Kararlar

Kütüphaneler aynı kaynak kodundan netstandard2.0 ve net10.0 olarak derlenecek. Windows hizmet hostu net10.0 kalacak. EdiTT ve başka net48 tüketicileri NuGet üzerinden netstandard2.0 varlıklarını kullanacak. Önceki davranış, hata kodları ve motor yaşam döngüsü korunacak. RabbitMQ projelerinin mevcut net48/net10 hedefleri korunacak.

## Uygulama

1. Contracts, Core, Conversion, Storage, ProcessExecution, Client ve Office/Text/Image kütüphanelerine netstandard2.0 hedefini ekle. Core içindeki kullanılmayan RabbitMQ bağımlılığını kaldır. Compiler özellikleri için yalnızca eski hedefte gereken dahili attribute tanımlarını ortak kaynak dosyasından ekle.
2. Modern API’ler için hedefe göre eşdeğer uygulama ekle. Özellikle iptal, process ağacı temizliği, komut satırı kaçışı, stream okuma ve dosya yazımı doğrulansın.
3. NuGet kimlik ve sürümlerini tutarlı hale getir. Her kütüphane bağımlı kütüphaneyi paket bağımlılığı olarak bildirsin. DLL’leri elle çoğaltma. Runtime/font paketi mevcut publish dağıtımıyla açıkça belgelenir.
4. Uygulama içinden basit bir dönüşüm API’si sağla. Kaynak byte ve türle mevcut IConverterProvider zaten kullanılabilir. Orchestrator/storage kullanan uygulamalar aynı DI kayıtlarını kullanır. Yeni gereksiz facade eklemek yerine bir net48 örneği ile doğrudan tüketimi göster.
5. Release build/test, netstandard2.0 build, local NuGet pack/içerik denetimi ve net48 tüketiciyle PDF/Text/Office dönüşümlerini doğrula. Modern Worker’ın testleri ve kalıcı LibreOffice işleyişi korunacak.

## Doğrulama ve kapsam

Özel feed’e gönderim ve gerçek EdiTT DB testleri bu adımda yapılmaz. EdiTT kaynak projesine geçiş paket doğrulaması sonrasında yapılacak. Observability ayrı sonraki iş.


## 26 Kasım 2026 doğrulaması

On kütüphanenin netstandard2.0/net10.0 varlıkları 0.1.0-preview.1 paketlerinde doğrulandı. Core paketinden gereksiz RabbitMQ bağımlılığı kaldırıldı. Yerel PackageReference örneği temiz ve kısa yollu NuGet önbelleğinden hem net48 hem net10.0 olarak sıfır uyarı/hata ile derlendi. net48 uygulaması DOCX, XLSX, RTF, TXT, CSV ve PDF geçişinde altı PDF üretti. Windows üzerinde net48 çalışma kökünün uzun profil yollarına yer bırakacak kadar kısa seçilmesi gerektiği belgede belirtildi. Modern çözümde 75 birim ve 4 RabbitMQ entegrasyon testi geçti.

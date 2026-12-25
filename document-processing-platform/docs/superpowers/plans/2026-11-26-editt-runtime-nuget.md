# EdiTT runtime NuGet uygulama planı

1. Windows x64 LibreOffice runtime için dış staging dizininden üretilen ayrı NuGet paketi ekle. Build ve publish otomatik kopyalaması, lisans ve font envanteri kontrol edilsin.
2. PDF sayfa metadatasını netstandard2.0 uyumlu ortak kütüphaneye taşı. Local Worker davranışı mevcut testlerle korunsun.
3. Kütüphaneleri 0.1.0-preview.2 olarak paketle. EdiTT net48 servisini PackageReference üzerinden aynı süreçte orchestrator çağıracak biçime getir. File Access, DB kayıtları ve Tika EdiTT helper içinde kalır.
4. EdiTT mevcut dalında build al. Canlı DB yazmadan gerçek motor ve servis composition root üzerinden yerel belge dönüşümlerini doğrula.
5. NuGet üretme, başka projelere ekleme, yerel feed ve test kurulumu için Türkçe Word kılavuzu üret. Her sayfayı render ederek görsel kontrol yap.

## Doğrulama ve uygulama notları

- Kütüphaneler ve tam Windows x64 runtime paketi 0.1.0-preview.2 olarak üretildi. Runtime paketi 19.424 dosya içerir. net48 ve net10 tüketicilerinde build/publish kopyalaması kontrol edildi.
- EdiTT Common, Common.Contracts, Data, Business ve Worker Release çıktıları derlendi. Worker doğrudan paket DLL'lerini çağırır. Eski EXE köprüsü dağıtımdan ayrıldı.
- Çözüm restore işleminde kardeş yerel feed'in bulunması için koşullu RestoreAdditionalProjectSources eklendi. Proje NuGet.Config yüklenmeden restore işlemi de denendi.
- PDF pass-through gösterim kopyasının orijinalle aynı hash'i taşıması nedeniyle Business.Save içindeki mükerrer kontrolü, orijinale bağlı gösterim kopyaları için ayrıldı. Normal yükleme ve SAP kontrolü korunur.
- Gerçek RTF tekrarında storeToURL tamamlandıktan sonra close çağrısında native LibreOffice kapanması gözlendi. Bridge bu özel DisposedException durumunda oturum sıfırlama yanıtı verir. PDF doğrulama korunur. Dışa aktarım hataları başarılı sayılmaz.
- Bridge regresyon testi düzeltmeden önce başarısız oldu. Son sette normal dönüşüm, kapanışta DisposedException, dışa aktarım hatası ve diğer kapanış hataları için 5/5 test geçti. Güncel solution testlerinde 78 birim testi ve 4 RabbitMQ entegrasyon testi geçti.
- Gerçek EdiTT net48 servis EXE'siyle DOCX, XLSX, TXT ve PDF pass-through denemeleri geçti. Düzeltilmiş Office paketinin source/cache/Worker DLL SHA256 değerleri eşleşti. RTF, güncel paketle art arda beş ayrı servis başlangıcında 5/5 geçti. RTF süreleri motor başlangıcı dahil 9,59–22,22 saniyeydi. Bu ölçüm sürekli oturumdaki sıcak dönüşüm süresi değildir.
- Türkçe Word kılavuzu 9 sayfa olarak üretildi ve tüm sayfalar görsel kontrolden geçirildi.
- Bu çalışma canlı/test DB'ye kayıt yazmadı, Windows hizmetini kurmadı. Ortam yapılandırmasıyla DB ve File Access uçtan uca kabulü ayrıca yapılacak.

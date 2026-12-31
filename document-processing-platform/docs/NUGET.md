# NuGet ile dönüşüm kütüphanelerini kullanma

Dönüşüm kütüphaneleri aynı kaynaktan netstandard2.0 ve net10.0 hedefleriyle derlenir. .NET Framework 4.8 tüketicisi netstandard2.0 DLL’lerini kullanır. Windows Office motoru ayrı LibreOffice runtime NuGet’iyle dağıtılır.

## Paket üretimi

[Adım adım paketleme ve kontrol](../NUGET-PAKETLEME.txt) için proje sürümlerini koruyun. Her paketin sürümünü kendi csproj dosyasından okuyun. `Converters.Image` JPEG/JPG, PNG, BMP, GIF ve çok sayfalı TIFF/TIF dönüşümünü sağlar. P7S içeriği `Conversion` paketindeki CMS sağlayıcısında açılır; ayrık imzada asıl belge gerekir. Görsel motoru için ayrı sunucu uygulaması kurulmaz; codec bağımlılıkları NuGet/publish ile taşınır. `AddImageConversion(configuration)` motoru, `AddDocumentConversion(configuration)` orchestrator ve CMS ayarlarını kaydeder. [Görsel kapsamı](IMAGE_CONVERSION.md), [CMS davranışı](CMS_CONVERSION.md), [paket ve hedef sözleşmesi](FORMAT_SUPPORT.md).

```powershell
.\tools\pack-converters.ps1
.\tools\pack-libreoffice-runtime.ps1 -RuntimeSource C:\Paketler\LibreOffice\win-x64 -Version 0.1.0-preview.2
```

RuntimeSource, tools/libreoffice akışıyla önceden hazırlanmış tam Windows x64 dağıtımıdır. Runtime paketini üreten makinede kullanılır. Paketler artifacts/packages klasörüne yazılır. Aynı sürüm yeniden yayımlanmak yerine yeni sürüm numarasıyla üretilmelidir.

27 Kasım 2026 görünüm düzeltmesi **0.1.0-preview.5** ile yayıma hazırlanmıştı; aynı düzeltme preview.6'da korunur. LibreOffice native runtime sürümü **0.1.0-preview.2**'dir. Önceki preview.2 runtime kuruluysa motor dosyalarını tekrar üretmek veya sunucuya aktarmak gerekmez. Preview.3/preview.4 önceki çalışmanın yerel hazırlık sürümleridir.

DOCX yüzen tablo düzeltmesi `LibreOffice:UsePersistentProcess=true` olan UNO yolunda uygulanır. EdiTT Worker ve NuGet örneği bunu zaten açar. Ayrı CLI dönüşüm yolu bu düzeltmeyi uygulamaz. Netstandard2.0 ve net10.0 Office DLL'leri aynı bridge düzeltmesini içerir. Genel ölçeklendirme veya font değiştirme yapılmaz.

İçeriği doğrulanmış DOCX/XLSX/PPTX dosyaları eski .doc/.xls/.ppt uzantısıyla kaydedilmişse aynı belge ailesi içinde doğru motor türüne yönlendirilir. İçerik uyuşmazlıkları, genel ZIP ve makrolu formatlar bu değişiklikle serbest bırakılmaz. HTML ve gömülü CMS içeriği desteklenir. OCR kapsam dışıdır; TIFF/TIF desteği preview.6 ile Image motoruna eklenmiştir.

## Başka projede tüketim

artifacts/packages içindeki nupkg dosyalarını ortak klasöre veya özel NuGet feed’ine taşıyın. Visual Studio NuGet kaynaklarına bu kaynağı ekleyin ve preview sürümleri için Include prerelease seçeneğini açın. Conversion, Storage, Converters.Office, Converters.Text ve Runtime.LibreOffice.WinX64 paketlerini uygulamaya ekleyin. Core, Contracts ve ProcessExecution NuGet bağımlılıklarıyla çözülür.

Runtime paketi buildTransitive targets üzerinden executable build ve publish dizinine tam runtimes/libreoffice/win-x64 ağacını kopyalar. Profil, Python/UNO, fontlar ve lisans dosyaları aynı dağıtımda taşınır. Runtime dosyaları uygulamanın kurulum paketine dahildir. Hizmet çalışırken NuGet kaynağına erişmez. İlk restore, 478 MiB boyutundaki runtime paketini bir kez önbelleğe açar.

## Temiz tüketici testi

Windows x64 üzerinde 11 yönetilen paket ile LibreOffice runtime paketini aynı boş klasörde toplayın. PowerShell 7 ile çözüm dizininden çalıştırın.

```powershell
pwsh -NoProfile -File tools/test-nuget-consumer.ps1 -PackageDirectory artifacts/packages
```

Betik geçici bir dizinde bağımsız proje ve boş paket önbelleği oluşturur. NuGet.org erişimi gerekir. Yerel paketlerin SHA-256 değerlerini karşılaştırır. net10.0 ve net48 için TXT, CSV, RTF, HTML ve PNG dosyalarını dönüştürür. İki hedef için de beş PDF beklenir. Çıktı yolu ilk satırda yazılır. Test verileri inceleme için korunur. Ayrıntılar [paket doğrulama rehberindedir](Development/PaketDogrulama.md).

## Paket tüketim örneği

samples/DocumentProcessing.Sample.NuGet yalnızca PackageReference kullanır. NuGet.Config artifacts/packages dizinine bakar. Örnek Office, Text, Image ve Html motorlarını kaydeder. Paket sürümü değiştiğinde örneğin PackageReference değerlerini güncelleyin. Client ve Polling derleme kapsamındadır. Kuyruk veya veri tabanı çalıştırılmaz.

```powershell
dotnet restore samples/DocumentProcessing.Sample.NuGet/DocumentProcessing.Sample.NuGet.csproj --configfile samples/DocumentProcessing.Sample.NuGet/NuGet.Config
dotnet build samples/DocumentProcessing.Sample.NuGet -c Release -f net48 --no-restore
.\samples\DocumentProcessing.Sample.NuGet\bin\Release\net48\DocumentProcessing.Sample.NuGet.exe C:\TestBelgeleri C:\DocProc\Out
```

Örnek Windows üzerinde paketle gelen runtime yolunu varsayılan olarak kullanır. Üçüncü argüman alternatif runtime dizini için kullanılabilir. Modern .NET tüketimi aynı projedeki net10.0 hedefiyle yapılır.

AddOfficeConversion, AddTextConversion, AddImageConversion ve AddHtmlConversion motorları, AddDocumentConversion orchestrator ve IPdfMetadataReader servisini kaydeder. AddFileStorage veya uygulamanın IDocumentSource ve IArtifactStore uygulamaları kaynak ve çıktıyı yönetir. Uygulama başlangıcında host bir kez başlatılır. İşler IConversionOrchestrator.ExecuteAsync üzerinden çalışır. PDF sayfa bilgileri IPdfMetadataReader.ReadPages ile okunur. Uygulama kapanırken host durdurulur.

## EdiTT kullanımı

STBEbys.DocumentProcessingWorker net48 Windows hizmeti paketleri doğrudan çağırır. EdittHelper DB ve File Access işlemlerini yürütür. DocumentConverter aynı süreçte orchestrator ve PDF metadata servisini kullanır. Başarılı kayıt ayrı Tika işçisine verilir. Projedeki README, App.config ve /test komutu kurulum ayrıntılarını içerir.

## Çalışma yolları ve destek

Windows üzerinde kısa bir çalışma dizini seçin, örneğin C:\DocProc\Work. Profil klasörleri de toplam yol uzunluğuna dahildir. NuGet önbelleği ve build/publish çıktısının da yeterince kısa yolda olması gerekir.

Kalıcı LibreOffice modu Windows bundle’ını kullanır. Windows runtime paketi Windows x64 içindir. Linux tüketimi platforma uygun runtime ve mevcut ayrı süreç moduyla ayrıca doğrulanır. Office, Text ve PDF geçişi çalışan motorlardır. Image projesi mevcut taslak durumundadır. İmzalı paketler, OCR, TIFF, küçük resim ve EdiTT özel belge üretimi ayrı iş akışlarıdır.

## HTML → PDF (Windows x64)

`DocumentProcessing.Converters.Html` paketini ekleyin. `DocumentProcessing.Converters.Html.DependencyInjection`
ad alanından `services.AddHtmlConversion()` çağrısını yapın. Otomatik algılama için Core ve
Conversion paketlerinin en az 0.1.0-preview.8 sürümünü kullanın. UTF-8 içeriği
`DocumentType.Html` veya .html dosyası olarak gönderin. CSS'i belgeye, görselleri data URL
olarak içeriğe ekleyin. JavaScript ve harici kaynaklar kapalıdır.

Windows x64 üzerinde `pwsh ./tools/pack-converters.ps1` ilk paketlemede tarayıcıyı
`tools/chromium/runtime` dizinine indirir. Bu dizin Git'e eklenmez. Kaynak koddan
yayın almadan önce `pwsh ./tools/chromium/bootstrap-chromium.ps1` çalıştırın.
Playwright güncellendiğinde projedeki ve paketleme betiğindeki tarayıcı revizyonunu da güncelleyin.

HTML paketi Chromium ve lisans dosyasını içerir. NuGet, Microsoft.Playwright ve platform
bağımlılıklarını yükler. Müşteriye `.playwright` ve `runtimes/chromium/win-x64` dahil
yayın dizininin tamamını dağıtın. Ayrı tarayıcı kurulumu gerekmez.

# EdiTT NuGet pilotu

EdiTT solution içindeki STBEbys.DocumentProcessingWorker projesi .NET Framework 4.8 Windows hizmetidir. İş seçimi, File Access, PDF kaydı ve Tika için mevcut EdiTT Business ve Data sınıflarını kullanır. DocumentProcessing NuGet kütüphaneleri aynı süreçte çağrılır.

## Paketler

DocumentProcessing.sln dizininde paketleri üretin. İkinci komut yalnızca hazır LibreOffice paketi bulunmadığında gerekir. [Paket üretim ve doğrulama adımları](../NUGET-PAKETLEME.txt).

```powershell
.\tools\pack-converters.ps1
.\tools\pack-libreoffice-runtime.ps1 -RuntimeSource C:\Paketler\LibreOffice\win-x64 -Version 0.1.0-preview.2
```

EdiTT Worker projesinin NuGet.Config dosyası kardeş YeniConverter reposundaki artifacts/packages klasörünü yerel kaynak olarak kullanır. Worker csproj bu dizin varsa RestoreAdditionalProjectSources üzerinden solution restore işlemine de ekler. Başka makinede NuGet kaynağını solution veya kullanıcı yapılandırmasında ortak klasör ya da özel feed olarak düzenleyin. Runtime paketi LibreOffice dosyalarını build/publish çıktısına otomatik kopyalar.

## Derleme ve yerel test

```powershell
Set-Location C:\Repositrories\editt\STBEbys
MSBuild .\STBEbys.DocumentProcessingWorker\STBEbys.DocumentProcessingWorker.csproj -restore -m:1 -p:Configuration=Release -p:BuildProjectReferences=false
.\STBEbys.DocumentProcessingWorker\bin\Release\net48\STBEbys.DocumentProcessingWorker.exe /test C:\TestBelgeleri\ornek.docx C:\DocProc\Test
```

BuildProjectReferences=false, bağımlı EdiTT projelerinin aynı yapılandırmadaki mevcut çıktılarıyla yalnızca Worker’ı derler. İlk kurulumda bağlı EdiTT projeleri de derlenmelidir. /test modu DB bağlantısı başlatmadan dosyayı NuGet motoruyla çevirir.

EdiTT DokumanBusiness.Save, orijinal belgeye bağlı gösterim kopyalarını aynı dosya kontrolünden ayırır. Böylece PDF pass-through sonucu orijinalle aynı hash değerinde olsa da ayrı fiziksel gösterim dosyası kaydedilebilir. Normal yükleme ve SAP denetimleri korunur. Worker ile güncel Business DLL çıktısını birlikte dağıtın.

Normal hizmet için mevcut test ortamının DB, NHibernate ve File Access yapılandırmasını yeni exe.config dosyasına aktarın. Hizmet aktörünü ve kısa bir workerDocsFolder yolunu girin. Tika ayarları mevcut HTTP entegrasyonunu kullanır. Tam alan ve hizmet kurulum adımları EdiTT Worker README dosyasındadır.

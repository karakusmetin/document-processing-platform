# NuGet paketlerini bağımsız tüketicide doğrulama

Bu kontrol, kaynak projelerle çalışan bir dönüşümün dağıtılan paketlerle de çalışıp çalışmadığını gösterir. SDK ve PowerShell hazırlığı için [paketleme adımlarını](../../NUGET-PAKETLEME.txt) izleyin.

## Testi çalıştırma

Windows x64 makinede PowerShell 7, .NET 10 SDK, .NET Framework 4.8 ve NuGet.org erişimi gerekir. İki uygulama çıktısı, paketler ve açılmış çalışma zamanları için birkaç GB boş yer bırakın. Depoyu kısa bir yola klonlayın. Betik %LOCALAPPDATA%/dpp-<kimlik> altında yeni bir dizin açar.

1. Yeni bir klasöre [yönetilen paketleri](../../tools/pack-converters.ps1) üretin. Aynı klasöre uyumlu LibreOffice nupkg dosyasını ekleyin. Dağıtım değiştiyse [runtime betiği](../../tools/pack-libreoffice-runtime.ps1) ile yeniden üretin.
2. [Örnek projenin](../../samples/DocumentProcessing.Sample.NuGet/DocumentProcessing.Sample.NuGet.csproj) doğrudan sürümlerini kontrol edin. Tek bir ortak sürüm verdiyseniz örnek de bu seti istemelidir. Sembol paketleri sayılmaz.
3. Çözüm dizininden aşağıdaki komutu çalıştırın. Klasörü kendi çıktınıza göre değiştirin.

```powershell
pwsh -NoProfile -File tools/test-nuget-consumer.ps1 -PackageDirectory artifacts/packages
if ($LASTEXITCODE) { throw 'Paket doğrulaması tamamlanmadı.' }
```

[Betik](../../tools/test-nuget-consumer.ps1) örnek kodunu geçici dizine kopyalar. Ürün projelerini referans almaz. Üst dizindeki Directory.Build.props, Directory.Build.targets ve Directory.Packages.props ayarlarını bu projeden ayrı tutar. Her çalışmada boş bir global paket klasörü seçer. NuGet HTTP önbelleği kullanılabilir. [Kaynak eşlemesi](../../samples/DocumentProcessing.Sample.NuGet/NuGet.Config) ürün paketlerini yerel klasöre yönlendirir. Betik verilen 12 arşivin her birini önbellekteki dosyayla SHA-256 üzerinden karşılaştırır.

## Hangi kanıt neyi gösterir?

| Kontrol | Kabul | Sınır |
| --- | --- | --- |
| Restore | Proje paketleri birebir eşleşir ve denetim geçer | Harici bağımlılıklar da erişilebilir olmalı |
| Derleme | net10.0 ve net48 ayrı ayrı derlenir | net48, kütüphanelerin netstandard2.0 varlıklarını kullanır |
| Metin | TXT ve CSV için PDF oluşur | Karakter ve sütun yerleşimini ayrıca inceleyin |
| Office | RTF, paketli LibreOffice ile dönüşür | DOCX, XLSX ve PPTX görünümü için [ayrı kontrol](../FIDELITY.md) gerekir |
| HTML | Gömülü sayfa, paketli Chromium ile açılır | Dış kaynak politikası ayrıca sınanır |
| Görsel | Sentetik PNG işlenir | Çok sayfalı TIFF ve limitler [motor testlerindedir](Dogrulama.md) |

İki hedef için de beş PDF ve sıfır çıkış kodu beklenir. Client ve Polling paketleri bağımlılık kontrolüne dahildir. Kalıcı veri deposu, mesaj teslimi, CMS ve eşzamanlı yük bu denemede çalışmaz.

## Hata ayırma

- NU1101 veya NU1102 durumunda önce klasör ve sürümleri eşleştirin. Eksik yerel ürün paketini dış kaynağa açmayın.
- NU1903 durumunda [bağımlılık kararını](Bagimliliklar.md) izleyin. Denetimi susturmayın.
- MSB3030 veya FileNotFoundException görülürse obj/project.assets.json ile gerçek önbellek ve çıktı dosyalarını karşılaştırın. Yalnızca nupkg dosyasının durması açılan DLL dosyalarının da yerinde olduğunu göstermez. İlk denemelerde sistemin geçici klasöründeki bazı dosyalar restore sonrasında bulunamadığı için test artık %LOCALAPPDATA% altında çalışır. MSB3030 ile bildirilen dosya diskte varsa tam yol uzunluğunu da ölçün. Bu projede 260 karakter ve üzerindeki bazı LibreOffice yolları kopyalanamadı.
- Paket adı karşılaştırmasında ToLowerInvariant kullanın. Türkçe ortamda Image ve Infrastructure adlarının başındaki I, NuGet önbelleğindeki i harfinden farklı eşleşebilir.
- RuntimeNotFound durumunda geçici uygulamanın bin/Release altındaki ilgili hedefte runtimes dizinini ve .playwright sürücüsünü inceleyin.
- Yalnızca net48 başarısızsa bağlama yönlendirmelerini, işlem mimarisini, yol uzunluğunu ve netstandard2.0 bağımlılıklarını inceleyin.

İlk satırdaki Consumer workspace yolunu kaydedin. out-net10.0 ve out-net48 altındaki PDF'leri inceleyin. Test bitince yalnızca bu çalışmaya ait geçici klasörü temizleyebilirsiniz. Genel NuGet önbelleğini silmek gerekmez.

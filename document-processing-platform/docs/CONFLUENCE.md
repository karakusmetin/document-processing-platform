# Document Processing Platform | Belge çevrim motoru

[Bitbucket’ta kaynak kodu aç](https://tlcbitbucket.innova.com.tr/projects/EDITT/repos/documentprocessingplatform/browse)

EdiTT’te bir Word belgesini, Excel tablosunu ya da taranmış bir evrakı önizlemeye açtığımızda farklı türdeki dosyaları aynı ekranda gösterebiliyoruz. Bunun için EdiTT’in Converter servisleri, belgenin aslını koruyarak PDF biçiminde bir gösterim kopyası hazırlıyor.

**Document Processing Platform, bu servislerin dosya çevrimini yapan ortak motorudur.** Hangi dosyanın nasıl okunacağını, hangi dönüştürücünün çalışacağını ve üretilen çıktının kullanılabilir olup olmadığını motor belirler. Bugün desteklediğimiz hedef biçim PDF. EdiTT bu çıktıyı belge önizlemesinde kullanıyor. Başka bir uygulama da aynı motoru kendi iş akışından çağırıp üretilen PDF’yi kendi ihtiyacına göre saklayabilir.

## Çevrim işini neden ortak bir motorda topladık?

Bir Excel dosyasını PDF’ye çevirirken baskı alanı ve sayfa sonları, çok sayfalı bir TIFF dosyasında ise sayfaların sırası ve yönü önem taşıyor. Bu ayrıntıları her serviste ayrı ayrı ele almak, aynı sorunla karşılaşan ekiplerin aynı düzeltmeyi tekrar yapmasına yol açıyor.

Çevrim kurallarını ilgili motor paketinde topladık. Örneğin bir Word tablosunun sayfaya sığmamasıyla ilgili düzeltmeyi Office motorunda yapabiliyoruz. Bu motoru kullanan servisler, yeni paket sürümünü kendi örnek belgeleriyle sınayıp uygulamalarına alabiliyor.

## EdiTT’te servis ve motor nasıl birlikte çalışıyor?

Bir yazıya eklenen DOCX dosyasını ele alalım.

1. **EdiTT servisi** çevrilecek kaydı seçer ve kaynak dosyayı File Access üzerinden alır.
2. **Çevrim motoru** dosyanın türünü içeriğiyle karşılaştırır, Office motorunu seçer ve LibreOffice ile PDF’ye çevirir.
3. **Motor** üretilen PDF’nin açılabildiğini ve en az bir sayfa içerdiğini kontrol eder. İşlem başarısızsa hata kodunu ve yeniden denenip denenemeyeceğini bildirir.
4. **EdiTT servisi** başarılı sonucu asıl belgeyle ilişkilendirerek kaydeder. Metin çıkarma gibi sonraki işlemler EdiTT’in ilgili servislerinde yürür.

EdiTT pilotunda bu çağrıyı .NET Framework 4.8 ile çalışan `STBEbys.DocumentProcessingWorker` yapıyor. Motoru NuGet paketleriyle aynı süreçte kullanıyor. Böylece dosya çevrimi için ayrıca bir HTTP servisi kurmak gerekmiyor.

## Hangi dosyaları işleyebiliyoruz?

| Dosya türü | Motorun yaptığı işlem |
| --- | --- |
| Word, Excel, PowerPoint ve RTF | LibreOffice ile belgeyi, çalışma sayfalarını veya sunumu PDF’ye çevirir. |
| TXT ve CSV | Metni ve tablo verilerini PDF sayfalarına yerleştirir. |
| JPEG, PNG, BMP, GIF ve TIFF | Görselleri PDF’ye aktarır. Çok sayfalı TIFF dosyalarını da işler. |
| HTML | Paketle gelen Chromium ile PDF üretir. JavaScript ve dış kaynak erişimi kapalıdır. |
| PDF | Mevcut PDF’yi doğrular ve yeniden çizmeden aktarır. |
| P7S / CMS | İçine belge gömülmüşse belgeyi çıkarıp uygun motora yönlendirir. Ayrık imzada asıl belge ayrıca gerekir. |

Görseli PDF’ye çevirmek metin tanıma (OCR) işlemini kapsamaz. P7S içinden belgeyi çıkarmak da elektronik imzanın geçerliliğini doğrulamaz.

## Başka bir uygulamada nasıl kullanabiliriz?

.NET uygulamaları motoru NuGet üzerinden doğrudan çağırabilir. Web uygulamaları dosyayı `POST /api/conversions/pdf` adresine `file` alanıyla gönderebilir. Arka planda çalışan servisler ise RabbitMQ üzerinden gelen işleri veya mevcut iş tablosundan aldıkları kayıtları aynı motora iletebilir.

## NuGet paketlerini nasıl alabilirim?

Bitbucket’tan kaynak kodu aldıktan sonra Windows x64 üzerinde PowerShell 7 ile `DocumentProcessing.sln` dosyasının bulunduğu dizini açın. .NET 10 SDK kurulu olmalı. İlk çalıştırmada NuGet kaynaklarına ve Chromium indirme adresine erişim gerekir.

```powershell
$out = Join-Path $PWD ("artifacts/paket-" + [guid]::NewGuid().ToString('N'))
pwsh -NoProfile -File tools/pack-converters.ps1 -OutputDirectory $out
if ($LASTEXITCODE) { throw 'Paket üretimi tamamlanamadı.' }
Get-ChildItem $out -Filter *.nupkg
```

Betik 11 paket üretir. Office çevrimi için uyumlu `DocumentProcessing.Runtime.LibreOffice.WinX64` paketini aynı klasöre ekleyin. Hazır paket yoksa onaylı LibreOffice dağıtımından nasıl üretileceği `NUGET-PAKETLEME.txt` dosyasında anlatılıyor.

Visual Studio’da **Tools → Options → NuGet Package Manager → Package Sources** bölümünden bu klasörü yerel kaynak olarak ekleyin. Ön sürümleri görmek için **Include prerelease** seçeneğini açın. Örneğin Word belgelerini dosya sisteminden okuyacak bir uygulamada `DocumentProcessing.Conversion`, `DocumentProcessing.Storage`, `DocumentProcessing.Converters.Office` ve LibreOffice çalışma zamanı paketlerini kullanın. Servis kayıtlarını `samples/DocumentProcessing.Sample.NuGet` projesinde görebilirsiniz.

## Paketleri nasıl doğrulayabilirim?

12 paket aynı klasördeyken .NET Framework 4.8’in de kurulu olduğu makinede aynı PowerShell oturumundan çalıştırın.

```powershell
pwsh -NoProfile -File tools/test-nuget-consumer.ps1 -PackageDirectory $out
```

Betik bağımsız bir uygulamada TXT, CSV, PNG, RTF ve HTML dosyalarını hem .NET 10 hem de .NET Framework 4.8 ile çevirir. Her hedef için beş PDF beklenir. Kuruma özgü şablonlarda sayfa düzenini ayrıca kontrol edin. Örneğin bir Excel raporunda son sütunun başka sayfaya taşıp taşmadığını örnek çıktı üzerinden inceleyin.

# Bitbucket üzerinden NuGet doğrulaması

## Kapsam ve devreye alma durumu

Hedef depo [EDITT / DocumentProcessingPlatform](https://tlcbitbucket.innova.com.tr/projects/EDITT/repos/documentprocessingplatform/browse). Bu rehber kurum içi Bitbucket Data Center düzeni için hazırlandı. Kurumun kullandığı CI sunucusu henüz teyit edilmedi. Önce depodaki **Builds**, bağlı uygulamalar ve webhook kayıtlarından mevcut işi kontrol edin. Aynı commit için ikinci bir iş açmadan önce mevcut plana bir adım eklemeyi değerlendirin.

Depoda ortak [PowerShell giriş noktası](../../tools/ci-verify-nuget.ps1) ve [Jenkinsfile](../../Jenkinsfile) bulunur. Jenkins seçilirse bu tanımı kullanın. Bamboo seçilirse aynı PowerShell komutunu plan adımına ekleyin. GitHub Actions dosyası ayrı bir akıştır. Bitbucket’a dosya göndermek tek başına CI işini oluşturmaz.

**Canlı kabul ölçütü** — Bir deneme PR’ının son commit’i için Bitbucket’ta doğru işe bağlantı görünmeli. Başarılı işte 12 paket indirilebilmeli. Bilerek hatalı yapılandırılan denemede iş kırmızı olmalı ve paketler dağıtıma çıkmamalı.

## 1. Depo yerleşimini belirleyin

Git kökünü `git rev-parse --show-toplevel` ile bulun. Depoyu Bitbucket’a aktarırken seçilen yerleşim Jenkins'in Script Path değerini belirler.

| Git kökündeki dosya | Jenkins Script Path | Bamboo çalışma dizini |
| --- | --- | --- |
| document-processing-platform/DocumentProcessing.sln | document-processing-platform/Jenkinsfile | document-processing-platform |
| DocumentProcessing.sln | Jenkinsfile | Checkout kökü |

Jenkinsfile iki yerleşimi de çalışırken tanır. İlk checkout öncesinde Jenkins'in dosyayı hangi yoldan okuyacağını yine de belirtin. Worker ve web dizinlerinin konumu için [dal rehberine](Branching.md) bakın.

## 2. Windows ajanını hazırlayın

- Windows x64, 64 bit PowerShell 7, kararlı .NET 10 SDK ve .NET Framework 4.8 kullanın. SDK seçimini [global.json](../../global.json) belirler. Test hesabında `pwsh`, `dotnet` ve Git erişilebilir olmalı.
- Kısa bir checkout dizini ve yazılabilir yerel kullanıcı profili ayırın. Örnek çalışma dizini `C:\ci\dpp`. Ajan hesabı %LOCALAPPDATA% altında klasör açabilmeli. Uzun yol hatalarında önbellek yolunu da ölçün.
- Ajanın NuGet.org ve Playwright tarayıcı dağıtımına erişimini kontrol edin. Kurum proxy ayarlarını ajan hesabında tanımlayın. Sertifika denetimini devre dışı bırakmayın.
- İlk kurulumda eşzamanlı iş başına yaklaşık 15 GB boş alan ve 60 dakika zaman aşımıyla başlayın. Bunlar başlangıç önerileridir. Kendi ajanınızdaki soğuk çalışmanın süresini ve disk kullanımını ölçün.
- Ajan hesabı Chromium ve LibreOffice alt süreçlerini çalıştırabilmeli. Gerekli fontlar servis hesabında da görünmeli. Yetkileri gerçek bir belge kullanmadan, betikteki sentetik örneklerle sınayın.
- Her işe ayrı checkout ayırın. Jenkinsfile başlarken mevcut iş alanını temizler. Bu alana paylaşılan belge, kalıcı paket veya başka işe ait dosya koymayın.
- PR kodu ajan üzerinde komut çalıştırır. Yalnızca güvenilen dalları otomatik çalıştırın. Güvenilmeyen katkıları ayrı ve tek kullanımlık ajanlarda, yayın anahtarı vermeden inceleyin.

## 3. LibreOffice kaynağını tanımlayın

[Üretim kılavuzuna](../../NUGET-PAKETLEME.txt) göre hazırlanan LibreOffice paketini checkout dışında, ajan hesabının yalnızca okuyabildiği bir konuma yerleştirin. Bu paket yüzlerce MB büyüklüğündedir. Her PR’da tekrar MSI açılması gerekmez. Kaynağı değiştirdiğinizde paket sürümünü ve doğrulanmış SHA-256 değerini birlikte güncelleyin.

| Ajan ortam değişkeni | Değer |
| --- | --- |
| DPP_RUNTIME_PACKAGE | Örneğin C:\ci-assets\DocumentProcessing.Runtime.LibreOffice.WinX64.0.1.0-preview.2.nupkg |
| DPP_RUNTIME_SHA256 | Onaylı arşivin bağımsız kaydedilmiş 64 haneli SHA-256 değeri |

Yetkili kişi onaylı dağıtımın ilk kaydında aşağıdaki komutu kullanabilir. Hash değerini her işte doğrulanacak dosyadan yeniden türetmeyin. Beklenen değeri CI yapılandırmasında sabit tutun.

```powershell
Get-FileHash -LiteralPath 'C:\ci-assets\DocumentProcessing.Runtime.LibreOffice.WinX64.0.1.0-preview.2.nupkg' -Algorithm SHA256
```

CI betiği beklenen sürümü [örnek tüketicinin](../../samples/DocumentProcessing.Sample.NuGet/DocumentProcessing.Sample.NuGet.csproj) PackageReference kaydından okur. Dosya adı veya hash uyuşmazsa test başlamadan durur. Paket klasörüne kopyaladıktan sonra ikinci kontrolü yapar.

## 4. Önce ajan hesabıyla elle sınayın

Üstteki iki değişkeni ajan ortamına ekleyin. Windows servisinde ortam değiştirildiyse yeni bir ajan oturumu gerekebilir. Çözüm dizininden çalıştırın.

```powershell
dotnet --version
dotnet --list-runtimes
Test-Path -LiteralPath $env:DPP_RUNTIME_PACKAGE
pwsh -NoProfile -NonInteractive -File tools/ci-verify-nuget.ps1
if ($LASTEXITCODE -ne 0) { throw 'NuGet doğrulaması başarısız.' }
```

Tek seferlik yerel denemede aynı betiğe `-RuntimePackage` ve `-RuntimeSha256` parametreleri de verilebilir. Bu değerler ortam değişkenlerinin önüne geçer.

### İş sırası ve hata davranışı

1. Platform, dosya adı, paket sürümü ve hash doğrulanır. Her çalışma için `artifacts/ci/<kimlik>` altında boş bir çıktı klasörü açılır.
2. UnitTests ve Api.Tests projeleri Release modunda çalışır. Hata halinde paketleme başlamaz.
3. [pack-converters.ps1](../../tools/pack-converters.ps1) projelerin sürümlerini koruyarak 11 paket üretir. Chromium eksikse bootstrap çalışır. HTML arşivinde tarayıcı ve buildTransitive hedefleri denetlenir.
4. Onaylı LibreOffice arşivi eklenir. [test-nuget-consumer.ps1](../../tools/test-nuget-consumer.ps1) ayrı proje ve paket klasörü açar. Tüm yerel paketleri SHA-256 ile karşılaştırır. NuGet denetimi geçişli bağımlılıkları da kapsar.
5. net10.0 ve net48 uygulamaları TXT, CSV, RTF, HTML ve PNG örneklerini işler. Her hedefte beş PDF ve doğru dosya başlığı beklenir. Testin sınırları için [paket doğrulama rehberine](PaketDogrulama.md) bakın.
6. CI çağrısında `-CleanWorkspace` geçici tüketici dizinini normal çıkışta ve hatada temizler. Ajan zorla sonlandırılırsa dizin kalabilir. Elle incelemede aynı tüketici betiğini bu anahtar olmadan çalıştırın.
7. Başarı halinde son satırda `Validated NuGet packages` ile çıktı dizini görünür. Başarısız çalışmanın klasöründe kısmi paketler kalabilir. CI yalnızca başarılı çalışmanın dosyalarını arşivlemelidir.

Bu iş RabbitMQ/Docker entegrasyonunu, web arayüzünü ve belge görünümünü test etmez. NuGet sunucusuna yayın yapmaz.

## 5A. Jenkins ile bağlama

1. Jenkins yöneticisi [Atlassian Bitbucket Server Integration](https://plugins.jenkins.io/atlassian-bitbucket-server-integration/) ve Pipeline desteğini kontrol eder. Mevcut kurumsal Bitbucket bağlantısını tercih edin. Gerekirse yöneticiniz sunucuyu tanımlar ve webhook yönetimi için eklentinin istediği yetkiyi ayrı bir kimlikle sağlar. Token'ı Jenkinsfile içine koymayın.
2. Windows ajanına `dpp-windows-x64` etiketi verin veya Jenkinsfile içindeki etiketi gerçek ajan etiketiyle eşleştirin. İki DPP ortam değişkenini ajan yapılandırmasına ekleyin.
3. **New Item → Multibranch Pipeline** oluşturun. Branch Sources altında Bitbucket Server bağlantısını, EDITT projesini ve documentprocessingplatform deposunu seçin. Checkout için salt okuma yetkili kimlik kullanın.
4. Build Configuration altında Jenkinsfile için uygun Script Path değerini girin. Kurulu eklentide dal ve PR keşfini kontrol edin. main ve develop değişiklikleri ile bu dallara açılan veya güncellenen PR’ları hedefleyin. Filtre yalnızca dal adını okuyorsa PR işlerini dışlamadığını bir denemeyle doğrulayın.
5. İlk taramayı başlatın. Webhook yapılandırmasının Jenkins’e ulaştığını ve aynı olay için iki iş oluşmadığını kontrol edin. Elle başlatılan iş tek başına webhook doğrulaması sağlamaz.
6. Başarıdan sonra ilgili build'in Artifacts bölümünde 12 nupkg beklenir. Jenkinsfile başta bu işe ayrılan workspace'i temizler, aynı işin eşzamanlı çalışmasını engeller ve yalnızca başarılı sonuçta arşivleme yapar. Uzun dönem saklama sınırını Jenkins işinde belirleyin.
7. İlgili PR'da durum bağlantısını açıp checkout edilen commit ile bildirilen commit'i karşılaştırın. PR birleşim commit’i kullanan kurulumlarda kaynak dal durumunun hangi revizyona yazıldığını ayrıca sınayın.

## 5B. Bamboo ile bağlama

1. [Bitbucket ve Bamboo bağlantısını](https://confluence.atlassian.com/bitbucketserver/bamboo-integration-776639871.html) kontrol edin. İlgili depoyu linked repository olarak seçin. Mevcut planda ayrı bir Windows job veya yeni plan tanımlayın.
2. Windows x64 ajan gereksinimini ve DPP ortam değişkenlerini tanımlayın. İlk görev temiz source checkout olmalı. Çıktı klasöründe önceki işin dosyaları kalmamalı.
3. Script görevi için Windows komut yorumlayıcısında aşağıdaki satırları kullanın. Working subdirectory alanını ilk tablodan seçin.

```bat
pwsh -NoProfile -NonInteractive -File tools/ci-verify-nuget.ps1
exit /b %ERRORLEVEL%
```

4. Artifact tanımını checkout köküne göre yapın. Üst dizinli düzende Location `document-processing-platform/artifacts/ci`, diğerinde `artifacts/ci`. Copy pattern `*/*.nupkg`. Yalnızca başarılı işin paketlerini paylaşın. Başarısız sonuçta da arşiv alan kurulumlarda aktarımı başarıya bağlı bir sonraki aşamaya taşıyın.
5. Depo tetikleyicisini ve PR plan dallarını etkinleştirin. Bitbucket’a sonuç bildiriminin doğru revizyona gittiğini test edin. Jenkins ve Bamboo seçeneklerinden ekipte kullanılanı devreye alın.

## 6. İlk kabul ve bakım

| Deneme | Beklenen sonuç |
| --- | --- |
| Doğru runtime ve gerçek commit | İki test projesi geçer, iki hedef beşer PDF üretir, 12 nupkg indirilebilir. |
| Deneme işinde yanlış SHA-256 | Betik 1 ile çıkar. Paket arşivi oluşmaz. Paylaşılan ajan değişkenini değiştirmeyin. |
| Örnek projede bulunmayan paket sürümü | Restore veya hash kontrolü durur. Önceki işin çıktısı kullanılamaz. |
| PR'a yeni commit | Yeni revizyon için iş başlar. Eski yeşil sonucun yeni değişikliği kapsamadığı görünür. |

İlk deneme için zorunlu bir birleşme kuralı açmayın. Tetikleyici ve sonuç bildirimi doğrulandıktan sonra ekip uygun görürse Bitbucket’ta gerekli başarılı derleme kontrolünü tanımlayabilir.

NU1903 için [bağımlılık grafiğini](Bagimliliklar.md), MSB3030 için tam yol uzunluğunu, RuntimeNotFound için yayın dizinini kontrol edin. Sorun bildirirken CI iş bağlantısını, commit kimliğini, hedef framework'ü ve ilk hata satırını ekleyin. Tüm ortam değişkenlerini günlüğe yazdırmayın.

Paket listesi, hedefler, ajan etiketi veya depo yapısı değişirse Jenkinsfile, PowerShell betikleri, [TXT](../../NUGET-PAKETLEME.txt) ve [Confluence metnini](../CONFLUENCE.md) aynı PR’da kontrol edin.

## 7. Ekip yazısını Confluence’a aktarma

[Uygulama tanıtımı](../CONFLUENCE.md) EDITT alanındaki **Ortak Çözümler ve Teknik Kazanımlar** sayfasının altına hazırlanmıştır. CI işi Confluence’a yayın yapmaz. Yayın işlemi ayrı ve isteğe bağlıdır.

1. [Yayın betiğini](../../tools/publish-confluence.ps1) önce parametresiz çalıştırın. Bu adım ağı kullanmadan Markdown başlığını ve Confluence içerik biçimini denetler.
2. Yetkiniz varsa ve kurum kişisel erişim anahtarına izin veriyorsa ikinci komutu yerel PowerShell 7 oturumunda çalıştırın. Anahtarı yalnızca gizli giriş istemine yazın. Anahtarı repoya, CI günlüğüne veya sohbet mesajına koymayın.
3. Betik EDITT alanında üst sayfayı başlığıyla arar. Tek bir eşleşme varsa ve aynı başlıkta başka bir sayfa yoksa alt sayfayı oluşturur. Ardından sayfa konumunu denetler ve CONFLUENCE.md dosyasını ekler.

```powershell
pwsh -NoProfile -File tools/publish-confluence.ps1
pwsh -NoProfile -File tools/publish-confluence.ps1 -Publish
```

Sayfa oluşturulduktan sonra dosya yüklemesi kesilirse çıktıdaki sayfayı açıp eki kontrol edin. Betik var olan sayfayı güncellemez. Kişisel erişim anahtarı kullanılamıyorsa tarayıcıdan üst sayfada **Create** seçin. Markdown başlığını sayfa başlığı olarak kullanın, biçimlendirilmiş gövdeyi yapıştırın ve dosyayı ekleyin. Yayından sonra üst sayfayı, Bitbucket bağlantısını, tabloyu ve komut bloklarını kontrol edin.

API başvurusu için [Atlassian Confluence REST örneklerine](https://developer.atlassian.com/server/confluence/confluence-rest-api-examples/) bakın.

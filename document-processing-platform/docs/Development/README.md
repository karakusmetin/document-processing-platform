# Geliştirici rehberi

Ortak çevrim motoru dosya türünü belirler, uygun dönüştürücüyü çalıştırır ve üretilen PDF’yi doğrular. EdiTT bu PDF’yi gösterim kopyası olarak kullanır. Aynı dosyayı API ile yükleyen kullanıcı ve kuyruktan işleyen servis aynı format kararından yararlanır. İşin alınması, sonucun teslimi ve tekrar deneme sahipliği giriş noktasına göre değişir.

## İlk gün

Komutları DocumentProcessing.sln yanında çalıştırın. [İlk çalıştırma](../FIRST_RUN.md) ile ortamı kurun. İlk denemede küçük bir TXT kullanın. Böylece Office kurulumu ve tarayıcı bağımlılığı devreye girmez. Ardından aynı yolu bozuk bir PDF ile sınayın. Başarıda okunabilir çıktı, hatada açıklanabilir sonuç arayın.

| Yapılacak iş | Önce okuyun | Sonra doğrulayın |
| --- | --- | --- |
| Bir isteği baştan sona izlemek | [Mimari](Mimari.md) | [API ve istemciler](Girisler.md) |
| Yeni tür veya motor eklemek | [Motorlar](Motorlar.md) | [Ekleme adımları](MotorEkleme.md) |
| Kuyruk veya iş sahipliği değiştirmek | [İş teslimi](IsTeslimi.md) | [Test seçimi](Dogrulama.md) |
| Bağımlılık güncellemek | [Sürüm kararı](Bagimliliklar.md) | [Temiz tüketici testi](PaketDogrulama.md) |
| CI yapılandırmak | [Bitbucket ve Windows ajanı](BitbucketCI.md) | [Ekip için uygulama tanıtımı](../CONFLUENCE.md) |
| Dağıtım almak | [Paketleme TXT](../../NUGET-PAKETLEME.txt) | [NuGet tüketimi](../NUGET.md) |
| Değişiklik göndermek | [Dallar](Branching.md), [kod kuralları](CodingStandarts.md) | [Commit](CommitConvention.md), [kabul listesi](DefinationOfDone.md) |
| İş planlamak | [Plan ve refactor adayları](Plan.md) | [Belge bakımı](Bakim.md) |

## Gelişimi Git üzerinden izlemek

Bir kararın gerekçesi için `git show --stat <kimlik>` ile kapsamı bulun. Sonra ilgili sınıfı ve aynı commit içindeki testleri okuyun. Aşağıdaki kimlikler mevcut geçmişe aittir.

| Commit | Getirdiği yetenek | Bugünkü inceleme noktası |
| --- | --- | --- |
| 6f38a68 | Office ve metin dönüşümü | Motor ile ortak akış arasındaki sınır |
| 1e7032f | Görsel paketleme | Yerel codec ve yayın çıktısı |
| 12e6022 | CMS ve GIF | Gömülü belge ve kare seçimi |
| 767104a, b4a4da1 | HTTP API ve Angular | Yükleme, hata ve dosya indirme |
| 6a1f549 | Eşzamanlı Office oturumları | Havuz kapasitesi ve kapanış |
| 4f2378b | HTML ve paketli Chromium | Kaynak erişimi ve tarayıcı dağıtımı |

Tarihli planlar geçmişin kaydıdır. Bugünkü kapsam için kayıt kodunu, çalışan testleri ve paket içeriğini birlikte kontrol edin.

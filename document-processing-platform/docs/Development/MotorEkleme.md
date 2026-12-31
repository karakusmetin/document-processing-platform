# Yeni bir motoru uçtan uca ekleme

Örnek görev olarak ODS gösterim kopyasını düşünün. Bu bir tasarım örneğidir. Mevcut sürümde ODS desteği varsaymayın.

## 1. Kabul örneklerini belirleyin

Bir geçerli hesap tablosu, uzantısı değiştirilmiş sıradan ZIP, bozuk paket ve mevcut bir XLSX seçin. İlkinde beklenen sayfa sayısını ve baskı alanını kaydedin. Diğerlerinde sırasıyla yanlış türün reddini, kontrollü hatayı ve mevcut davranışın korunmasını arayın. Gerçek müşteri verisi kullanmayın.

## 2. Türü tanıtın

1. Contracts içindeki DocumentType değerlerini koruyun. Core içindeki FileFormat eşlemelerini, uzantıyı ve MIME türünü ekleyin. Aynı türün tüm adlarını iki yönde sınayın.
2. BasicFileFormatDetector içinde içeriğe özgü kanıtı tanımlayın. ZIP başlığı tek başına ODS kanıtı sağlamaz. Okuma sınırını, hasarlı dosyayı ve akış konumunu test edin.
3. [ConverterProviderAdapter](../../src/DocumentProcessing.Conversion/Providers/ConverterProviderAdapter.cs) içindeki TryGetDocumentType yolunu izleyin. Tanıma başarılıyken motor kaydı yoksa destek listesiyle uygulama ayrışır.

## 3. Mevcut motoru değerlendirin

Aynı çalışma zamanı ve çıktı kuralları geçerliyse önce OfficeConverter kapsamını değerlendirin. Ayrı bağımlılık gerekiyorsa HtmlConverter örneğindeki ConverterProviderBase yapısını izleyin. CanConvert yalnızca desteklenen kaynak ve PDF hedefi için true dönsün. ConvertCoreAsync iptal belirtecini alt işlemlere taşısın. Girdi sınırı gerekiyorsa IConverterInputLimit ve BoundedContentReader yolunu inceleyin.

Adaptör ilk uygun motoru kullanır. İki motor aynı türü kabul ediyorsa seçim testini eklemeden kayıt sırasını değiştirmeyin. Adaptör PDF türü ve dolu içerik sözleşmesini denetler. Sonraki aşamada ortak PDF doğrulaması çalışır. CMS gibi iç belge seçen bir sağlayıcıda iç içe işleme sınırını ayrıca yönetin.

## 4. Kullanılabilir hale getirin

- Motorun DependencyInjection kaydını ve proje referanslarını kontrol edin. Worker ve Api Program.cs dosyalarını, doğrudan kütüphane kullanan örnekleri ayrı inceleyin.
- Client kabul listesi, web dosya seçimi ve API hata eşlemesini kontrol edin. Kullanıcı arayüzünün kabul ettiği her türü gerçek bir istekle sınayın.
- Yeni projeyi çözüm ve tools/pack-converters.ps1 listesine ekleyin. Yerel bağımlılıklarda lisans, buildTransitive, hedef mimari ve temiz publish çıktısını kontrol edin.
- Hata kodunu ConversionErrorCodes, katalog, kaynak metni ve ConversionFailureMapper boyunca takip edin. Bozuk dosya yeniden kuyruğa girmesin. Geçici hatada tekrarın güvenli olduğunu test edin.

## 5. Kanıtı hazırlayın

Algılama, motor ve orkestrasyon testlerini ayrı çalıştırın. Paket tüketicisinde motoru kaydedip aynı örneği tekrar dönüştürün. [Bakım tablosunu](Bakim.md) izleyin. PR'a örnek türünü, beklenen sonucu, başarısız senaryoyu ve denenmeyen platformları yazın.

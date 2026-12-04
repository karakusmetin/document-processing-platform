# P7S/CMS gösterim kopyası

`0.1.0-preview.7` ile `DocumentProcessing.Conversion` paketi CMS SignedData içindeki belgeyi açıp mevcut dönüştürücülere verir. Ayrı sunucu kurulumu veya yeni kriptografi uygulaması gerekmez; mevcut `System.Security.Cryptography.Pkcs` kullanılır. Tam EYP, şifreli CMS ve arşiv çıkarma bu özelliğin kapsamında değildir.

## Kapsam

- Gömülü PDF, yeniden kaydedilmeden byte olarak korunur. Üretilen/çıkarılan PDF ayrıştırılabilir ve en az bir sayfalı olmalıdır; yalnızca `%PDF-` kontrolü yeterli sayılmaz.
- Gömülü JPEG/PNG/BMP/GIF/TIFF mevcut Image motoruna, DOCX/XLSX/PPTX/RTF Office motoruna yönlendirilir. Host ilgili motoru kaydetmiş olmalıdır.
- BOM ile açıkça tanımlanan UTF-8, UTF-16LE ve UTF-16BE metin Text motoruna yönlendirilir. Bozuk kodlama/kontrol karakterleri reddedilir; rastgele byte'lar TXT diye yorumlanmaz.
- Gömülü eski OLE belgeleri DOC/XLS/PPT ortak imzasını paylaşır; bu sürüm aileyi tahmin etmez ve `EMBEDDED_FORMAT_UNSUPPORTED` döndürür. Gelecekte kontrollü compound-file stream incelemesi eklenebilir.
- Gömülü içerik bulunmayan P7S için `SIGNED_CONTENT_MISSING` döner. İçerik DB'den/ağdan aranmaz. EdiTT adapter'ı asıl belge ilişkisini kendisi sağlamalıdır.
- CMS'ler iç içe açılabilir; varsayılan derinlik dört zarftır. Başarısız işlem kısmi çıktı kaydetmez.

Kaynak P7S ve asıl belge değişmez. Üretilen PDF yeni bir gösterim kopyasıdır; orijinal imzanın yeni PDF'de geçerli bir imza olarak taşındığı iddia edilmez. Bu kod imzayı kriptografik olarak doğrulamaz, sertifika zinciri/iptal/zaman damgası denetimi yapmaz ve doğrulanmışlık damgası basmaz. Decode, imza güvenilirliği doğrulaması değildir.

## Kayıt ve ayarlar

```csharp
services.AddImageConversion(configuration); // gereken motorlar
services.AddTextConversion(configuration);
services.AddOfficeConversion(configuration); // Office içeriği gerekiyorsa
services.AddDocumentConversion(configuration);
```

Mevcut parametresiz `AddDocumentConversion()` kullanımı korunur ve varsayılanları uygular.

```json
"CmsConversion": {
  "MaxInputBytes": 67108864,
  "MaxNestingDepth": 4
}
```

Kaynak boyutu kopyalamadan önce veya sınırlı okuma sırasında kontrol edilir; iç içerik de aynı byte sınırını aşamaz. `CONTAINER_LIMIT_EXCEEDED`, `SIGNED_CONTENT_MISSING`, `EMBEDDED_FORMAT_UNSUPPORTED`, `SOURCE_FILE_CORRUPTED` ve `CONVERSION_OUTPUT_INVALID` standart nonretryable sonuçlardır. Kullanıcıya iç exception ayrıntıları dönmez. İptal `OperationCanceledException` olarak yayılır.

## Tasarım

`CmsConversionProvider`, `IConversionProvider` uygular; `ConverterProviderAdapter` ve `PdfPassThroughProvider` üzerinden mevcut üretimi kullanır. Motor listesine kendini ekleyen recursive bir raw converter veya service locator yoktur. Ortak `BoundedContentReader` ile aynı giriş sınırı davranışı tekrar kullanılır. PDF hedefi mevcut display-copy sözleşmesidir; genel çok hedefli dönüşüm API'si değildir.

## Doğrulama

Sentetik, test sertifikasıyla üretilen CMS testleri PDF byte koruması, gerçek PNG/Text dönüşümü, OpenXML aile yönlendirmesi, ayrık/boş içerik, bozuk CMS/PDF, bilinmeyen içerik, derinlik/boyut ve iptali kapsar. OpenXML unit testi gerçek LibreOffice yerleşim doğruluğunu değil, motor seçimini doğrular. Kullanıcının beş P7S örneğinde gömülü içerik olmadığından beklenen sonuç asıl belgenin istenmesidir; dosyalar kaynak kontrolüne alınmaz.

Paket doğrulaması: net48 ve net10 tüketicileri 42'şer girdide 33'er PDF ve dokuzar beklenen ret üretti. Verilen beş P7S dosyası her iki hedefte de `SIGNED_CONTENT_MISSING` sonucunu verdi. Doğrudan ve iç içe CMS'den çıkan PDF byte'ları aynı kaldı. Bu doğrulama DB/File Access veya gerçek EdiTT hizmetine bağlanmadı.

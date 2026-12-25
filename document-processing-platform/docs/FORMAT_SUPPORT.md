# Dosya kapsamı, motor sözleşmesi ve paket dağıtımı

4 Aralık 2026 incelemesi. Yüklenebilir dosyalarla PDF'ye çevrilebilir dosyalar farklı listelerdir. Bir dosyanın depolanabilmesi, anlamlı bir PDF gösterim kopyası üretilebildiği anlamına gelmez. Aşağıdaki ek yetenekler, uygulanmadıkça destek listesine alınmaz.

## Yüklenebilir türlerin değerlendirmesi

| Türler | PDF gösterimi | Durum / sonraki iş |
| --- | --- | --- |
| bmp, jpg, jpeg, png, tiff, tif | Görsel başına PDF sayfası | Image motorunda var; yön, DPI, alfa, çok sayfalı TIFF ve limitler test edildi. |
| doc, docx, xls, xlsx, ppt | Kaynak baskı/slayt görünümü | Paketli LibreOffice motorunda var. Font ve belge özelliği uyumluluğu ayrıca ölçülmeli. PPTX/RTF desteği de mevcut. |
| pdf | Mevcut sayfaları koruma | Ayrıştırma doğrulamasından sonra byte olarak geçer; gereksiz yeniden kaydetme yok. |
| txt | Okunabilir metin sayfaları | Text motorunda var; CSV de mevcut. |
| gif | İlk görüntünün PDF gösterimi | Bu çalışma Image motoruna ekler; animasyon kareleri ayrı sayfa yapılmaz ve OCR eklenmez. |
| p7s | Gömülü belgeyi çıkarıp uygun motora verme | Bu çalışma CMS sağlayıcısını ekler. Ayrık imzada asıl belge gerekir. Bu işlem imza güvenilirliği doğrulaması değildir. |
| ods | Hesap tablosunun baskı görünümü | Mevcut Calc yoluna eklenebilecek en yakın format. MIME/container algılama, format kaydı ve baskı ayarı testleri gerekli; henüz açılmadı. |
| xml | Kaynak metin veya şemaya özel rapor | Evrensel sayfa görünümü yok. Kaynak gösterimi ile iş belgesi şablonu farklı gereksinimlerdir. |
| htm | HTML sayfa görünümü | Yerel/dış kaynak erişim politikası tamamlanmadan açılmamalı; mevcut sürüm reddeder. |
| msg | E-posta başlıkları, gövde ve ekler | Outlook gerektirmeyen MSGReader ile yapılabilir; HTML gövdeyi güvenli render etme ve ek politikası gerekir. |
| zip, rar | Arşiv içindeki uygun belgeler | Doğrudan tek PDF görünümü yok. Sıra, manifest, birleştirme, parola ve açılmış boyut/derinlik/sayı limitleri tasarlanmalı. |
| eyp | Üst yazı ve ekler | OPC ilişkileri ve EYP metadata'sıyla seçilir; ilk ZIP girdisini almak yeterli değildir. Şifreli paket ve imzalar ayrıca ele alınır. P7S dosyası tek başına EYP paketi sayılmaz. |
| pst | Posta kutusundan seçilen e-postalar | Klasör, tarih, mesaj ve ek seçimi gerektirir. Tek belge dönüştürücüsünden ayrı bir çıkarma akışıdır. |
| kml, kmz | Harita veya coğrafi rapor | Projeksiyon, görünüm alanı, stil ve taban harita politikası gerekir. KMZ, KML ve varlıkları içeren arşivdir. |
| mp3, wav | Döküm veya teknik rapor | Sesin özgün sayfa görünümü yok. Yerel konuşma modeliyle döküm yapılabilir; model/native dağıtımı, işlem bütçesi ve tanıma hataları ayrı işlerdir. |
| dwg | Teknik çizimin baskı görünümü | Ücretsiz managed adayların PDF export'u hâlâ eksik. Üretim doğruluğu vaat edilmeden örnek çizimlerle ayrı PoC gerekir. |
| imz, db, udf | İçeriğe göre belirlenir | Uzantı tek başına yeterli değil. UDF, UYAP belgesi ise o formatın örneği ve kuralları gerekir; DB için veritabanı türü/tablolar/rapor seçimi gerekir. |

Önerilen sonraki sıra: ODS; XML kaynak gösterimi; güvenli HTML; MSG; sınırlı ZIP/RAR; gerçek EYP. PST/harita/ses/DWG ve belirsiz uzantılar ayrı ihtiyaç ve örnek incelemesi gerektirir. Bu liste otomatik bir uygulama taahhüdü değildir.

## Çift yön ve farklı hedefler

`IConverterProvider.CanConvert(sourceType, targetType)` ve `ConverterRequest.TargetType` farklı yönleri ifade edebilir. Buna karşılık mevcut Image/Text/Office motorları yalnızca PDF hedefini kabul eder. `ConverterProviderAdapter`, `ConversionRequest`, PDF doğrulayıcı ve `display.pdf` artifact yolu da gösterim kopyası akışına özeldir.

Bu yüzden JPEG → PDF desteği PDF → JPEG veya PDF → DOCX desteği demek değildir. İleride hedef formatlı üst istek, hedefe uygun doğrulayıcı/artifact adı ve açık capability seçimi gerekir. Mevcut PDF sözleşmeleri varsayılan olarak korunarak eklenebilir. Rasterleştirme, düzenlenebilir Office içeriği çıkarma ve format export'u farklı işlemlerdir; ters yönde içerik kaybı olabilir. Bu çalışmada genel hedef API'si göçü yapılmaz.

## NuGet sabitliği ve yeni motor

NuGet paketinin bir sürümü sabit içeriktir. Yeni bir sürüm yayınlamak çalışan hizmeti değiştirmez. Aynı sürümün üstüne farklı byte'lar yazılmaz; yerel önbellekler aksi durumda eski/yeni DLL karışıklığı yaratır.

Yeni motor için gerekenler:

1. Motorun `IConverterProvider` veya kapsayıcı ise `IConversionProvider` sözleşmesine uyması.
2. Format algılama ve kaynak/hedef capability eşlemesinin eklenmesi.
3. Host'un motor paketini referanslaması ve DI kaydını yapması.
4. İlgili paket sürümlerinin restore edilmesi, host'un yeniden derlenmesi ve tam publish çıktısının dağıtılması.

Mevcut sistem çalışma anında feed tarayıp DLL indiren bir plugin loader değildir. Aynı paket ailesine eklenen kod için tüketici o paketin yeni sürümüne yükselir; ayrı motor paketi eklenirse yeni PackageReference gerekir. Mevcut motor paketlerinin hepsini yeniden indirmek zorunlu değildir; NuGet bağımlılıkları restore sırasında çözer. Ürün sürümü olarak birlikte yayımlanan managed paketlerin uyumlu sürümlerini dağıtmak ise operasyonu kolaylaştırır.

Native bağımlılıklar paketin runtime varlıklarıyla taşınır. Sadece motor DLL'sini kopyalamak yeterli değildir. Ağ üzerinden çalışma anında kurulum yapılmaz. Güncel değişiklikler preview.7 ile paketlenir; tüketilmiş preview.6 üzerine yazılmaz.

## Hata sözleşmesi ve gerçek sınırlar

Beklenen hatalar `ConverterOperationException` ile standart koda dönüşür. Orchestrator, kullanıcıya iç dosya yollarını/stack trace'i döndürmeden hata eşlemesi yapar; iptali hata sonucu gibi yutmaz. Kaynak/kapsayıcı/görsel limitleri, bozuk dosya, eksik ayrık içerik ve desteklenmeyen format ayrı sonuçlardır. Yeniden denenebilirlik hata kataloğundan gelir. Yeni motorun testleri doğrudan motor çağrısını ve orchestrator yolunu kapsamalıdır.

Yeni erken kaynak-byte sınırı Image ve CMS yollarında uygulanır. Office/Text için kapsamlı kaynak/sayfa/çıktı bütçeleri bu çalışmada standartlaştırılmadı; üretim sınırlarını bütün motorlar için tamamlamış saymıyoruz. `IConverterInputLimit` sonraki motorların da aynı okuma sınırını kullanmasına izin verir.

PDF kontrolü, dosyanın `%PDF-` ile başlamasının yanında gerçek ayrıştırmayı ve en az bir sayfayı kontrol eder. Bu, görsel eşitlik veya bütün PDF içerik akışlarının kusursuz olduğu garantisi değildir. Native codec'in devam eden çağrısı kesin bir süre sınırıyla kesilmez; proses izolasyonu ve üretim yük testi ayrıca gerekir. Bellek tükenmesi gibi her sistem arızasını güvenilir biçimde bir dönüşüm sonucuna çevirmek mümkün değildir.

## Güncel birincil kaynaklar

- [LibreOffice dönüşüm filtreleri](https://help.libreoffice.org/latest/en-US/text/shared/guide/convertfilters.html) ve [Office uyumluluk sınırları](https://help.libreoffice.org/latest/en-US/text/shared/guide/ms_import_export_limitations.html).
- [Microsoft CMS gömülü/ayrık içerik modeli](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.pkcs.signedcms.-ctor?view=windowsdesktop-10.0).
- [NuGet bağımlılık çözümleme](https://learn.microsoft.com/en-us/nuget/concepts/dependency-resolution).
- [MSGReader — MIT, Outlook gerektirmez](https://github.com/Sicos1977/MSGReader).
- [SharpCompress — managed arşiv okuma, MIT](https://github.com/adamhathcock/sharpcompress).
- [EYP teknik çıktıları](https://www.tccb.gov.tr/resmiyazisma/eyp/ciktilar/) ve [TÜBİTAK EYP güvenliği açıklaması](https://kamusm.bilgem.tubitak.gov.tr/dosyalar/makaleler/Elektronik-Yazisma-Projesi-Guvenligi.pdf).
- [XstReader — PST çıkarma, MS-PL](https://github.com/Dijji/XstReader).
- [Google KMZ yapısı](https://developers.google.com/kml/documentation/kmzarchives).
- [whisper.cpp — yerel konuşma modeli ve çalışma gereksinimleri](https://github.com/ggml-org/whisper.cpp).
- [ACadSharp.Pdf — beta export sınırlamaları](https://github.com/DomCR/ACadSharp.Pdf) ve [ACadSharp.Formats — devam eden PDF export çalışması](https://github.com/DomCR/ACadSharp.Formats).
- [UYAP UDF kullanım kılavuzu](https://vatandas.uyap.gov.tr/main/destek/uyap-kullanim-kilavuzu-ve-yasanan-problemler.pdf?v=1289).

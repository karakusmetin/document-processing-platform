# Belge görünümü doğruluğu

## Hedef ve kabul ölçütü

Ücretsiz, paketle taşınan Office motorunu kullanarak kaynak belgenin baskı görünümünü korumak. Çıktının PDF olarak açılması veya sayfa sayısının aynı olması, görünümün korunduğunu tek başına doğrulamaz. Excel için kaynağın baskı ayarları korunacak. Baskı ızgarası kapalıysa dönüştürme katmanı kendiliğinden ızgara eklemeyecek.

## 27 Kasım 2026 incelemesi

Kullanıcının verdiği 2.551.336 byte DOCX ve EdiTT'den indirilen PDF karşılaştırıldı. Özgün DOCX değiştirilmedi. Bilgisayardaki Word 16.0 ayrı bir otomasyon örneğiyle, salt okunur bir kopyadan yalnızca karşılaştırma referansı üretti. Word ürünün dönüştürme bağımlılığı değildir.

| Kontrol | Bulgu |
| --- | --- |
| Sayfa sayısı | Word ve mevcut LibreOffice çıktısı 13 sayfa |
| Son sayfa | Word'de 6. Ek Bilgiler ve 7. Versiyonlama var. Mevcut PDF'de 6. bölüm önceki sayfaya geçmiş. |
| Başlık konumu | Son sayfadaki Versiyonlama başlığı Word'de üstten 138,50 pt, LibreOffice'te 73,97 pt. Fark yaklaşık 22,8 mm. |
| Tablo stili | Son tablonun bazı başlık metinleri Word'de siyah, LibreOffice'te beyaz. |
| Yapı | Kaynakta 11 tablo var. Dördünde metne göre konumlandırılmış yüzen tablo özellikleri var. |
| Fontlar | PDF'de Calibri, Calibri Light, Arial, Segoe UI, Courier New ve Symbol aileleri kullanılıyor. Eksik font açıklaması bu örneğin tamamını açıklamıyor. |
| Ham çıktı | Aynı kayma yerel ham LibreOffice çıktısında da üretildi. |
| İndirilen PDF | PDFium producer bilgisi ve EdiTT damgası içeriyor. Renderer kıyası ham converter PDF'si üzerinden yapılmalı. |

Mevcut motor 26.2.5.2'dir. Floating-table-break, wrapped-table-break, sayfa başı/paragraf boşluğu ve eski satır aralığı ayarları tek tek denendi. Reformat çağrısıyla birlikte de bu örnekte son sayfa kayması düzelmedi. Bu ayarların başka belgelerin görünümünü değiştirebilmesi nedeniyle genel bir düzeltme olarak açılmaları için kanıt yoktur.

Kaynağın DOCX yapısında yüzen tablolar, koşullu tablo stili ve otomatik renkler bulunuyor. Ölçümler importer/layout uyumluluğu sorununu destekliyor. Tek bir ayar veya tek bir kaynak öğesinin tüm kaymanın nedeni olduğu henüz kanıtlanmış değildir.

26.8.3.1 ayrı bir yönetimsel MSI açılımında, özel kullanıcı profiliyle aynı UNO yükleme/export seçenekleri kullanılarak denendi. Mevcut NuGet runtime paketi değiştirilmedi. Bu sürüm de 13 sayfa üretti; Ek Bilgiler yine 12. sayfada, Versiyonlama başlığı 13. sayfada üstten 73,75 pt konumundaydı. Tablo başlığındaki siyah/beyaz renk farkı da görsel kontrolde devam etti. Dolayısıyla bu örnek için yalnızca motor sürümünü yükseltmek düzeltme değildir.

Ek Bilgiler paragrafında `w:lastRenderedPageBreak` bulunuyor. Bu, belgenin son kaydedilişindeki hesaplanmış sayfa sonunu belirtir; doğrudan eklenmiş zorunlu sayfa sonu değildir. Bütün bu işaretleri zorunlu sayfa sonuna çevirmek genel düzeltme olarak uygulanmamalı. [Open XML tanımı](https://learn.microsoft.com/en-us/dotnet/api/documentformat.openxml.wordprocessing.lastrenderedpagebreak).

## Kök neden deneyi: yüzen tablonun sayfa akışı

İnceleme devamında son sayfa geçişini etkileyen özellik ayrıştırıldı. Kaynak tabloların yüzen özelliğini kaldırmak kabul edilebilir çözüm olmadı: Word'ün değiştirilmiş belgeyi yerleştirmesi de değişti. Bunun yerine ithal edilmiş tablonun metin alanı içinde kalması denendi.

12. sayfaya devam eden tablonun ilk satırı Word referansında yaklaşık 71,6 pt aşağıda başlarken mevcut LibreOffice çıktısında 0 pt'de başlıyordu. Tabloyu içeren `Frame2` için `IsFollowingTextFlow=True` yapılınca bu başlangıç yaklaşık 71,1 pt oldu. Ek Bilgiler 13. sayfaya döndü. Diğer tablo frame'lerini değiştirmeden de bu sonuç elde edildi. Bu deney, söz konusu sayfa geçişinde frame'in metin alanı sınırını izlememesinin nedensel etkisini gösterir; bütün görünüm farklarının tek nedeni olduğunu göstermez.

| Ölçüm | Word referansı | Mevcut çıktı | Deneysel kural |
| --- | --- | --- | --- |
| Ek Bilgiler sayfası | 13 | 12 | 13 |
| Versiyonlama üst konumu | 138,50 pt | 73,97 pt | 138,77 pt |
| Başlığın referansa göre sapması | — | 22,77 mm | 0,094 mm |
| Sayfa sayısı | 13 | 13 | 13 |

[LibreOffice TextFrame API](https://api.libreoffice.org/docs/idl/ref/servicecom_1_1sun_1_1star_1_1text_1_1TextFrame.html), bu özelliğin frame'i anchor'ının metin alanında tuttuğunu açıklar. [26.2.5.2 importer kodu](https://github.com/LibreOffice/core/blob/libreoffice-26.2.5.2/sw/source/writerfilter/dmapper/DomainMapperTableHandler.cxx#L1582) nested/header/footer durumlarında bu özelliği atar; body floating table için aynı atama yapılmaz. Bu kaynak okuması ve yukarıdaki karşılaştırma birlikte değerlendirildi.

İlk genelleştirme adayı `artifacts/body_table_flow_candidate.py` içinde denendi. Gövde metnine bağlı, sayfalara bölünebilen, paragrafına göre negatif olmayan konumda bulunan ve yalnızca tablo içeren frame'leri seçer. Sayfaya veya kenar boşluğuna göre sabit konumlandırma, negatif ofset ve tablo dışı metin kutuları bu kuralın dışında kalır. Dosya adına, doküman ID'sine, tablo numarasına veya sabit bir düzeltme mesafesine dayanmaz. Aşağıdaki preview.5 sürümünde aynı dar kural, tek tablo koşuluyla ana embedded bridge'e aktarıldı.

Altı sentetik kontrol belgesinde (paragrafa bağlı bölünen tablo, kısa tablo, sayfaya bağlı konum, kenar boşluğuna bağlı konum, negatif konum, normal tablo) kural öncesi/sonrası çıkarılan kelime koordinatları aynı kaldı. Bu kontrollerin hiçbiri müşteri belgesindeki hatayı üretmedi; pozitif örnek hâlâ müşterinin özel belgesidir. Dolayısıyla bu altı kontrol geniş bir regresyon corpus'unun yerine geçmez. Üretime alınmadan önce paylaşılabilir küçük bir pozitif örnek ve daha geniş corpus gerekir.

### Devam eden farklar ve ölçüm sınırı

Deneysel çıktıdaki son sayfa görsel olarak kontrol edildi. Tablo başlığındaki siyah/beyaz farkı ve 12. sayfadaki Hata Yönetimi numaralandırma eksikliği sürüyor. Kelime eşleme ölçümünde 12. sayfanın aynı sayfadaki eşleşen kelimeleri için ortanca konum sapması yaklaşık 79 pt'den 8 pt'ye düştü; 5. sayfada yaklaşık 25,5 pt sapma değişmedi. Bunlar ayrıca araştırılmalıdır.

Karşılaştırma aracının referansla eşleştirdiği kelimelerde yanlış sayfaya atananların sayısı 8'den 0'a indi. Bu, bütün metnin eşleştiği anlamına gelmez. PDF metin çıkarımı farklı boşluk ve parça bölmeleri üretebilir. Bu sayılar içerik kaybı veya toplam doğruluk yüzdesi olarak sunulmamalıdır. Sayfa ataması, konum, satır kırılımı, stiller ve görseller ayrı doğrulanmalıdır. Şu anda yüzde 99 veya yüzde 100 genel doğruluk iddiasını destekleyecek corpus yoktur.

Sonraki adımlar: küçük pozitif yeniden üretim örneği; frame seçiminin sınırları için daha geniş corpus; koşullu tablo rengi/otomatik renk ve numaralandırmanın ayrı kök neden incelemeleri. Excel kaynağının baskı ayarları bu çalışmadan etkilenmez.

## Test sürümü: 0.1.0-preview.5

Kullanıcının entegrasyon isteği üzerine düzeltme `LibreOfficeBridge.py` içindeki `preserve_body_table_flow` fonksiyonuna taşındı. Yalnızca DOCX + Writer PDF export'tan önce çalışır; salt okunur yükleme ve hata/close/reset protokolü korunur. Netstandard2.0 ve net10.0 Office DLL'lerinin kaynaklarına gömülüdür. EdiTT'nin kullandığı kalıcı UNO modu gereklidir. Ayrı CLI moduna uygulanmaz.

İkinci düzeltme, `.doc/.xls/.ppt` uzantısıyla saklanan gerçek DOCX/XLSX/PPTX içeriğinin paket içi parça ve exact MIME doğrulamasından sonra aynı ailede canonical türe yönlendirilmesidir. Farklı belge ailesi veya makrolu/genel ZIP içerikleri serbest bırakılmadı. Gerçek örnek `.doc`, Word OOXML paketidir; önceki sürümde reddedilirken yeni sürümde 2 sayfa üretir.

Yönetilen 10 paket preview.5 olarak `artifacts/packages` altında üretildi. Değişmeyen native LibreOffice paketi preview.2'de kaldı. Preview.3/preview.4 yerel hazırlık sürümleridir, testte kullanılacak son sürüm preview.5'tir. EdiTT Worker ve NuGet tüketim örneğinin managed PackageReference'ları preview.5'e güncellendi.

### Doğrulama

- Bridge testleri: 8 test başarılı. Düzeltme eklenmeden önce pozitif test başarısız oldu. Kapsam dışında kalan konumlar/içerik, DOCX harici formatlar, yanlış export filtresi, büyük harf uzantı ve native hata protokolü kontrol edildi.
- Ana .NET unit testleri: 85/85 başarılı. Eski uzantılı OOXML için üç pozitif test önce başarısız oldu. Aile uyuşmazlığı, bozuk ZIP ve HTML reddi korunuyor.
- EdiTT mevcut Worker testleri: 11/11 başarılı. Debug ve Release net48 build'leri başarılı; her iki Office DLL'inin ProductVersion'ı preview.5 ve embedded bridge'i kontrol edildi. Eski EdiTT bağımlılıklarının tam Release build'inde mevcut derleyici/mimari uyarıları var; bastırılmadı. Son worker incremental build'leri başarıyla tamamlandı.
- NuGet örneği net48/net10 olarak başarıyla derlendi. Gerçek paketle gelen kod ve mevcut preview.2 runtime kullanılarak DOCX üretildi. Net48 test turunda kaynakların SHA256 değerleri değişmedi.
- Gerçek EdiTT Release EXE'sinin `/test` modu DB, dosya sunucusu ve dış collector çağırmadan çalıştırıldı. Sadece build çıktısındaki geçici test ayarlarıyla telemetry kapatıldı; özgün build config'i finally ile byte olarak geri yüklendi.
- Bu yerel EdiTT testinde motor başlangıcı 6,56 saniye, belge dönüşümü 6,29 saniye, metadata okuma 0,28 saniyeydi. Bunlar yerel tek örnek ölçümüdür; sunucu için hız garantisi değildir.

| Yerel örnek | Sonuç |
| --- | --- |
| Büyük DOCX | 258 sayfa PDF |
| XLSX | 3 sayfa PDF, kaynak baskı ayarları korunarak |
| RTF | 2 sayfa PDF |
| `.doc` adlı gerçek DOCX | 2 sayfa PDF |
| EdiTT ODD DOCX | 13 sayfa PDF, Ek Bilgiler 13. sayfada; başlık sapması 0,267 pt / 0,094 mm |
| `.docx` adlı gerçek PDF ve normal PDF | Byte olarak değişmeden PDF geçişi |
| ZIP, iki EYP, P7S, TIFF, HTML | Desteklenmeyen format olarak reddedildi |
| 0 byte DOCX | Reddedildi |

Toplam 14 girdide 5 dönüşüm ve 2 PDF geçişi başarılı; 7 girdi beklenen biçimde reddedildi. Batch programının nonzero exit kodu bu beklenen retleri kapsar. Önceden başarılı olan altı çıktı için preview.3/preview.5 sayfa sayısı ve normalize metni aynı bulundu. Bu karşılaştırma Word ile görsel eşitlik veya resimlerin tümünün doğruluğu iddiası değildir. Başlık konumu ayrıca paket çıktısında ölçüldü; 12–13. sayfalar render edilerek kontrol edildi.

HTML, yeni dış kaynak politikasını tamamlamadan açılmadı. Kaynak incelemesinde yalnızca NO_UPDATE'nin HTML image/CSS yüklemelerini her yolda durdurmadığı görüldü. Eksik bir URL filtresi eklemek yerine mevcut reddetme davranışı korundu. Bu sürüm HTML desteği veya dış kaynakların eksiksiz yerelleştirilmesini vaat etmez.

### Dağıtım

`artifacts/deploy/EdiTT-Worker-preview.5-net48-update.zip`, mevcut çalışan preview.2 native/Nova kurulumuna yönelik 8 EXE/DLL içeren yaklaşık 95 KiB güncellemedir. İçinde config, native runtime veya müşteri belgeleri bulunmaz. Hizmet durdurulup mevcut dosyalar yedeklendikten sonra birlikte kopyalanır; sunucu config'i ve runtimes klasörü korunur. İlk kurulum için tam build çıktısı gerekir.

Okunabilir yerel PDF kopyaları ve ölçümler `artifacts/fidelity/2026-11-27-editt-odd/release-preview5` altındadır. Bunlar özel test çıktılarıdır; kaynak kontrolüne eklenmedi. Test DB kuyruğuyla uçtan uca çalışma ve gerçek Grafana görünürlüğü bu sürüm doğrulamasında çalıştırılmadı. Koşullu renk, numaralandırma ve kalan boşluk farkları devam eden kalite işleridir.

## Süre ölçümü

Sunucu logunda motor başlangıcı 6,17 saniye, kaynak okuma 0,22 saniye, Office dönüşümü 7,37 saniye, PDF metadata okuma 0,24 saniye, kayıt 0,42 saniye ve toplam doküman işlemi 8,29 saniyeydi. Motor başlangıcı doküman süresinden ayrı tutulmalıdır.

Yerel aynı oturum denemesinde ilk yükleme ve export toplamı yaklaşık 6,84 saniyeydi. Sonraki aynı dosya yükleme/export denemeleri yaklaşık 2,05–2,2 saniye düzeyindeydi. Bunlar aynı dosyanın tekrarlarıdır. Farklı dosyalar ve sunucu donanımı için performans garantisi değildir. Görünümü azaltan rasterleştirme, zorunlu tek sayfaya sıkıştırma veya içerik azaltma hız düzeltmesi sayılmaz.

Aday 26.8.3.1 oturumunda ilk yükleme/export 3,58 saniye, aynı belgenin iki tekrarında 2,11 ve 2,46 saniye ölçüldü. Profil, işletim sistemi önbelleği ve deneme sırası kontrol edilmiş bir benchmark olmadığından bu sonuçlardan sürümler arasında kesin hız üstünlüğü çıkarılamaz.

## Ana projede uygulama sırası

1. Referans corpus ve ölçüm kuralları. Özgün belgenin editöründen alınmış sabit referans PDF, ham converter PDF'si ve son gösterim PDF'si ayrı tutulmalı. Sayfa sayısı, kelimelerin sayfa ataması, satır kırılımları, tablo çizgileri, metin konumu ve görsel kırpılması birlikte kontrol edilmeli. Görsel fark yalnızca beyaz sayfa piksel yüzdesiyle değerlendirilmemeli.
2. Motor sürümü. Yeni runtime ayrı dizinde ve doğrulanmış checksum ile karşılaştırılmalı. Bu örnek düzelmeden ve DOCX/DOC/RTF/XLSX corpus'unda gerileme kontrolü yapılmadan NuGet runtime sürümü değiştirilmemeli.
3. Font teşhisi. Kullanılan fontlar tema/stil mirasıyla çözülmeli. FontTable'daki kullanılmayan bir font nedeniyle hata verilmemeli. Hizmet hesabının ve LibreOffice'in gerçekten görebildiği fontlarla karşılaştırılmalı. Eksik font ve ikame bilgisi raporlanmalı. Font ikamesi görünüm eşitliğinin kanıtı değildir.
4. Export davranışı. Kaynağın sayfa ölçüsü, yönü, kenar boşlukları ve Excel baskı alanı/ölçek/tekrar başlıkları korunmalı. Yalnızca kanıtlanmış uyumluluk düzeltmeleri engine adapter içinde uygulanmalı. Genel font değiştirme, tüm yüzen tabloları düzleştirme veya tablo satır yüksekliğini yeniden hesaplama gibi işlemler varsayılan davranışa eklenmemeli.
5. Süre ayrımı. Başlangıç, yükleme, layout/export, metadata ve storage süreleri ayrı ölçülmeli. Mevcut kalıcı motor korunmalı. Farklı belgelerle soğuk/sıcak p50/p95 ölçülmeli. Motor havuzu ancak kuyruk kapasitesi gerektiriyorsa ele alınmalı, tek belgenin gecikmesini otomatik azaltacağı varsayılmamalı.

## Sınırlar

Bu inceleme tüm belge türleri için sıfır kayma garantisi vermez. Aynı motor sürümü ve font kümesi tekrar edilebilirlik için gereklidir, fakat farklı layout motorlarının her DOCX'i aynı şekilde yorumladığını kanıtlamaz. Kalite eşiği, kapsamı bilinen corpus üzerinde ölçülerek tanımlanmalıdır. Her işletim sistemi/runtime/font kombinasyonu ayrıca doğrulanmalıdır.

İnceleme görselleri, JSON ölçümleri ve referanslar Git dışındaki artifacts/fidelity/2026-11-27-editt-odd dizinindedir. Kaynak müşteri belgesi ve karşılaştırma PDF'leri test deposuna veya dış hata takip sistemine gönderilmemiştir.

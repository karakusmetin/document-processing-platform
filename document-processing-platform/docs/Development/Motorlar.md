# PDF motorları ve çıktı davranışı

[Format kapsamı](../FORMAT_SUPPORT.md) gelecekte değerlendirilebilecek türleri de içerir. Aşağıdaki tablo mevcut akışta hangi kodun inceleneceğini gösterir. Bir host yalnızca kaydettiği motorları kullanabilir.

| Girdi | Uygulama | Kontrol örneği |
| --- | --- | --- |
| PDF | PdfPassThroughProvider | Bozuk çıktı başarısız olmalı. Geçişte de ortak doğrulama çalışır. |
| DOC, DOCX, RTF, XLS, XLSX, PPT, PPTX | OfficeConverter | Aynı makinede font, sayfa sonu ve baskı alanını karşılaştırın. |
| TXT, CSV | TextConverter | Türkçe karakter, boş satır, tırnak içindeki ayraç ve uzun satır deneyin. |
| JPEG, JPG, PNG, BMP, GIF, TIFF, TIF | ImageConverter | Yön, şeffaflık, kare ve sayfa sayısını inceleyin. |
| P7S | CmsConversionProvider | Gömülü içerik ile ayrık imzayı ayrı deneyin. |
| HTML | HtmlConverter | UTF-8 Türkçe metin, gömülü CSS ve engellenen dış kaynak deneyin. |

## Office

[Office projesinde](../../src/Converters/DocumentProcessing.Converters.Office/) CLI yolu ile kalıcı UNO yolunu ayrı sınayın. LibreOfficeOptions içindeki UsePersistentProcess kapalıysa havuz ayarlarını değiştirerek performans sonucu beklemeyin. Kalıcı yolda LibreOfficeSessionPool oturumları, LibreOfficeSession tek oturumu yönetir. DOCX yüzen tablo düzeltmesi UNO yoluna özgüdür. [Görünüm kontrollerini](../FIDELITY.md) uygulayın.

Sınıf varsayılanları MinSessions ve MaxSessions için 1, IdleTimeoutMinutes için 10, StartupTimeoutSeconds için 90, TimeoutSeconds için 60. Host yapılandırması bunları değiştirebilir. API örneğinde dönüşüm süresi 180 saniyedir. Önce etkin yapılandırmayı kaydedin. Aynı belge grubunu soğuk ve sıcak oturumda çalıştırın. Ardından kapasitenin bir üstünde eşzamanlı istek gönderin. Bekleme süresi, bellek, hatalı sonuç, ayrı profiller ve kapanışta kalan süreçleri inceleyin. İş paralelliğini oturum sayısından bağımsız ölçün.

## Metin, görsel ve imzalı içerik

Metinde karakter bozulursa önce TextDecoder çıktısına, sonra InstalledFontResolver ve PdfFontSetup seçimlerine bakın. CSV sütunları kayıyorsa CsvParser sonucunu CsvPdfRenderer öncesinde kontrol edin. Yerleşim değişikliklerini TextPdfRenderer ve PdfLayout üzerinden izleyin.

Görsellerde ImageFrameReader ile çözümleme ve ImagePdfWriter ile sayfa oluşturmayı ayrı sınayın. Küçük sıkıştırılmış bir dosya bellekte çok büyüyebilir. [Görsel limitlerini](../IMAGE_CONVERSION.md) değiştirirken çok kareli dosyaları dahil edin. [CMS akışında](../CMS_CONVERSION.md) iç içe paket sınırını ve iç belgenin motorunu kontrol edin. PDF üretimi imza güvenilirliğini kanıtlamaz.

## HTML

[HtmlConverter](../../src/Converters/DocumentProcessing.Converters.Html/HtmlConverter.cs) UTF-8 okur. JavaScript kapalıdır. Sayfanın ana isteği içerikten yanıtlanır, diğer ağ istekleri iptal edilir. CSS'i sayfaya, font ve görselleri data URL olarak gömün. A4, arka plan baskısı ve CSS sayfa boyutu tercihi kullanılır. Dış logo gelmiyorsa erişim kısıtını gevşetmeden gömülü örnekle karşılaştırın.

Windows x64 yayınında uygulama kökünden runtimes/chromium/win-x64/chrome-headless-shell.exe ve Playwright sürücüsünü kontrol edin. Eksik çalıştırılabilir dosya RuntimeNotFound üretir. Motor 60 saniyelik iptal süresi tanımlar. Playwright değiştiğinde bootstrap, csproj, kopyalama hedefi ve paket kontrolündeki revizyonu birlikte doğrulayın.

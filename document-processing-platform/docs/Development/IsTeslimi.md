# Worker ve iş teslimi

[Worker başlangıcı](../../src/DocumentProcessing.Worker/Program.cs) Worker:Mode ayarını okur. Değer verilmezse RabbitMq seçilir. Local tek makinede deneme yoludur. Polling ayrı bir kütüphanedir. Worker:Mode için Polling değeri geçersizdir.

## RabbitMQ

1. Sample.Publisher üzerinden ConversionRequested gönderin. Mesaj sürümü, kimlikler ve kaynak alias'ı ile Worker yapılandırmasını karşılaştırın.
2. AddRabbitMqMessaging bağlantı altyapısını, AddRabbitMqTopologyInitialization topoloji kurulumunu, AddConversionMessaging uygulama kayıtlarını bağlar. Kuyruk adını değiştirirken yayın rotası, binding ve tüketiciyi birlikte kontrol edin.
3. ConversionRequestMessageHandler mesajı denetler ve orkestrasyonu çağırır. Geçersiz zarfın dead-letter yolunu geçerli bir işin dönüşüm hatasından ayrı sınayın.
4. Başarıda ConversionCompleted yayını tamamlandıktan sonra Acknowledge döner. Tekrar hakkı olan geçici hatada zamanlama tamamlandıktan sonra mevcut teslimat onaylanır. Kalıcı hata veya tükenen denemede ConversionFailed ve DeadLetter yolunu kontrol edin.

Çıktı yazılıp olay yayını başarısız olursa aynı iş tekrar gelebilir. İş kimliğini, çıktı kaydını ve olay teslimini birlikte kontrol edin. Yeniden gönderme öncesinde mevcut sonucu bulun. Testte yayıncı hatası oluşturup erken onay verilmediğini gösterin. Mesaj gövdesini ve belgeyi tanı günlüğüne eklemeyin.

## Local

LocalConversion:WorkspaceRoot mutlak yol olmalıdır. Worker local alias'ını input, çıktıları output, Office çalışma alanını office altına bağlar. Konsol günlüklerini stderr üzerinden okuyun. [İlk çalıştırma](../FIRST_RUN.md) ile LocalConversionWorkerTests senaryolarını karşılaştırın. Linux ortamında appsettings.Linux.json ayrıca yüklenir. Windows x64 paketlerinin kullanılabilirliğini Linux için varsaymayın.

## Polling

IConversionJobStore uygun işi atomik biçimde alır. İş yoksa null döner. Kilit süresi dolduğunda geri kazanım ve tekrar deneme kararı adaptöre aittir. Aynı işin kimliği denemeler arasında sabit kalır.

İki çalışanlı testte A işi alsın, süresi dolsun, B aynı işi yeniden alsın. A geç tamamlarsa B'nin sonucunu ezmemeli. Her sahiplik için çıktıyı ayrı hazırlayın ve SaveResultAsync sırasında sahipliğin hâlâ geçerli olduğunu kontrol edin. Bu garantiyi gerçek veri deposunun eşzamanlılık testiyle gösterin. Örnek klasör uygulaması üretim veritabanındaki kilit davranışını kanıtlamaz.

# Bir dönüşümün yaşam döngüsü

Örnek olarak bir DOCX yüklemesini izleyin. API dosyayı geçici alana alır. Worker tarafında ise istek mevcut dosyayı işaret edebilir. İki giriş de [ConversionOrchestrator](../../src/DocumentProcessing.Conversion/Services/ConversionOrchestrator.cs) üzerinden ilerler.

| Aşama | Sorumlu | Değişiklikte korunacak davranış |
| --- | --- | --- |
| İstek | ConversionRequestValidator | Geçersiz istekte kaynağı açmadan sonuç dönün. |
| Okuma | IDocumentSource, AliasFileReferenceResolver | Depolama kökünü sunucu seçer. Yetkili dizin dışına çıkışı engelleyin. |
| Tanıma | BasicFileFormatDetector | Beyan edilen tür ile içeriği birlikte değerlendirin. Akışı sonraki okuyucu için kullanılabilir bırakın. |
| Seçim | ConversionProviderResolver | Kaynak formatı ve profil için ilk uygun sağlayıcı seçilir. Kayıt sırası sonucu etkiler. |
| Üretim | IConversionProvider | Motorun ürettiği akışın ömrünü dönüşüm boyunca koruyun. |
| Kontrol | PdfConversionOutputValidator | Geçersiz çıktıyı kalıcı alana göndermeyin. |
| Kayıt | IArtifactStore, LocalArtifactStore | Kaydetme tamamlandıktan sonra başarı bildirin. |
| Hata | ConversionFailureMapper | Aşama, hata kodu ve tekrar denenebilirlik bilgisini koruyun. |

## Sınıfı hangi projeye eklemeli?

- Contracts dışarı taşınan mesajları ve motor isteklerini tanımlar. Enum değerleri ve serileştirilen alanlar eski tüketicileri etkiler.
- Core ortak modelleri, arayüzleri, hata kataloğunu ve motor tabanını taşır. Buraya tarayıcı veya Office bağımlılığı eklemeyin.
- Conversion akışı yönetir. [Servis kayıtları](../../src/DocumentProcessing.Conversion/DependencyInjection/ServiceCollectionExtensions.cs) PDF geçişini, motor adaptörünü ve CMS sağlayıcısını bir araya getirir. Singleton servislerde istek verisini alanlarda tutmayın.
- Converters altındaki projeler biçime özgü işi yapar. Infrastructure.ProcessExecution dış süreç çalıştırma kodunu içerir. Storage dosya yolları ve çıktı alanıyla ilgilenir.
- Client, Polling, Api ve Worker farklı çağırma modelleri sunar. Yeni bir taşıma yöntemi eklendiğinde aynı doğrulama ve hata eşlemesini yeniden kullanın.

## Hata ayırma örneği

DOCX üretilmiyorsa önce aynı girişten küçük bir PDF geçirin. İkisi de okumada duruyorsa alias ve servis hesabını kontrol edin. Yalnızca DOCX tanıma aşamasında duruyorsa içeriğin gerçekten Office paketi olduğunu sınayın. Motor seçildikten sonra duruyorsa runtime yolunu ve oturum günlüklerini inceleyin. Çıktı doğrulandıktan sonra hata alıyorsanız hedef dizin yazma iznini inceleyin. Denemelerde aynı anda tek koşulu değiştirin.

# Değişikliğe göre doğrulama

Çözüm dizininden başlayın. Restore başarısız olursa önce ilk hatayı çözün. Önceki derlemenin test sonucu yeni kod için kanıt oluşturmaz.

```powershell
dotnet restore DocumentProcessing.sln
dotnet build DocumentProcessing.sln -c Release --no-restore
dotnet test tests/DocumentProcessing.UnitTests -c Release --filter "FullyQualifiedName~BasicFileFormatDetectorTests|FullyQualifiedName~TextConverterTests"
dotnet test tests/DocumentProcessing.Api.Tests -c Release
```

Filtredeki sınıfları aşağıdaki kapsama göre değiştirin. Test sayısı sıfırsa sınıf adını ve test projesini kontrol edin.

| Değişiklik | Odak testleri | Ek kontrol |
| --- | --- | --- |
| Depolama, PDF | AliasFileReferenceResolverTests, PdfOutputValidationTests, PdfMetadataReaderTests | Yetkisiz yol, bozuk PDF, sayfa boyutu |
| Office | LibreOfficeSessionPoolTests, OfficeOrchestratorTests | Gerçek runtime ile iptal, ikinci iş, kapanış |
| Görsel | ImageFormatDetectionTests, ImageInputLimitTests, ImagePipelineTests, ImageConverterTests | Çok sayfa, yanlış uzantı, piksel sınırı |
| CMS | CmsConversionTests | Gömülü içerik, ayrık imza, derinlik sınırı |
| API | DocumentConversionServiceTests | [HTTP deneyi](Girisler.md) ve ProblemDetails |
| İşleme | LocalConversionWorkerTests, PollingConversionServiceTests, ConversionRequestMessageHandlerTests | Tekrar, geç sonuç, iptal |
| RabbitMQ | RabbitMqTopologyNameBuilderTests, ConfiguredRetryDelayProviderTests | Gerçek broker ile yayın ve teslim |
| HTML | [HTML deneyi](Motorlar.md) | Temiz Windows x64 yayınında çevrimdışı açılış ve eksik runtime |

## Entegrasyon ve yayın

Docker çalışırken RabbitMqContainerSmokeTests, RabbitMqPublishConsumeTests ve RabbitMqReliabilityTests için entegrasyon projesini çalıştırın. Ardından çözümün tamamını sınayın.

```powershell
dotnet test tests/DocumentProcessing.IntegrationTests -c Release
dotnet test DocumentProcessing.sln -c Release
```

Atlanan testleri ayrıca bildirin. Paket değişikliğinde [temiz tüketici deneyi](../../NUGET-PAKETLEME.txt) yapın. net48 ve net10.0 tüketicilerini ayrı derleyin. PDF karşılaştırmasında sayfa sayısı, taşma, yazı tipi ve karakterleri kontrol edin. Farklı üretim zamanları dosya baytlarını değiştirebilir.

Belge değişikliğinde göreli bağlantıları, örnek komutların çalışma dizinini, sürümleri ve git diff --check sonucunu doğrulayın. Yeni dosyaları git status ile ayrıca kontrol edin.

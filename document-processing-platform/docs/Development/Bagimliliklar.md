# Bağımlılık değişikliği ve sürüm kararı

## NU1903 neden paketleme sırasında ortaya çıktı?

Conversion projesi Microsoft.Extensions.Hosting kullanıyor. netstandard2.0 hedefinde Configuration.Json ve bazı günlük sağlayıcıları System.Text.Json getiriyor. Merkezi sürüm tablosundaki bir PackageVersion, doğrudan referans verilmeyen her geçişli bağımlılığın sürümünü tek başına belirlemez.

İlk grafikte Hosting 10.0.0 ile System.Text.Json 10.0.0 çözümlendi. 10.0.10 denemesinde de denetim başarısız oldu. [İlk bildirim](https://github.com/advisories/GHSA-jhxf-6qff-p2jg) ve [ikinci bildirim](https://github.com/advisories/GHSA-mr7c-36pq-2g89) için kullanılan düzeltme Microsoft.Extensions ailesi ile System.Text.Json değerlerini 10.0.16 düzeyinde eşleştirmek oldu. Bu tarihsel bir karardır. Sonraki güncellemelerde etkin grafiği yeniden kontrol edin.

## Tekrarlandığında

```powershell
$project = 'src/DocumentProcessing.Conversion/DocumentProcessing.Conversion.csproj'
dotnet restore $project -p:NuGetAuditMode=all
dotnet nuget why $project System.Text.Json --framework netstandard2.0
dotnet list $project package --include-transitive --vulnerable
```

1. İlk uyarının paketini, hedefini ve bildirimini kaydedin. Doğrudan başvuru ile geçişli bağımlılığı ayırın.
2. [Merkezi tabloyu](../../Directory.Packages.props) ve doğrudan referansları karşılaştırın. Üst bağımlılığın uyumlu bakım sürümünü seçin. Yeni sürümün aynı uyarıyı vermediğini gerçek restore ile doğrulayın.
3. Çıktıdaki nuspec bağımlılıkları değişen projelere yeni sürüm verin. Tüketici örneği merkezi sürüm yönetimi dışında kaldığı için ayrıca kontrol edin. LibreOffice dağıtımı bağımsız sürümlenir.
4. [Temiz paket testini](PaketDogrulama.md), birim ve API testlerini çalıştırın. Hedef runtime'ın makinedeki bakım sürümünü ayrıca değerlendirin. Paket denetimi işletim sistemini veya yüklü .NET çalışma zamanını güncellemez.

## Yayın kaydı

PR açıklamasında eski ve yeni bağımlılık zincirini, test edilen hedefleri ve çıktı klasörünü belirtin. Dağıtımdan önce sürümlerin hedef kaynakta kullanılmadığını doğrulayın. Geri dönüşte birlikte denenmiş paket setini kullanın. Bilinen bir güvenlik uyarısını geri getiren sürümü otomatik geri dönüş hedefi yapmayın.

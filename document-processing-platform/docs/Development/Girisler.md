# HTTP, web ve doğrudan kullanım

## API ile ilk istek

[Program.cs](../../src/DocumentProcessing.Api/Program.cs) kayıtlarını ve [uç noktayı](../../src/DocumentProcessing.Api/Endpoints/ConversionEndpoints.cs) birlikte okuyun. İlk terminalde çözüm dizininden başlatın.

```powershell
dotnet run --project src/DocumentProcessing.Api --no-launch-profile -- --urls http://localhost:5080
```

İkinci terminalde aynı dizinden deneyin. PowerShell 7 için örnek aşağıdadır.

```powershell
New-Item -ItemType Directory -Force artifacts/api-check | Out-Null
Set-Content artifacts/api-check/ornek.txt 'İstanbul, çığ, ölçü' -Encoding utf8
$url = 'http://localhost:5080/api/conversions/pdf'
curl.exe --fail-with-body -D artifacts/api-check/headers.txt -F "file=@artifacts/api-check/ornek.txt" $url -o artifacts/api-check/sonuc.pdf
Get-Content artifacts/api-check/headers.txt
```

200 ve application/pdf gördükten sonra çıktıyı açın. Hata gövdesi de aynı dosyaya yazılabilir. Uzantı tek başına başarı kanıtı sağlamaz. Boş dosya deneyinde 400 ve EMPTY_FILE bekleyin.

[API ayarlarında](../../src/DocumentProcessing.Api/appsettings.json) ConversionApi bölümü 26.214.400 bayt (25 MiB), upload alias'ı, display-copy profili ve App_Data kökü tanımlar. Sunucu veya proxy daha erken reddederse uygulamanın ProblemDetails yanıtı gelmeyebilir.

| HTTP | İnceleme |
| --- | --- |
| 400 | Form alanı file mı, içerik boş mu, istek geçerli mi? |
| 413 | Yükleme, görsel veya kapsayıcı limitlerinden hangisi aşıldı? |
| 415 | Dış veya gömülü tür destekleniyor mu? |
| 422 | İçerik bozuk mu, ayrık imzanın asıl belgesi eksik mi? Diğer kalıcı hatalarda errorCode alanını okuyun. |
| 503 | Geçici hata. Yeniden göndermeden önce yan etkiyi ve işlem durumunu kontrol edin. |
| 500 | Beklenmeyen hata. Sunucu günlüğünde aynı zaman aralığını inceleyin. |

## Angular

Git kökündeki web/document-processing-web dizininde npm ci ve ardından npm start çalıştırın. proxy.conf.json /api çağrılarını localhost:5080 adresine yollar. API portu değişirse hedefi karşılaştırın. Önce doğrudan HTTP örneğini deneyin. Ardından aynı dosyada tarayıcının ağ sekmesinden form alanını, yanıt türünü ve indirilen adı karşılaştırın. Web dizini ayrı taşınırsa göreli yolu yeni depo düzenine uyarlayın.

## Kütüphane

Uygulama kendi dosya alanını yönetiyorsa [NuGet rehberindeki](../NUGET.md) servis kayıtlarını kullanın. Host ömrü boyunca servisleri yeniden kullanın. Tek belge için Sample.Console, kayıt üzerinden çalışma için Sample.Polling, paket bağımlılıklarını sınamak için Sample.NuGet örneğini seçin. API'nin yükleme limiti doğrudan çağrılarda otomatik uygulanmaz. Girdi sınırını çağıran uygulamada da belirleyin.

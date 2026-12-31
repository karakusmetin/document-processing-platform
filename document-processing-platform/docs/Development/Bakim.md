# Belgeler ne zaman güncellenir?

Değişikliği yapan kişi aynı PR içinde etkilenen sayfaları günceller. İnceleyen kişi komutu veya örneği tekrarlar. Sabit bilgiye bağlantı verin. Aynı sürüm listesini birden çok sayfaya kopyalamayın.

| Tetikleyici | Güncellenecek belge | Doğrulama kaynağı |
| --- | --- | --- |
| SDK, kurulum, dizin | [Ana sayfa](../../README.md), [ilk çalışma](../FIRST_RUN.md), [TXT](../../NUGET-PAKETLEME.txt) | global.json, çözüm, temiz terminal |
| Paket adı, sürüm, dağıtım | [NuGet](../NUGET.md), [paket testi](PaketDogrulama.md), [bağımlılık kararı](Bagimliliklar.md), TXT, [pilot](../EDITT_PILOT.md) | csproj, pack betikleri, NuGet.Config, arşiv ve tüketici |
| Tür veya seçim | [Formatlar](../FORMAT_SUPPORT.md), [motorlar](Motorlar.md), [ekleme](MotorEkleme.md) | FileFormat, algılayıcı, DI ve test örnekleri |
| Görsel, CMS, Office görünümü | [Görsel](../IMAGE_CONVERSION.md), [CMS](../CMS_CONVERSION.md), [görünüm](../FIDELITY.md) | Motor seçenekleri, gerçek çıktı |
| İstek, hata, limit, port | [Girişler](Girisler.md) | API, Client, appsettings, web proxy |
| Olay, tekrar, sahiplik | [İş teslimi](IsTeslimi.md), [mimari](Mimari.md) | Handler, store sözleşmesi, entegrasyon testi |
| Yeni test veya CI değişikliği | [Bitbucket CI](BitbucketCI.md), [Confluence](../CONFLUENCE.md), [Doğrulama](Dogrulama.md), [kabul listesi](DefinationOfDone.md) | Test keşfi, CI komutu |
| Dal veya ekip kararı | [Dallar](Branching.md), [commit](CommitConvention.md), [ajan talimatı](../../AGENTS.md) | Ekip kararı ve gerçek PR akışı |
| İş tamamlandı veya öncelik değişti | [Plan](Plan.md), [ekip listesi](../TEAM_BACKLOG.md) | Birleşen PR ve kabul kanıtı |

## Kalıcı ve tarihsel bilgi

Mimari sınırları yalnızca sorumluluk değiştiğinde güncelleyin. Her sürümde TXT ve örnek tüketiciyi temiz kaynakla tekrar deneyin. Pilot belgesindeki ortam değerlerini genel varsayılan olarak taşımayın. docs/superpowers/plans altındaki tarihli dosyaları geçmiş bağlam için okuyun. Tamamlanmış işi güncel rehberde anlatın. Eski planın komutunu çalıştırmadan proje dosyasını kontrol edin.

Yeni sayfayı [dizine](README.md) bağlayın. Amacı, başlangıç konumunu, beklenen sonucu ve hata halinde ilk kontrolü yazın. Kişisel dizin, gerçek belge, parola ve geçici dal durumunu örneğe koymayın.

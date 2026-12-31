# Dal seçimi ve depo aktarımı

main çalışır sürümü, develop entegrasyonu taşır. Normal ekip akışında develop üzerinden kısa ömürlü dal açın ve PR ile develop dalına dönün. Doğrudan develop üzerine commit atmayın. Mevcut düzenlemeleri kontrol etmeden dal değiştirmeyin.

| Amaç | Örnek |
| --- | --- |
| Yeni özellik | feature/DPP-001-rabbitmq-foundation |
| Hata | fix/DPP-005-publisher-confirm |
| Davranışı koruyan düzenleme | refactor/DPP-008-provider-selection |

Gerçek iş numarasını ve kısa İngilizce açıklamayı kullanın. Geçmişte numarasız dallar da bulunur. Yeni iş için örnek numarayı kopyalamayın.

## Mevcut dalları inceleme

```powershell
git rev-parse --show-toplevel
git status -sb
git remote -v
git branch -avv
git worktree list
git branch -a --no-merged develop
git log --left-right --oneline develop...origin/main
```

Bu komutlar yereldeki referansları gösterir. Ağ erişimi varsa güncel karşılaştırma için önce git fetch origin çalıştırın. Başka worktree'de kullanılan dalı orada inceleyin. Yerel main ile origin/main farklı olabilir.

DPP-001 gibi birleşmemiş görünen dallarda aşağıdaki kontrolleri yapın. İlk komut eşdeğer yamaları, ikincisi bugünkü dosya farkını gösterir. Squash veya yeniden yazılmış geçmişte commit sayısı tek başına yeterli olmaz.

```powershell
git cherry develop feature/DPP-001-rabbitmq-foundation
git diff --stat feature/DPP-001-rabbitmq-foundation develop -- src/RabbitMq
```

## Bitbucket öncesi kontrol

Git kökünü kontrol edin. Mevcut düzende document-processing-platform ve web kardeş dizinlerdir. Alt dizinden push da commit'in tüm ağacını taşır. Yalnızca platform aktarılacaksa geçmişin ve dizin kapsamının nasıl ayrılacağına önce karar verin.

1. Hedef proje ve depo kimliğini ekip ile doğrulayın. Mevcut origin bağlantısını koruyun. Yeni uzak depoya ayrı bir ad verilebilir.
2. Aktarılacak dalları ve etiketleri listeleyin. Geçmişi kişisel dosya, gizli ayar, büyük ikili ve lisans açısından inceleyin. .gitignore geçmişteki kayıtları kaldırmaz.
3. main ve develop için yerel ve uzak uçları karşılaştırın. Ekrandaki örnek master adını otomatik uygulamayın. Birleşmemiş dalları ayrı değerlendirin.
4. Gönderim yetkisi verildiğinde seçilen referansları aktarın. Hedefte commit kimliklerini, varsayılan dalı, PR kurallarını ve temiz klonda derlemeyi doğrulayın. GitHub'a özgü PR şablonunun Bitbucket'ta nasıl kullanılacağını ayrıca kontrol edin.

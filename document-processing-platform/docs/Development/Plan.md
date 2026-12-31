# Geliştirme planı ve refactor adayları

Bu sıra öneridir. İş takvimini ve pilot taahhütlerini ekip belirler. Her adımı bağımsız doğrulayın.

## 1. Paket doğrulamasını sürekli hale getirme

[NU1903 bağımlılık kararı](Bagimliliklar.md) ve [temiz tüketici testi](PaketDogrulama.md) artık depoda. [CI betiği ve Jenkins tanımı](BitbucketCI.md) hazır. Sonraki adım kurumun aktif CI sunucusunda işi bağlamak ve bir PR üzerinde durum bildirimini doğrulamak. Aynı sürümde farklı paket, eksik runtime veya başarısız dönüşüm yayını durdurmalı. Test raporuna hedefleri ve çıktı sayılarını ekleyin.

## 2. Format kapsamındaki ayrışmayı görünür kılma

FileFormat, algılayıcı, motor kayıtları ve web kabul listesi farklı sorumluluklara sahip. Önce her desteklenen tür için küçük bir örnekle algılama ve kayıt testini eşleştirin. Eksik motor ve çakışan CanConvert durumlarını da sınayın. Ortak listeye taşıma kararını tekrar eden eşlemeler kanıtlanırsa alın. Desteklenen türlerin herhangi bir girişte sessizce kaybolması testi kırmalı.

## 3. HTML paketini ve Office kapasitesini koruma

Chromium revizyonu proje ile paketleme betiğinde ayrı yerlerde tutuluyor. Önce sürüm değişikliğini yakalayan paket testi ekleyin. Sonra aynı değeri tek kaynaktan okuma maliyetini değerlendirin. Kabul için temiz makinede HTML dönüşümü ve kontrollü eksik dosya hatası arayın.

Office için önce tek oturum, ardından birden fazla oturumla aynı veri setini ölçün. Bekleme süresini dönüşüm süresinden ayırın. EdiTT pilotunda dört paralel iş bir deney hedefidir. Kapasiteyi artırmadan önce bellek, iptal sonrası oturum sağlığı ve geç sonuçların birbirini ezmediğini doğrulayın. Geri dönüşte önceki oturum ayarlarını ve paket setini birlikte kullanın.

## 4. Yeni tür kararı

[Format değerlendirmesinden](../FORMAT_SUPPORT.md) aday seçmeden önce örnek dosyayı, beklenen görünümü ve kaynak sınırlarını belirleyin. [Motor ekleme rehberindeki](MotorEkleme.md) kabul örnekleri hazır olunca uygulamaya geçin.

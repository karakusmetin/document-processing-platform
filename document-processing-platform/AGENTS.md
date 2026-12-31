# Bu dizinde çalışma

Bu kurallar DocumentProcessing.sln ve altındaki projeler için geçerli. Git kökü bir üst dizinde olabilir. Komutlardan önce konumu ve mevcut düzenlemeleri kontrol et.

1. `git status -sb` ve `git diff` ile başla. Kullanıcının çalışmalarını koru. [Geliştirme dizininden](docs/Development/README.md) değişecek akışı seç. Eski planlardaki görevleri kendiliğinden yürütme.
2. Beklenen çıktıyı ve korunacak davranışı yaz. Hatayı önce en küçük sentetik girdiyle göster. Düzeltmeyi doğrulayacak testi seç.
3. İlgili giriş noktasından başlayıp gerçek kayıtları izle. Yeni bir motor için [ekleme sırasını](docs/Development/MotorEkleme.md) uygula. Taşıma katmanında ayrı bir format kararı verme.
4. Genel sözleşme, hata kodu, yeniden deneme kararı, paket sürümü veya yerel çalışma zamanı değişiyorsa tüketicileri kontrol et. Kapsam dışı düzenlemeleri ayrı öner.
5. [Test rehberindeki](docs/Development/Dogrulama.md) ilgili kontrolleri çalıştır. [Bakım tablosundan](docs/Development/Bakim.md) belgeleri seç. Son farkta özel belge, parola, kişisel yol ve üretilmiş dosya bulunmasın.
6. Sonuçta değişen davranışı, çalıştırılan komutları ve sınanamayan ortamları bildir. Commit, push ve paket yayını ayrı işlemlerdir. Kullanıcının verdiği yetki kapsamında kal.

Belgeleri Türkçe yaz. Gerçek sınıf ve ayar adlarını koru. Örnek, geçerli davranış ve öneriyi açıkça ayır. [Commit biçimi](docs/Development/CommitConvention.md) İngilizcedir.

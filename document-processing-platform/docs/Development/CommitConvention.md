# Commit yazma

Geçmişteki biçimi koruyun. İlk satırı İngilizce, kısa ve emir kipinde yazın. Biçim `type(scope): summary`. Kapsam olarak değişen bileşeni seçin. PR birleşme başlıklarını geliştirme commit'lerine örnek almayın.

| Tür | Ne zaman | Örnek |
| --- | --- | --- |
| feat | Yeni yetenek | feat(html): add HTML to PDF conversion with bundled Chromium runtime |
| fix | Hatalı davranış | fix(worker): preserve job identity on retry |
| refactor | Aynı dış davranış | refactor(office): isolate session cleanup |
| test | Yalnızca test | test(image): cover oversized TIFF frames |
| docs | Belge veya örnek anlatımı | docs(conversion): explain provider selection |
| chore | Bakım ve araçlar | chore(build): update package checks |

Özellik, testi ve bu özelliği anlatan belgeyi tek anlamlı değişiklikte tutun. Bağımsız biçimlendirme ve refactor işini ayırın. Gövdede gözlenen sorunu, kararın nedenini ve tüketici etkisini belirtin. Gerçek iş kaydını PR'a bağlayın.

## Örnek inceleme

Aşağıdaki komutlar çözüm dizininden yalnızca iki belgeyi seçer. Commit işlemini ilgili dalda ve yetki verildiğinde yapın.

```powershell
git status --short
git diff -- README.md
git add -- README.md docs/Development/README.md
git diff --cached --name-status
git diff --cached --check
git diff --cached
git commit -m "docs(platform): add developer navigation"
git show --stat -1
```

Önceden seçilmiş başka dosyalar varsa commit öncesinde durun. Başkasının seçimini kaldırmayın. Örnekteki dosyaların bağlantı verdiği yeni sayfalar da gerekiyorsa onları açık yollarıyla ekleyin. PR açıklamasına kapsam, doğrulama komutları, sonuçlar, atlanan kontroller ve geri dönüş adımlarını yazın.

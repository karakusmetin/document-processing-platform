# LibreOffice Windows x64 runtime

`DocumentProcessing.Runtime.LibreOffice.WinX64` taşınabilir LibreOffice dağıtımını, profil şablonunu, fontları ve dağıtımdaki lisans/bildirim dosyalarını birlikte taşır. Yönetilen dönüşüm kütüphanelerinden ayrı, büyük bir pakettir. Servis çalışırken indirme veya sistem LibreOffice kurulumu gerekmez.

## Paket üretme

Hazırlanmış dağıtımın **tam kök dizinini** verin; kaynak dosyalar depoya kopyalanmaz:

```powershell
./tools/pack-libreoffice-runtime.ps1 -RuntimeSource 'C:/DocProc/runtime/win-x64'
```

Varsayılan sürüm `0.1.0-preview.2`, çıktı `artifacts/packages` dizinidir. Betik `program/soffice.exe`, `profile-template.zip`, `share/fonts`, `LICENSE.html`, `license.txt` ve `NOTICE` dosyalarını kontrol eder. Ardından NuGet içindeki her runtime dosyasının yolunu ve boyutunu kaynakla karşılaştırır. Alternatif sürüm ve çıktı dizini `-Version` ve `-OutputDirectory` ile verilebilir. Üretilecek dağıtımın lisans ve bildirim dosyalarını koruyun; bu paket bunların yerine yeni bir lisans beyan etmez.

## PackageReference ile tüketme

Yerel NuGet kaynağına `artifacts/packages` dizinini ekleyin. .NET Framework 4.8 veya .NET 10 executable projesine doğrudan ekleyin:

```xml
<PackageReference Include="DocumentProcessing.Runtime.LibreOffice.WinX64" Version="0.1.0-preview.2" />
```

Merkezi paket sürümü yönetiliyorsa sürümü `Directory.Packages.props` içindeki `PackageVersion` öğesinde belirtin.

Paketin `buildTransitive` hedefi bütün dağıtımı derleme ve yayın çıktısındaki `runtimes/libreoffice/win-x64` dizinine kopyalar. Sınıf kütüphanelerine kopyalamaz; geçişli PackageReference kullanan executable projelere de uygulanır. Tek dosya yayınında dağıtım ayrı dosyalar olarak korunur. Native LibreOffice işlemi Windows x64 gerektirir; uygulamayı x64 çalıştırın.

`LibreOffice:RuntimeRelativePath` değerini `runtimes/libreoffice/win-x64` olarak ayarlayın. .NET Framework 4.8 için profil/çalışma dizinini kısa tutun (örneğin `C:/DocProc/Work`). Dosyaları başka bir dağıtım adımı taşıyorsa otomatik kopyalamayı `DocumentProcessingLibreOfficeRuntimeCopyEnabled=false` ile kapatabilirsiniz.

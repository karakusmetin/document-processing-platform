import { Component } from '@angular/core';

interface ConversionTool {
  readonly formats: string;
  readonly title: string;
  readonly description: string;
}

@Component({
  selector: 'app-tool-list',
  styleUrl: './tool-list.scss',
  templateUrl: './tool-list.html',
})
export class ToolList {
  protected readonly tools: readonly ConversionTool[] = [
    { formats: 'DOC · DOCX · RTF → PDF', title: 'Word’den PDF’e', description: 'Word belgelerinizi düzeni korunarak PDF’e hazırlayın.' },
    { formats: 'XLS · XLSX → PDF', title: 'Excel’den PDF’e', description: 'Çalışma sayfalarınızı paylaşılabilir PDF dosyalarına dönüştürün.' },
    { formats: 'PPT · PPTX → PDF', title: 'Sunumdan PDF’e', description: 'Sunumlarınızı görüntülemesi kolay PDF formatında dışa aktarın.' },
    { formats: 'TXT · CSV → PDF', title: 'Metinden PDF’e', description: 'Metin ve tablo verilerinizi okunabilir PDF sayfalarına taşıyın.' },
    { formats: 'JPG · PNG · TIFF → PDF', title: 'Görselden PDF’e', description: 'JPEG, PNG, BMP, GIF ve TIFF görsellerinizi PDF sayfalarına dönüştürün.' },
    { formats: 'P7S → PDF', title: 'İmzalı belgeden PDF’e', description: 'Gömülü belge içeren P7S dosyalarından görüntülenebilir PDF oluşturun.' },
  ];
}

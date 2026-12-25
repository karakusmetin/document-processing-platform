import { Component, computed, inject, signal } from '@angular/core';
import { BrowserDownloadService } from '../../services/browser-download.service';
import { ConversionApiService } from '../../services/conversion-api.service';
import { ZipArchiveService } from '../../services/zip-archive.service';

const MAX_FILE_COUNT = 10;
const MAX_FILE_SIZE = 25 * 1024 * 1024;
const MAX_TOTAL_SIZE = 100 * 1024 * 1024;
const MAX_CONCURRENT_CONVERSIONS = 2;
const SUPPORTED_EXTENSIONS = [
  'doc', 'docx', 'rtf', 'xls', 'xlsx', 'ppt', 'pptx', 'txt', 'csv',
  'jpg', 'jpeg', 'png', 'bmp', 'gif', 'tif', 'tiff', 'p7s',
];

type ConversionState = 'queued' | 'converting' | 'completed' | 'failed';

interface ConversionFileItem {
  readonly error?: string;
  readonly extension: string;
  readonly file: File;
  readonly id: number;
  readonly pdf?: Blob;
  readonly state: ConversionState;
}

@Component({
  selector: 'app-converter-workspace',
  styleUrl: './converter-workspace.scss',
  templateUrl: './converter-workspace.html',
})
export class ConverterWorkspace {
  private readonly browserDownload = inject(BrowserDownloadService);
  private readonly conversionApi = inject(ConversionApiService);
  private readonly zipArchive = inject(ZipArchiveService);
  private nextFileId = 1;

  protected readonly selectedFiles = signal<readonly ConversionFileItem[]>([]);
  protected readonly errorMessage = signal('');
  protected readonly statusMessage = signal('');
  protected readonly isDragging = signal(false);
  protected readonly isConverting = signal(false);

  protected readonly sourceFormat = computed(() => {
    const files = this.selectedFiles();
    if (files.length === 0) {
      return 'Otomatik algıla';
    }

    const formats = new Set(files.map((item) => item.extension));
    const format = formats.size === 1 ? files[0].extension : 'Çoklu format';
    return files.length === 1 ? format : `${format} · ${files.length} dosya`;
  });

  protected readonly targetFormat = computed(() =>
    this.selectedFiles().length > 1 ? 'PDF paketi (.zip)' : 'PDF',
  );

  protected readonly convertButtonLabel = computed(() => {
    const files = this.selectedFiles();
    if (files.length === 0) {
      return "PDF'e dönüştür";
    }
    if (files.every((item) => item.state === 'completed')) {
      return files.length === 1 ? "PDF'i yeniden indir" : "ZIP'i yeniden indir";
    }
    return files.length === 1 ? "PDF'e dönüştür" : `${files.length} dosyayı dönüştür`;
  });

  protected onFileInput(event: Event): void {
    const input = event.target as HTMLInputElement;
    if (input.files) {
      this.addFiles(Array.from(input.files));
    }
    input.value = '';
  }

  protected onDragOver(event: DragEvent): void {
    event.preventDefault();
    this.isDragging.set(true);
  }

  protected onDragLeave(event: DragEvent): void {
    event.preventDefault();
    this.isDragging.set(false);
  }

  protected onDrop(event: DragEvent): void {
    event.preventDefault();
    this.isDragging.set(false);
    if (event.dataTransfer?.files) {
      this.addFiles(Array.from(event.dataTransfer.files));
    }
  }

  protected removeFile(id: number): void {
    if (this.isConverting()) {
      return;
    }

    this.selectedFiles.update((files) => files.filter((item) => item.id !== id));
    this.errorMessage.set('');
    this.statusMessage.set('');
  }

  protected clearFiles(): void {
    if (this.isConverting()) {
      return;
    }

    this.selectedFiles.set([]);
    this.errorMessage.set('');
    this.statusMessage.set('');
  }

  protected async requestConversion(): Promise<void> {
    const files = this.selectedFiles();
    if (files.length === 0 || this.isConverting()) {
      return;
    }

    const pendingIds = files
      .filter((item) => item.state !== 'completed')
      .map((item) => item.id);

    this.errorMessage.set('');
    this.statusMessage.set(
      pendingIds.length > 0
        ? `${pendingIds.length} dosya güvenli şekilde dönüştürülüyor…`
        : 'İndirme paketi hazırlanıyor…',
    );
    this.isConverting.set(true);

    try {
      if (pendingIds.length > 0) {
        await this.convertPendingFiles(pendingIds);
      }
      await this.downloadCompletedFiles();
    } catch (error: unknown) {
      this.statusMessage.set('');
      this.errorMessage.set(
        error instanceof Error ? error.message : 'İndirme paketi hazırlanamadı.',
      );
    } finally {
      this.isConverting.set(false);
    }
  }

  protected formattedFileSize(size: number): string {
    return size < 1024 * 1024
      ? `${Math.max(1, Math.round(size / 1024))} KB`
      : `${(size / (1024 * 1024)).toFixed(1)} MB`;
  }

  protected statusLabel(state: ConversionState): string {
    return {
      queued: 'Hazır',
      converting: 'Dönüştürülüyor',
      completed: 'PDF hazır',
      failed: 'Başarısız',
    }[state];
  }

  private addFiles(incomingFiles: readonly File[]): void {
    if (this.isConverting() || incomingFiles.length === 0) {
      return;
    }

    this.errorMessage.set('');
    this.statusMessage.set('');

    const files = [...this.selectedFiles()];
    const rejected: string[] = [];
    let totalSize = files.reduce((total, item) => total + item.file.size, 0);

    for (const file of incomingFiles) {
      if (files.length >= MAX_FILE_COUNT) {
        rejected.push(`En fazla ${MAX_FILE_COUNT} dosya seçilebilir.`);
        break;
      }

      const extension = this.extensionOf(file.name).toUpperCase();
      if (!SUPPORTED_EXTENSIONS.includes(extension.toLocaleLowerCase('tr-TR'))) {
        rejected.push(`${file.name}: desteklenmeyen dosya türü.`);
        continue;
      }
      if (file.size > MAX_FILE_SIZE) {
        rejected.push(`${file.name}: 25 MB sınırını aşıyor.`);
        continue;
      }
      if (totalSize + file.size > MAX_TOTAL_SIZE) {
        rejected.push('Seçilen dosyaların toplam boyutu 100 MB sınırını aşıyor.');
        break;
      }
      if (files.some((item) => this.isSameFile(item.file, file))) {
        rejected.push(`${file.name}: bu dosya zaten listede.`);
        continue;
      }

      files.push({ extension, file, id: this.nextFileId, state: 'queued' });
      this.nextFileId += 1;
      totalSize += file.size;
    }

    this.selectedFiles.set(files);
    if (rejected.length > 0) {
      this.errorMessage.set(rejected.join(' '));
    }
  }

  private async convertPendingFiles(pendingIds: readonly number[]): Promise<void> {
    const queue = [...pendingIds];
    const workerCount = Math.min(MAX_CONCURRENT_CONVERSIONS, queue.length);
    const workers = Array.from({ length: workerCount }, async () => {
      let id = queue.shift();
      while (id !== undefined) {
        const item = this.selectedFiles().find((candidate) => candidate.id === id);
        if (item) {
          this.updateFile(id, { error: undefined, state: 'converting' });
          try {
            const pdf = await this.conversionApi.convertToPdf(item.file);
            this.updateFile(id, { pdf, state: 'completed' });
          } catch (error: unknown) {
            this.updateFile(id, {
              error: error instanceof Error ? error.message : 'Dosya dönüştürülemedi.',
              pdf: undefined,
              state: 'failed',
            });
          }
        }
        id = queue.shift();
      }
    });

    await Promise.all(workers);
  }

  private async downloadCompletedFiles(): Promise<void> {
    const files = this.selectedFiles();
    const completed = files.filter(
      (item): item is ConversionFileItem & { readonly pdf: Blob } =>
        item.state === 'completed' && item.pdf !== undefined,
    );
    const failedCount = files.filter((item) => item.state === 'failed').length;

    if (completed.length === 0) {
      this.statusMessage.set('');
      this.errorMessage.set('Dosyaların hiçbiri PDF formatına dönüştürülemedi.');
      return;
    }

    if (files.length === 1) {
      const item = completed[0];
      this.browserDownload.save(item.pdf, `${this.baseName(item.file.name)}.pdf`);
      this.statusMessage.set('PDF hazırlandı ve indirme başlatıldı.');
      return;
    }

    await this.zipArchive.save(
      completed.map((item) => ({
        content: item.pdf,
        fileName: `${this.baseName(item.file.name)}.pdf`,
      })),
      'baykus-convert-pdf-paketi.zip',
    );

    this.statusMessage.set(
      failedCount === 0
        ? `${completed.length} PDF hazırlandı ve ZIP indirme başlatıldı.`
        : `${completed.length} PDF ZIP dosyasına eklendi. ${failedCount} dosya dönüştürülemedi; yeniden deneyebilirsiniz.`,
    );
  }

  private updateFile(
    id: number,
    changes: Partial<Pick<ConversionFileItem, 'error' | 'pdf' | 'state'>>,
  ): void {
    this.selectedFiles.update((files) =>
      files.map((item) => (item.id === id ? { ...item, ...changes } : item)),
    );
  }

  private isSameFile(left: File, right: File): boolean {
    return left.name === right.name && left.size === right.size && left.lastModified === right.lastModified;
  }

  private extensionOf(fileName: string): string {
    return fileName.split('.').pop()?.toLocaleLowerCase('tr-TR') ?? '';
  }

  private baseName(fileName: string): string {
    const lastDot = fileName.lastIndexOf('.');
    return lastDot > 0 ? fileName.slice(0, lastDot) : fileName;
  }
}

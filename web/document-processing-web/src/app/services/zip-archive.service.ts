import { Service, inject } from '@angular/core';
import JSZip from 'jszip';
import { BrowserDownloadService } from './browser-download.service';

export interface ZipArchiveEntry {
  readonly content: Blob;
  readonly fileName: string;
}

@Service()
export class ZipArchiveService {
  private readonly browserDownload = inject(BrowserDownloadService);

  async save(entries: readonly ZipArchiveEntry[], archiveName: string): Promise<void> {
    const archive = new JSZip();
    const usedNames = new Set<string>();

    for (const entry of entries) {
      archive.file(this.uniqueName(entry.fileName, usedNames), entry.content);
    }

    const content = await archive.generateAsync({
      type: 'blob',
      mimeType: 'application/zip',
    });
    this.browserDownload.save(content, archiveName);
  }

  private uniqueName(fileName: string, usedNames: Set<string>): string {
    const normalized = fileName.toLocaleLowerCase('tr-TR');
    if (!usedNames.has(normalized)) {
      usedNames.add(normalized);
      return fileName;
    }

    const lastDot = fileName.lastIndexOf('.');
    const baseName = lastDot > 0 ? fileName.slice(0, lastDot) : fileName;
    const extension = lastDot > 0 ? fileName.slice(lastDot) : '';
    let sequence = 2;
    let candidate = `${baseName} (${sequence})${extension}`;

    while (usedNames.has(candidate.toLocaleLowerCase('tr-TR'))) {
      sequence += 1;
      candidate = `${baseName} (${sequence})${extension}`;
    }

    usedNames.add(candidate.toLocaleLowerCase('tr-TR'));
    return candidate;
  }
}

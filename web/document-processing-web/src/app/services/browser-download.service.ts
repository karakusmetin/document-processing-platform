import { DOCUMENT, Service, inject } from '@angular/core';

@Service()
export class BrowserDownloadService {
  private readonly document = inject(DOCUMENT);

  save(content: Blob, fileName: string): void {
    const browserWindow = this.document.defaultView;
    if (!browserWindow) {
      return;
    }

    const objectUrl = browserWindow.URL.createObjectURL(content);
    const anchor = this.document.createElement('a');
    anchor.href = objectUrl;
    anchor.download = fileName;
    anchor.style.display = 'none';
    this.document.body.append(anchor);
    anchor.click();
    anchor.remove();
    browserWindow.setTimeout(() => browserWindow.URL.revokeObjectURL(objectUrl), 0);
  }
}

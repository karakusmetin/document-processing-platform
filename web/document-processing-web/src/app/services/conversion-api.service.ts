import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Service, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';

interface ApiProblemDetails {
  readonly detail?: unknown;
  readonly title?: unknown;
}

@Service()
export class ConversionApiService {
  private readonly http = inject(HttpClient);

  async convertToPdf(file: File): Promise<Blob> {
    const formData = new FormData();
    formData.append('file', file, file.name);

    try {
      return await firstValueFrom(
        this.http.post('/api/conversions/pdf', formData, { responseType: 'blob' }),
      );
    } catch (error: unknown) {
      throw new Error(await this.getErrorMessage(error));
    }
  }

  private async getErrorMessage(error: unknown): Promise<string> {
    if (!(error instanceof HttpErrorResponse)) {
      return 'Dönüşüm servisine bağlanırken beklenmeyen bir hata oluştu.';
    }

    const problem = await this.readProblemDetails(error.error);
    if (typeof problem?.detail === 'string' && problem.detail.trim()) {
      return problem.detail;
    }
    if (typeof problem?.title === 'string' && problem.title.trim()) {
      return problem.title;
    }
    if (error.status === 0) {
      return 'Dönüşüm servisine ulaşılamıyor. API uygulamasının çalıştığını kontrol edin.';
    }

    return 'Dosya PDF formatına dönüştürülemedi.';
  }

  private async readProblemDetails(value: unknown): Promise<ApiProblemDetails | null> {
    if (!(value instanceof Blob) || !value.type.includes('json')) {
      return null;
    }

    try {
      const parsed: unknown = JSON.parse(await value.text());
      return typeof parsed === 'object' && parsed !== null ? (parsed as ApiProblemDetails) : null;
    } catch {
      return null;
    }
  }
}

import { provideHttpClient } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { App } from './app';

describe('App', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [provideHttpClient()],
    }).compileComponents();
  });

  it('should create the app', () => {
    const fixture = TestBed.createComponent(App);
    expect(fixture.componentInstance).toBeTruthy();
  });

  it('should render the converter heading', async () => {
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('h1')?.textContent).toContain('PDF');
  });

  it('should present mixed selections as a ZIP PDF package', async () => {
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    const compiled = fixture.nativeElement as HTMLElement;
    const input = compiled.querySelector<HTMLInputElement>('#document-file');
    const files = [
      new File(['word'], 'rapor.docx', { type: 'application/vnd.openxmlformats-officedocument.wordprocessingml.document' }),
      new File(['image'], 'gorsel.png', { type: 'image/png' }),
    ];

    expect(input).not.toBeNull();
    Object.defineProperty(input, 'files', { configurable: true, value: files });
    input?.dispatchEvent(new Event('change'));
    fixture.detectChanges();

    const formats = Array.from(compiled.querySelectorAll('.format-card strong')).map(
      (element) => element.textContent?.trim(),
    );
    expect(formats).toEqual(['Çoklu format · 2 dosya', 'PDF paketi (.zip)']);
    expect(compiled.querySelector('.file-list')?.children).toHaveLength(2);
  });
});

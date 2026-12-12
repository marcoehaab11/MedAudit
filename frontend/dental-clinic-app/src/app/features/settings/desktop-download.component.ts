import { DatePipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { finalize } from 'rxjs';
import { LocalizationService } from '../../core/localization.service';

interface DesktopAvailability {
  installerAvailable: boolean;
  licenseAvailable: boolean;
  expiresAt: string | null;
}

@Component({
  selector: 'app-desktop-download',
  imports: [FormsModule, DatePipe],
  template: `
    @if (availability(); as options) {
      @if (options.installerAvailable || options.licenseAvailable) {
        <section class="desktop-panel" aria-labelledby="desktop-download-heading">
          <h2 id="desktop-download-heading">{{ text('Planora Desktop', 'نسخة Planora لسطح المكتب') }}</h2>
          @if (options.installerAvailable) {
            <p><a href="/api/desktop/installer">{{ text('Download installer for Windows x64', 'تحميل ملف التثبيت لـ Windows x64') }}</a></p>
          }
          @if (options.licenseAvailable) {
            <p>{{ text('License valid until', 'الترخيص صالح لحد') }} {{ options.expiresAt | date:'medium':'UTC' }} UTC</p>
            <form (ngSubmit)="downloadLicense()">
              <label for="desktop-installation-id">{{ text('Installation ID', 'معرّف التثبيت') }}</label>
              <input id="desktop-installation-id" name="installationId" class="form-control" dir="ltr"
                [(ngModel)]="installationId" required maxlength="36" autocomplete="off" />
              <button type="submit" class="btn btn-primary" [disabled]="busy() || !installationId.trim()">
                {{ busy() ? text('Preparing the license…', 'جارٍ تجهيز الترخيص…') : text('Download license', 'تحميل الترخيص') }}
              </button>
            </form>
            @if (error()) { <p role="alert">{{ error() }}</p> }
          }
        </section>
      }
    }
  `,
  styles: [`
    .desktop-panel { padding: 1rem; margin-block-end: 1rem; border: 1px solid var(--border, #dce5ec); border-radius: .5rem; }
    .desktop-panel h2 { font-size: 1.25rem; margin-block: 0 .75rem; }
    .desktop-panel form { display: grid; gap: .5rem; max-width: 27rem; }
    .desktop-panel button { justify-self: start; }
  `],
})
export class DesktopDownloadComponent {
  private readonly http = inject(HttpClient);
  private readonly localization = inject(LocalizationService);
  readonly availability = signal<DesktopAvailability | null>(null);
  readonly busy = signal(false);
  readonly error = signal('');
  installationId = '';

  constructor() {
    this.http.get<DesktopAvailability>('/api/desktop/availability').subscribe({
      next: options => this.availability.set(options),
      error: () => this.availability.set(null),
    });
  }

  text(en: string, ar: string): string {
    return this.localization.language() === 'ar' ? ar : en;
  }

  downloadLicense(): void {
    const installationId = this.installationId.trim();
    if (this.busy() || !installationId) return;
    this.error.set('');
    this.busy.set(true);
    this.http.post('/api/desktop/license', { installationId }, { responseType: 'blob' })
      .pipe(finalize(() => this.busy.set(false)))
      .subscribe({
        next: file => {
          const url = URL.createObjectURL(file);
          const link = document.createElement('a');
          link.href = url;
          link.download = 'Planora.license';
          link.click();
          setTimeout(() => URL.revokeObjectURL(url), 60_000);
        },
        error: response => this.error.set(response.status === 400
          ? this.text('Check the installation ID and try again.', 'راجع معرّف التثبيت وحاول تاني.')
          : this.text('Could not issue the license.', 'تعذر إصدار الترخيص.')),
      });
  }
}

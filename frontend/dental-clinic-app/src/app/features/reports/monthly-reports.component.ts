import { HttpClient } from '@angular/common/http';
import { Component, DestroyRef, ElementRef, inject, OnInit, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { DomSanitizer, SafeHtml } from '@angular/platform-browser';
import { RouterLink } from '@angular/router';
import { catchError, EMPTY, Subject, switchMap } from 'rxjs';
import { LocalizationService } from '../../core/localization.service';

interface MonthlyReport {
  id: string;
  month: string;
  issuedAt: string;
  branchId: string | null;
  branchName: string | null;
}

interface ArchivePage {
  items: MonthlyReport[];
  branches: { id: string | null; name: string | null }[];
  hasMore: boolean;
}

const archiveUrl = '/api/reports/monthly';

@Component({
  selector: 'app-monthly-reports',
  imports: [FormsModule, RouterLink],
  templateUrl: './monthly-reports.component.html',
  styleUrl: './monthly-reports.component.scss',
})
export class MonthlyReportsComponent implements OnInit {
  private readonly http = inject(HttpClient);
  private readonly sanitizer = inject(DomSanitizer);
  private readonly destroy = inject(DestroyRef);
  private readonly i18n = inject(LocalizationService);
  private readonly loadRequests = new Subject<Record<string, string>>();
  private readonly previewRequests = new Subject<MonthlyReport | null>();
  private readonly frame = viewChild<ElementRef<HTMLIFrameElement>>('reportFrame');
  private readonly previewHeading = viewChild<ElementRef<HTMLElement>>('previewHeading');
  private returnFocus: HTMLButtonElement | null = null;

  protected readonly archive = signal<ArchivePage | null>(null);
  protected readonly loading = signal(false);
  protected readonly listError = signal(false);
  protected readonly preview = signal<MonthlyReport | null>(null);
  protected readonly previewHtml = signal<SafeHtml | null>(null);
  protected readonly previewError = signal(false);
  protected readonly printReady = signal(false);
  protected readonly downloading = signal<string | null>(null);
  protected readonly downloadError = signal(false);
  protected readonly months = Array.from({ length: 12 }, (_, i) => i + 1);

  protected year: number | null = null;
  protected month = '';
  protected branch = '';
  protected pageNumber = 1;
  private applied: Record<string, string> = {};

  ngOnInit(): void {
    this.loadRequests.pipe(
      switchMap(params => this.http.get<ArchivePage>(archiveUrl, { params }).pipe(
        catchError(() => {
          this.loading.set(false);
          this.listError.set(true);
          return EMPTY;
        }),
      )),
      takeUntilDestroyed(this.destroy),
    ).subscribe(result => {
      this.archive.set(result);
      this.loading.set(false);
    });

    this.previewRequests.pipe(
      switchMap(report => report ? this.http.get(`${archiveUrl}/${report.id}/preview`, { responseType: 'text' }).pipe(
        catchError(() => {
          this.previewError.set(true);
          return EMPTY;
        }),
      ) : EMPTY),
      takeUntilDestroyed(this.destroy),
    ).subscribe(html => {
      // The server renders this from a fixed template with encoded values. The frame also disables scripts.
      this.previewHtml.set(this.sanitizer.bypassSecurityTrustHtml(html));
    });

    this.fetchPage();
  }

  protected t(ar: string, en: string): string {
    return this.i18n.language() === 'ar' ? ar : en;
  }

  protected filter(): void {
    this.applied = {};
    if (this.year !== null) this.applied['year'] = String(this.year);
    if (this.month) this.applied['month'] = this.month;
    if (this.branch) this.applied['branch'] = this.branch;
    this.pageNumber = 1;
    this.fetchPage();
  }

  protected fetchPage(): void {
    this.closePreview(false);
    this.loading.set(true);
    this.listError.set(false);
    this.loadRequests.next({ ...this.applied, page: String(this.pageNumber) });
  }

  protected selectPage(page: number): void {
    this.pageNumber = page;
    this.fetchPage();
  }

  protected monthName(value: number): string {
    return new Intl.DateTimeFormat(this.t('ar-EG', 'en'), { month: 'long', timeZone: 'UTC' })
      .format(new Date(Date.UTC(2000, value - 1, 1)));
  }

  protected monthLabel(value: string): string {
    return new Intl.DateTimeFormat(this.t('ar-EG', 'en'), { month: 'long', year: 'numeric', timeZone: 'UTC' })
      .format(new Date(value));
  }

  protected issueDate(value: string): string {
    return new Intl.DateTimeFormat(this.t('ar-EG', 'en'), { dateStyle: 'medium' }).format(new Date(value));
  }

  protected scopeLabel(name: string | null): string {
    return name ?? this.t('جميع الفروع', 'All branches');
  }

  protected openPreview(report: MonthlyReport, event?: Event): void {
    if (event?.currentTarget instanceof HTMLButtonElement) this.returnFocus = event.currentTarget;
    this.preview.set(report);
    this.previewHtml.set(null);
    this.previewError.set(false);
    this.printReady.set(false);
    this.previewRequests.next(report);
    requestAnimationFrame(() => this.previewHeading()?.nativeElement.focus());
  }

  protected closePreview(restoreFocus = true): void {
    this.previewRequests.next(null);
    this.preview.set(null);
    this.previewHtml.set(null);
    this.printReady.set(false);
    if (restoreFocus) this.returnFocus?.focus();
    this.returnFocus = null;
  }

  protected print(): void {
    this.frame()?.nativeElement.contentWindow?.print();
  }

  protected download(report: MonthlyReport): void {
    this.downloading.set(report.id);
    this.downloadError.set(false);
    this.http.get(`${archiveUrl}/${report.id}/pdf`, { responseType: 'blob' }).pipe(
      takeUntilDestroyed(this.destroy),
    ).subscribe({
      next: pdf => {
        this.downloading.set(null);
        const url = URL.createObjectURL(pdf);
        const link = document.createElement('a');
        link.href = url;
        link.download = `planora-monthly-${report.month.slice(0, 7)}.pdf`;
        link.click();
        setTimeout(() => URL.revokeObjectURL(url), 1000);
      },
      error: () => {
        this.downloading.set(null);
        this.downloadError.set(true);
      },
    });
  }
}

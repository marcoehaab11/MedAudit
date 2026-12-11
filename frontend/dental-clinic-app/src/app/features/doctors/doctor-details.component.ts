import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, inject, input, signal } from '@angular/core';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth.service';
import { LocalizationService } from '../../core/localization.service';
import { DateInputComponent } from '../../shared/date-input/date-input.component';
import { money } from '../finance/finance-ui';
import {
  ApprovedDoctorWorkDay,
  Compensation,
  DoctorApiService,
  DoctorDetails,
  SchedulePeriod,
} from './doctor-api.service';

type Tab = 'profile' | 'account' | 'schedule' | 'compensation';
@Component({
  styleUrl: './doctors.scss',

  selector: 'app-doctor-details',
  imports: [
    RouterLink,
    DatePipe,
    DecimalPipe,
    ReactiveFormsModule,
    FormsModule,
    DateInputComponent,
  ],
  template: `<div class="workspace-records doctor-profile">
    @if (!doctorId()) { <a class="back" routerLink="/doctors">← {{ t('Back to doctors', 'العودة إلى الأطباء') }}</a> }
    @if (loading()) {
      <div class="state" role="status">{{ t('Loading doctor…', 'جارٍ تحميل الطبيب…') }}</div>
    } @else if (error()) {
      <div class="state" role="alert">
        <strong>{{ error() }}</strong
        ><button type="button" (click)="load()">{{ t('Try again', 'حاول مرة أخرى') }}</button>
      </div>
    } @else if (doctor()) {
      @if (!doctorId()) {
      <section class="workspace-page-head">
        <div>

          <h1>{{ doctor()!.displayName }}</h1>
          <p>{{ doctor()!.email }} · {{ doctor()!.phone || '—' }}</p>
        </div>
        <div class="head-actions">
          <span class="badge status-{{ doctor()!.status }}">{{ status(doctor()!.status) }}</span>
          @if (auth.hasPermission('Doctors.Edit') && doctor()!.status !== 3) {
            <a class="button" [routerLink]="['/doctors', id, 'edit']">{{ t('Edit', 'تعديل') }}</a>
          }
          @if (auth.hasPermission('Doctors.Archive') && doctor()!.status !== 3) {
            <button class="danger" (click)="archive()">
              {{ t('Archive doctor', 'أرشفة الطبيب') }}
            </button>
          }
          @if (auth.hasPermission('Doctors.Archive') && doctor()!.status === 3) {
            <button class="primary" (click)="restore()">
              {{ t('Restore Doctor', 'استرجاع الطبيب') }}
            </button>
          }
        </div>
      </section>
      }
      @if (success()) {
        <div class="alert success" role="status">{{ success() }}</div>
      }
      @if (operationError()) {
        <div class="alert error" role="alert">{{ operationError() }}</div>
      }
      <nav class="tabs" [attr.aria-label]="t('Doctor sections', 'أقسام ملف الطبيب')">
        @for (x of tabs; track x.id) {
          @if (x.id !== 'compensation' || doctor()!.canManageCompensation) {
            <button
              type="button"
              [class.active]="tab() === x.id"
              [attr.aria-pressed]="tab() === x.id"
              [attr.data-section]="x.id"
              aria-controls="doctor-section"
              (click)="tab.set(x.id)"
            >
              {{ t(x.en, x.ar) }}
            </button>
          }
        }
      </nav>
      <section id="doctor-section" [attr.aria-label]="sectionTitle()">
        @switch (tab()) {
          @case ('profile') {
            <div class="detail-grid">
              <section class="panel">
                <h2>{{ t('Professional profile', 'الملف المهني') }}</h2>
                <dl>
                  <div>
                    <dt>{{ t('Specialization', 'التخصص') }}</dt>
                    <dd>{{ doctor()!.specialization }}</dd>
                  </div>
                  <div>
                    <dt>{{ t('License number', 'رقم الترخيص') }}</dt>
                    <dd class="number">{{ doctor()!.licenseNumber || '—' }}</dd>
                  </div>
                  <div>
                    <dt>{{ t('Consultation duration', 'مدة الاستشارة') }}</dt>
                    <dd>{{ doctor()!.consultationDurationMinutes }} {{ t('minutes', 'دقيقة') }}</dd>
                  </div>
                </dl>
                @if (doctorId() && auth.hasPermission('Doctors.Edit') && doctor()!.status !== 3) {
                  <form [formGroup]="professionalForm" (ngSubmit)="saveProfessionalProfile()">
                    <label>{{ t('Specialty', 'التخصص') }}<input formControlName="specialty" maxlength="150" /></label>
                    <button type="submit" class="button" [disabled]="professionalForm.invalid || savingProfessional()">
                      {{ t('Save specialty', 'حفظ التخصص') }}
                    </button>
                  </form>
                }

              </section>
              <section class="panel">
                <h2>{{ t('Biography', 'نبذة') }}</h2>
                <p class="pre">
                  {{ doctor()!.bio || t('No biography recorded.', 'لا توجد نبذة مسجلة.') }}
                </p>
              </section>
            </div>
          }
          @case ('account') {
            <section class="panel">
              <h2>{{ t('Linked clinic account', 'حساب العيادة المرتبط') }}</h2>
              <dl>
                <div>
                  <dt>{{ t('Name', 'الاسم') }}</dt>
                  <dd>{{ doctor()!.displayName }}</dd>
                </div>
                <div>
                  <dt>{{ t('Email', 'البريد الإلكتروني') }}</dt>
                  <dd>{{ doctor()!.email }}</dd>
                </div>
                <div>
                  <dt>{{ t('Account status', 'حالة الحساب') }}</dt>
                  <dd>
                    {{
                      doctor()!.accountStatus === 2
                        ? t('Active', 'نشط')
                        : doctor()!.accountStatus === 1
                          ? t('Invited', 'مدعو')
                          : t('Inactive', 'غير نشط')
                    }}
                  </dd>
                </div>
                <div>
                  <dt>{{ t('Profile created', 'إنشاء الملف') }}</dt>
                  <dd>{{ doctor()!.createdAt | date: 'dd/MM/yyyy hh:mm a' }}</dd>
                </div>
              </dl>
              @if (auth.hasPermission('Doctors.Edit') && doctor()!.status !== 3) {
                <div class="inline-actions">
                  @if (doctor()!.status === 1) {
                    <button class="danger" (click)="setActive(false)">
                      {{ t('Deactivate doctor', 'إلغاء تنشيط الطبيب') }}
                    </button>
                  } @else {
                    <button class="primary" (click)="setActive(true)">
                      {{ t('Activate doctor', 'تنشيط الطبيب') }}
                    </button>
                  }
                </div>
              }
            </section>
          }
          @case ('schedule') {
            <section class="panel">
              <div class="section-head">
                <div>
                  <h2>{{ t('Weekly schedule', 'الجدول الأسبوعي') }}</h2>
                  <p>
                    {{
                      t(
                        'Recurring working periods only; no appointment booking is created.',
                        'فترات عمل أسبوعية متكررة فقط؛ لا يتم إنشاء حجوزات.'
                      )
                    }}
                  </p>
                </div>
                @if (doctor()!.canManageSchedule && doctor()!.status !== 3) {
                  <button type="button" (click)="addPeriod()">
                    {{ t('Add period', 'إضافة فترة') }}
                  </button>
                }
              </div>
              @if (scheduleLoading()) {
                <div class="state">{{ t('Loading schedule…', 'جارٍ تحميل الجدول…') }}</div>
              } @else if (scheduleError()) {
                <div class="state" role="alert">
                  <strong>{{ scheduleError() }}</strong
                  ><button type="button" (click)="loadSchedule()">
                    {{ t('Try again', 'حاول مرة أخرى') }}
                  </button>
                </div>
              } @else if (!periods().length) {
                <div class="state">
                  {{ t('No working periods configured.', 'لا توجد فترات عمل محددة.') }}
                </div>
              } @else {
                <div class="schedule-list">
                  @for (p of periods(); track $index; let i = $index) {
                    <article>
                      <label
                        ><span>{{ t('Day of week', 'يوم الأسبوع') }}</span
                        ><select
                          [attr.aria-label]="t('Day of week', 'يوم الأسبوع')"
                          [(ngModel)]="p.dayOfWeek"
                          [disabled]="!doctor()!.canManageSchedule || doctor()!.status === 3"
                        >
                          <option [ngValue]="0">{{ t('Sunday', 'الأحد') }}</option>
                          <option [ngValue]="1">{{ t('Monday', 'الاثنين') }}</option>
                          <option [ngValue]="2">{{ t('Tuesday', 'الثلاثاء') }}</option>
                          <option [ngValue]="3">{{ t('Wednesday', 'الأربعاء') }}</option>
                          <option [ngValue]="4">{{ t('Thursday', 'الخميس') }}</option>
                          <option [ngValue]="5">{{ t('Friday', 'الجمعة') }}</option>
                          <option [ngValue]="6">{{ t('Saturday', 'السبت') }}</option>
                        </select></label
                      ><label
                        ><span>{{ t('Work starts', 'بداية العمل') }}</span
                        ><input
                          type="time"
                          [(ngModel)]="p.startTime"
                          [attr.aria-label]="t('Work starts', 'بداية العمل')"
                          [disabled]="
                            !doctor()!.canManageSchedule || doctor()!.status === 3
                          " /></label
                      ><label
                        ><span>{{ t('Work ends', 'نهاية العمل') }}</span
                        ><input
                          type="time"
                          [(ngModel)]="p.endTime"
                          [attr.aria-label]="t('Work ends', 'نهاية العمل')"
                          [disabled]="
                            !doctor()!.canManageSchedule || doctor()!.status === 3
                          " /></label
                      ><label
                        >{{ t('Slot', 'الموعد')
                        }}<input
                          type="number"
                          min="5"
                          [(ngModel)]="p.slotDurationMinutes"
                          [disabled]="!doctor()!.canManageSchedule || doctor()!.status === 3"
                      /></label>
                      @if (doctor()!.canManageSchedule) {
                        <button
                          class="icon danger"
                          (click)="removePeriod(i)"
                          [attr.aria-label]="t('Remove working period', 'حذف فترة العمل')"
                        >
                          ×
                        </button>
                      }
                      <div class="breaks">
                        @for (b of p.breaks; track $index; let j = $index) {
                          <span>{{ t('Break', 'استراحة') }}</span
                          ><input
                            type="time"
                            [(ngModel)]="b.startTime"
                            [attr.aria-label]="t('Break starts', 'بداية الاستراحة')"
                            [disabled]="!doctor()!.canManageSchedule || doctor()!.status === 3"
                          /><span>→</span
                          ><input
                            type="time"
                            [(ngModel)]="b.endTime"
                            [attr.aria-label]="t('Break ends', 'نهاية الاستراحة')"
                            [disabled]="!doctor()!.canManageSchedule || doctor()!.status === 3"
                          /><button
                            class="icon"
                            (click)="removeBreak(i, j)"
                            [attr.aria-label]="t('Remove break', 'حذف الاستراحة')"
                            [disabled]="!doctor()!.canManageSchedule || doctor()!.status === 3"
                          >
                            ×
                          </button>
                        }
                        @if (doctor()!.canManageSchedule) {
                          <button (click)="addBreak(i)">
                            {{ t('Add break', 'إضافة استراحة') }}
                          </button>
                        }
                      </div>
                    </article>
                  }
                </div>
              }
              @if (doctor()!.canManageSchedule && doctor()!.status !== 3) {
                <div class="form-actions">
                  <button
                    class="primary"
                    (click)="saveSchedule()"
                    [disabled]="savingSchedule() || scheduleLoading() || !!scheduleError()"
                  >
                    {{ t('Save schedule', 'حفظ الجدول') }}
                  </button>
                </div>
              }
            </section>
          }
          @case ('compensation') {
            @if (doctor()!.canManageCompensation) {
              <div class="detail-grid">
                <section class="panel">
                  <h2>{{ t('Compensation history', 'سجل المستحقات') }}</h2>
                  @if (compensationLoading()) {
                    <p role="status">
                      {{ t('Loading compensation rules…', 'جارٍ تحميل قواعد المستحقات…') }}
                    </p>
                  } @else if (compensationError()) {
                    <div role="alert">
                      <p>{{ compensationError() }}</p>
                      <button type="button" (click)="loadCompensation()">
                        {{ t('Try again', 'حاول مرة أخرى') }}
                      </button>
                    </div>
                  } @else if (!compensations().length) {
                    <p>
                      {{ t('No compensation rules recorded.', 'لا توجد قواعد مستحقات مسجلة.') }}
                    </p>
                  } @else {
                    <div class="history">
                      @for (c of compensations(); track c.id) {
                        <article>
                          <strong>{{ compType(c.compensationType) }}</strong
                          ><span
                            >{{ c.effectiveFrom | date: 'dd/MM/yyyy' }} →
                            {{
                              (c.effectiveTo | date: 'dd/MM/yyyy') || t('Current', 'الحالي')
                            }}</span
                          ><small>
                            @if (c.fixedAmount) {
                              {{ c.fixedAmount | number: '1.0-2' }}
                            }
                            @if (c.percentage) {
                              · {{ c.percentage }}% · {{ c.commissionBasis === 1 ? t('Amount paid', 'المبلغ المدفوع') : t('Treatment value', 'قيمة العلاج') }}
                            }
                          </small>
                        </article>
                      }
                    </div>
                  }
                </section>
                <section class="panel">
                  <h2>
                    {{
                      compensations().length
                        ? t('Create successor rule', 'إنشاء قاعدة لاحقة')
                        : t('Create compensation rule', 'إنشاء قاعدة مستحقات')
                    }}
                  </h2>
                  <form class="form" [formGroup]="compForm" (ngSubmit)="saveCompensation()">
                    <label
                      >{{ t('Type', 'النوع')
                      }}<select formControlName="compensationType">
                        <option [ngValue]="1">{{ t('Fixed salary', 'راتب ثابت') }}</option>
                        <option [ngValue]="2">{{ t('Percentage', 'نسبة') }}</option>
                        <option [ngValue]="3">{{ t('Fixed + percentage', 'ثابت + نسبة') }}</option>
                        <option [ngValue]="4">{{ t('Daily rate + commission', 'يومية + نسبة') }}</option>
                      </select></label
                    ><label
                      >{{ compForm.controls.compensationType.value === 4
                        ? t('Daily rate (optional)', 'قيمة اليومية (اختياري)')
                        : t('Fixed amount', 'المبلغ الثابت')
                      }}<input type="number" min="0" step="0.01" formControlName="fixedAmount" /></label
                    ><label
                      >{{ t('Percentage', 'النسبة')
                      }}<input
                        type="number"
                        min="0"
                        max="100"
                        formControlName="percentage" /></label
                    ><label
                      >{{ t('Commission basis', 'طريقة حساب العمولة') }}
                      <select formControlName="commissionBasis">
                        <option [ngValue]="0">{{ t('Based on treatment value', 'على قيمة العلاج') }}</option>
                        <option [ngValue]="1">{{ t('Based on amount paid', 'على المبلغ المدفوع') }}</option>
                      </select></label
                    ><label
                      >{{ t('Effective from', 'ساري من')
                      }}<app-date-input
                        [label]="t('Effective from', 'ساري من')"
                        formControlName="effectiveFrom"
                      ></app-date-input></label
                    ><label
                      >{{ t('Effective to (optional)', 'ساري حتى (اختياري)')
                      }}<app-date-input
                        [label]="t('Effective to', 'ساري حتى')"
                        formControlName="effectiveTo"
                      ></app-date-input></label
                    ><button
                      class="primary"
                      [disabled]="
                        compForm.invalid ||
                        compensationLoading() ||
                        !!compensationError() ||
                        savingCompensation()
                      "
                    >
                      {{ t('Save new historical rule', 'حفظ قاعدة تاريخية جديدة') }}
                    </button>
                  </form>
                </section>
                <section class="panel form-panel">
                  <h2>{{ t('Approve work days', 'اعتماد أيام العمل') }}</h2>
                  <p>{{ t('Approve each day the doctor worked to record the daily rate in effect for that date.',
                    'اعتمد كل يوم عمل فعلي لتسجيل قيمة اليومية السارية في ذلك التاريخ.') }}</p>
                  <form class="form" (ngSubmit)="approveWorkDay()">
                    <app-date-input [label]="t('Work date', 'تاريخ العمل')" name="workDate"
                      [ngModel]="workDate()" (ngModelChange)="workDate.set($event)" />
                    <button type="submit" class="primary" [disabled]="!workDate() || savingWorkDay()">
                      {{ savingWorkDay() ? t('Saving…', 'جارٍ الحفظ…') : t('Approve day', 'اعتماد اليوم') }}
                    </button>
                  </form>
                  @if (workDayError()) { <p role="alert">{{ workDayError() }}</p> }
                  @if (workDaysLoading()) { <p role="status">{{ t('Loading…', 'جارٍ التحميل…') }}</p> }
                  @if (workDays().length) {
                    <h3>{{ t('Recent approved days', 'آخر أيام العمل المعتمدة') }}</h3>
                    <ul>
                      @for (day of workDays(); track day.workDate) {
                        <li><bdi>{{ day.workDate }}</bdi> · <bdi>{{ formatMoney(day.dailyRate, day.currency) }}</bdi></li>
                      }
                    </ul>
                  }
                </section>
              </div>
            }
          }
        }
      </section>
    }
  </div>`,
})
export class DoctorDetailsComponent implements OnInit {
  private api = inject(DoctorApiService);
  readonly auth = inject(AuthService);
  readonly i18n = inject(LocalizationService);
  private readonly routeId = inject(ActivatedRoute).snapshot.paramMap.get('id')!;
  readonly doctorId = input<string | null>(null);
  get id(): string { return this.doctorId() ?? this.routeId; }
  readonly doctor = signal<DoctorDetails | null>(null);
  readonly loading = signal(true);
  readonly error = signal('');
  readonly operationError = signal('');
  readonly scheduleError = signal('');
  readonly compensationError = signal('');
  readonly compensationLoading = signal(false);
  readonly savingSchedule = signal(false);
  readonly savingCompensation = signal(false);
  readonly success = signal(history.state?.success ?? '');
  readonly tab = signal<Tab>('profile');
  readonly periods = signal<SchedulePeriod[]>([]);
  readonly compensations = signal<Compensation[]>([]);
  readonly workDate = signal('');
  readonly workDays = signal<ApprovedDoctorWorkDay[]>([]);
  readonly workDayError = signal('');
  readonly savingWorkDay = signal(false);
  readonly workDaysLoading = signal(false);
  readonly scheduleLoading = signal(true);
  readonly tabs: { id: Tab; en: string; ar: string }[] = [
    { id: 'profile', en: 'Profile', ar: 'الملف' },
    { id: 'account', en: 'Account', ar: 'الحساب' },
    { id: 'schedule', en: 'Schedule', ar: 'الجدول' },
    { id: 'compensation', en: 'Compensation', ar: 'المستحقات' },
  ];
  readonly savingProfessional = signal(false);
  readonly professionalForm = inject(FormBuilder).nonNullable.group({ specialty: ['', Validators.required] });
  readonly compForm = inject(FormBuilder).nonNullable.group({
    compensationType: 1,
    commissionBasis: 0,
    fixedAmount: 0,
    percentage: 0,
    effectiveFrom: ['', Validators.required],
    effectiveTo: '',
  });
  ngOnInit(): void { this.load(); }
  sectionTitle() {
    const section = this.tabs.find((x) => x.id === this.tab())!;
    return this.t(section.en, section.ar);
  }
  load() {
    this.loading.set(true);
    this.error.set('');
    this.operationError.set('');
    this.api.doctor(this.id).subscribe({
      next: (d) => {
        this.doctor.set(d);
        this.professionalForm.reset({ specialty: d.specialization });
        this.loading.set(false);
        this.loadSchedule();
        if (d.canManageCompensation) {
          this.loadCompensation();
          this.loadWorkDays();
        }
      },
      error: () => {
        this.error.set(
          this.t('Doctor not found or access denied.', 'الطبيب غير موجود أو الوصول مرفوض.'),
        );
        this.loading.set(false);
      },
    });
  }
  loadSchedule() {
    this.scheduleLoading.set(true);
    this.scheduleError.set('');
    this.api.schedule(this.id).subscribe({
      next: (x) => {
        this.periods.set(x);
        this.scheduleLoading.set(false);
      },
      error: () => {
        this.scheduleLoading.set(false);
        this.scheduleError.set(
          this.t('Working periods could not be loaded.', 'تعذر تحميل فترات العمل.'),
        );
      },
    });
  }
  loadCompensation() {
    this.compensationLoading.set(true);
    this.compensationError.set('');
    this.api.compensation(this.id).subscribe({
      next: (x) => {
        this.compensations.set(x);
        this.compensationLoading.set(false);
      },
      error: () => {
        this.compensationLoading.set(false);
        this.compensationError.set(
          this.t('Compensation rules could not be loaded.', 'تعذر تحميل قواعد المستحقات.'),
        );
      },
    });
  }
  loadWorkDays() {
    this.workDaysLoading.set(true);
    this.api.approvedWorkDays(this.id).subscribe({
      next: days => { this.workDays.set(days); this.workDaysLoading.set(false); },
      error: () => {
        this.workDaysLoading.set(false);
        this.workDayError.set(this.t('Could not load approved work days.', 'تعذر تحميل أيام العمل المعتمدة.'));
      },
    });
  }
  approveWorkDay() {
    const date = this.workDate();
    if (!date || this.savingWorkDay()) return;
    this.savingWorkDay.set(true);
    this.workDayError.set('');
    this.api.approveWorkDay(this.id, date).subscribe({
      next: () => {
        this.savingWorkDay.set(false);
        this.workDate.set('');
        this.success.set(this.t('Work day approved.', 'تم اعتماد يوم العمل.'));
        this.loadWorkDays();
      },
      error: err => {
        this.savingWorkDay.set(false);
        this.workDayError.set(err.error?.errors?.workDate?.[0] ?? err.error?.detail ??
          this.t('Could not approve the work day.', 'تعذر اعتماد يوم العمل.'));
      },
    });
  }
  formatMoney(amount: number, currency: string) {
    return money(amount, currency, this.i18n.language());
  }
  setActive(active: boolean) {
    if (
      !confirm(
        this.t(
          active ? 'Activate this doctor?' : 'Deactivate this doctor?',
          active ? 'تنشيط هذا الطبيب؟' : 'إلغاء تنشيط هذا الطبيب؟',
        ),
      )
    )
      return;
    this.api.status(this.id, active).subscribe({
      next: () => {
        this.success.set(this.t('Doctor status updated.', 'تم تحديث حالة الطبيب.'));
        this.load();
      },
      error: () => this.failed(),
    });
  }
  archive() {
    if (
      !confirm(
        this.t(
          'Are you sure you want to delete/archive this doctor? All past financial records and patient treatment history will remain intact, but new appointments cannot be booked.',
          'هل أنت متأكد من حذف / أرشفة هذا الطبيب؟ ستبقى جميع السجلات المالية والطبية السابقة محفوظة، ولكن لن يمكن حجز مواعيد جديدة له.',
        ),
      )
    )
      return;
    this.api.archive(this.id).subscribe({
      next: () => {
        this.success.set(
          this.t(
            'Doctor archived and removed from active bookings.',
            'تمت أرشفة وحذف الطبيب بنجاح ومنع الحجوزات الجديدة له.',
          ),
        );
        this.load();
      },
      error: () => this.failed(),
    });
  }
  restore() {
    if (
      !confirm(
        this.t(
          'Are you sure you want to restore this doctor? They will become active again and available for appointment bookings.',
          'هل أنت متأكد من استرجاع هذا الطبيب؟ سيصبح نشطاً مجدداً ومتاحاً لحجز المواعيد.',
        ),
      )
    )
      return;
    this.api.restore(this.id).subscribe({
      next: () => {
        this.success.set(
          this.t(
            'Doctor restored successfully and is now active for appointments.',
            'تم استرجاع الطبيب بنجاح وأصبح متاحاً للمواعيد.',
          ),
        );
        this.load();
      },
      error: () => this.failed(),
    });
  }
  addPeriod() {
    this.periods.update((x) => [
      ...x,
      { dayOfWeek: 1, startTime: '09:00', endTime: '17:00', slotDurationMinutes: 30, breaks: [] },
    ]);
  }
  removePeriod(i: number) {
    this.periods.update((x) => x.filter((_, index) => index !== i));
  }
  addBreak(i: number) {
    this.periods.update((x) =>
      x.map((p, index) =>
        index === i ? { ...p, breaks: [...p.breaks, { startTime: '13:00', endTime: '14:00' }] } : p,
      ),
    );
  }
  removeBreak(i: number, j: number) {
    this.periods.update((x) =>
      x.map((p, index) =>
        index === i ? { ...p, breaks: p.breaks.filter((_, bi) => bi !== j) } : p,
      ),
    );
  }
  saveSchedule() {
    if (this.savingSchedule() || this.scheduleLoading() || this.scheduleError()) return;
    this.savingSchedule.set(true);
    this.operationError.set('');
    this.api.saveSchedule(this.id, this.periods()).subscribe({
      next: () => {
        this.savingSchedule.set(false);
        this.success.set(this.t('Schedule saved.', 'تم حفظ الجدول.'));
        this.loadSchedule();
      },
      error: () => {
        this.savingSchedule.set(false);
        this.failed();
      },
    });
  }
  saveProfessionalProfile(): void {
    const record = this.doctor();
    const specialization = this.professionalForm.controls.specialty.value.trim();
    if (!record || !specialization || this.savingProfessional()) return;
    this.savingProfessional.set(true);
    this.operationError.set('');
    this.api.update(this.id, {
      specialization, licenseNumber: record.licenseNumber, bio: record.bio,
      consultationDurationMinutes: record.consultationDurationMinutes,
    }).subscribe({
      next: () => {
        this.doctor.set({ ...record, specialization });
        this.success.set(this.t('Specialty saved.', 'تم حفظ التخصص.'));
        this.savingProfessional.set(false);
      },
      error: () => { this.savingProfessional.set(false); this.failed(); },
    });
  }

  saveCompensation() {
    if (
      this.compForm.invalid ||
      this.savingCompensation() ||
      this.compensationLoading() ||
      this.compensationError()
    )
      return;
    this.savingCompensation.set(true);
    this.operationError.set('');
    const x = this.compForm.getRawValue();
    const value = {
      compensationType: x.compensationType === 4 && !x.fixedAmount ? 2 : x.compensationType,
      commissionBasis: x.commissionBasis,
      fixedAmount: x.fixedAmount || undefined,
      percentage: x.percentage || undefined,
      effectiveFrom: x.effectiveFrom,
      effectiveTo: x.effectiveTo || undefined,
    };
    const request = this.compensations().length
      ? this.api.changeCompensation(this.id, value)
      : this.api.createCompensation(this.id, value);
    request.subscribe({
      next: () => {
        this.savingCompensation.set(false);
        this.success.set(
          this.t('Historical compensation rule saved.', 'تم حفظ قاعدة المستحقات التاريخية.'),
        );
        this.compForm.reset({
          compensationType: 1,
          commissionBasis: 0,
          fixedAmount: 0,
          percentage: 0,
          effectiveFrom: '',
          effectiveTo: '',
        });
        this.loadCompensation();
      },
      error: () => {
        this.savingCompensation.set(false);
        this.failed();
      },
    });
  }
  failed() {
    this.operationError.set(
      this.t(
        'The change was rejected. Check values and permissions.',
        'تم رفض التغيير. تحقق من القيم والصلاحيات.',
      ),
    );
  }
  status(x: number) {
    return x === 1
      ? this.t('Active', 'نشط')
      : x === 2
        ? this.t('Inactive', 'غير نشط')
        : this.t('Archived', 'مؤرشف');
  }
  compType(x: number) {
    if (x === 4) return this.t('Daily rate + commission', 'يومية + نسبة');
    return x === 1
      ? this.t('Fixed salary', 'راتب ثابت')
      : x === 2
        ? this.t('Percentage', 'نسبة')
        : this.t('Fixed + percentage', 'ثابت + نسبة');
  }
  t(en: string, ar: string) {
    return this.i18n.language() === 'en' ? en : ar;
  }
}

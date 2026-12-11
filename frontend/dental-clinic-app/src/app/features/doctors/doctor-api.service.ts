import { DoctorDues } from '../finance/finance-api.service';
import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable, map, shareReplay, tap } from 'rxjs';

export interface DoctorDirectoryItem {
  id: string;
  displayName: string;
  phone?: string;
  specialization: string;
  accountStatus: number;
  workingDays: number[];
  newPatients: number;
  followUps: number;
  totalVisits: number;
  dues?: DoctorDues;
}
export interface DoctorFinancialDetails {
  id: string;
  displayName: string;
  specialization: string;
  dues: DoctorDues;
  percentage?: number;
  commissionBasis?: number;
  dailyRate?: number;
}
export interface ApprovedDoctorWorkDay {
  workDate: string;
  dailyRate: number;
  currency: string;
}
export interface DoctorProfileInput {
  clinicUserId?: string;
  displayName?: string;
  phone?: string | null;
  specialization: string;
  licenseNumber?: string | null;
  bio?: string | null;
  consultationDurationMinutes: number;
}
export interface DoctorLookupItem {
  consultationDurationMinutes?: number;
  id: string;
  displayName: string;
  specialization: string;
}
export interface DoctorListItem {
  id: string;
  clinicUserId: string;
  displayName: string;
  email: string;
  phone?: string;
  specialization: string;
  licenseNumber?: string;
  status: number;
  createdAt: string;
}
export interface DoctorDetails extends DoctorListItem {
  accountStatus: number;
  bio?: string;
  consultationDurationMinutes: number;
  updatedAt: string;
  canManageSchedule: boolean;
  canManageCompensation: boolean;
}
export interface DoctorCandidate {
  clinicUserId: string;
  displayName: string;
  email: string;
  phone?: string;
}
export interface PagedDoctors {
  items: DoctorListItem[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}
export interface ScheduleBreak {
  id?: string;
  startTime: string;
  endTime: string;
}
export interface SchedulePeriod {
  id?: string;
  dayOfWeek: number;
  startTime: string;
  endTime: string;
  slotDurationMinutes: number;
  breaks: ScheduleBreak[];
}
export interface Compensation {
  id: string;
  compensationType: number;
  commissionBasis?: number;
  fixedAmount?: number;
  percentage?: number;
  effectiveFrom: string;
  effectiveTo?: string;
  createdAt: string;
  updatedAt: string;
}

import { AuthService } from '../../core/auth.service';

@Injectable({ providedIn: 'root' })
export class DoctorApiService {
  private readonly http = inject(HttpClient);
  private readonly auth = inject(AuthService);
  private cachedAll$: Observable<DoctorLookupItem[]> | null = null;

  constructor() {
    this.auth.onAuthReset$.subscribe(() => this.invalidateCache());
  }

  listAll(force = false): Observable<DoctorLookupItem[]> {
    if (!this.cachedAll$ || force) {
      this.cachedAll$ = this.http
        .get<DoctorLookupItem[]>('/api/doctors/lookup')
        .pipe(shareReplay({ bufferSize: 1, refCount: true }));
    }
    return this.cachedAll$;
  }

  invalidateCache() {
    this.cachedAll$ = null;
  }

  directory(month: string) {
    return this.http.get<{ month: string; items: DoctorDirectoryItem[] }>('/api/doctors/directory', {
      params: month ? { month } : {},
    });
  }
  dues(id: string) {
    return this.http.get<DoctorFinancialDetails>(`/api/doctors/${id}/dues`);
  }
  doctors(
    search: string,
    status: string,
    specialization: string,
    page: number = 1,
    pageSize: number = 50,
  ) {
    let params = new HttpParams().set('page', page).set('pageSize', pageSize);
    if (search) params = params.set('search', search);
    if (status) params = params.set('status', status);
    if (specialization) params = params.set('specialization', specialization);
    return this.http.get<PagedDoctors>('/api/doctors', { params });
  }
  doctor(id: string) {
    return this.http.get<DoctorDetails>(`/api/doctors/${id}`);
  }
  candidates() {
    return this.http.get<DoctorCandidate[]>('/api/doctors/candidates');
  }
  create(value: DoctorProfileInput) {
    return this.http
      .post<{ id: string }>('/api/doctors', value)
      .pipe(tap(() => this.invalidateCache()));
  }
  update(id: string, value: DoctorProfileInput) {
    return this.http.put<void>(`/api/doctors/${id}`, value).pipe(tap(() => this.invalidateCache()));
  }
  status(id: string, active: boolean) {
    return this.http
      .post<void>(`/api/doctors/${id}/${active ? 'activate' : 'deactivate'}`, {})
      .pipe(tap(() => this.invalidateCache()));
  }
  archive(id: string) {
    return this.http
      .post<void>(`/api/doctors/${id}/archive`, {})
      .pipe(tap(() => this.invalidateCache()));
  }
  restore(id: string) {
    return this.http
      .post<void>(`/api/doctors/${id}/restore`, {})
      .pipe(tap(() => this.invalidateCache()));
  }
  delete(id: string) {
    return this.http.delete<void>(`/api/doctors/${id}`).pipe(tap(() => this.invalidateCache()));
  }
  schedule(id: string) {
    return this.http.get<SchedulePeriod[]>(`/api/doctors/${id}/schedule`);
  }
  saveSchedule(id: string, periods: SchedulePeriod[]) {
    return this.http.put<void>(`/api/doctors/${id}/schedule`, { periods });
  }
  compensation(id: string) {
    return this.http.get<Compensation[]>(`/api/doctors/${id}/compensation`);
  }
  approvedWorkDays(id: string) {
    return this.http.get<ApprovedDoctorWorkDay[]>(`/api/doctors/${id}/compensation/work-days`);
  }
  approveWorkDay(id: string, workDate: string) {
    return this.http.put<void>(`/api/doctors/${id}/compensation/work-days/${encodeURIComponent(workDate)}`, {});
  }
  createCompensation(id: string, value: Omit<Compensation, 'id' | 'createdAt' | 'updatedAt'>) {
    return this.http.post<{ id: string }>(`/api/doctors/${id}/compensation`, value);
  }
  changeCompensation(id: string, value: Omit<Compensation, 'id' | 'createdAt' | 'updatedAt'>) {
    return this.http.post<{ id: string }>(`/api/doctors/${id}/compensation/change`, value);
  }
}

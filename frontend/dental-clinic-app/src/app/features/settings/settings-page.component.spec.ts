import { provideRouter } from '@angular/router';
import { ClinicThemeService, DEFAULT_CLINIC_THEME } from '../../core/clinic-theme.service';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { SettingsPageComponent } from './settings-page.component';
import { SettingsApiService } from '../../core/settings-api.service';
import { LocalizationService } from '../../core/localization.service';
import { AuthService } from '../../core/auth.service';
import { of } from 'rxjs';
import { signal } from '@angular/core';
import mockSettings from './settings-test-fixture.json';

describe('SettingsPageComponent', () => {
  let component: SettingsPageComponent;
  let fixture: ComponentFixture<SettingsPageComponent>;

  const mockSettingsApi = {
    getSettings: vi.fn().mockReturnValue(of(mockSettings)),
    getClinicHours: vi.fn().mockReturnValue(of([])),
    getClinicHolidays: vi.fn().mockReturnValue(of([])),
    getUserPreferences: vi.fn().mockReturnValue(of({ language: 'en', theme: 'Light', dateFormat: 'YYYY-MM-DD', timeFormat: '24h', startOfWeek: 0, defaultCalendarView: 'timeGridWeek' }))
  };

  const mockLocalizationService = {
    language: signal('en'),
    direction: signal('ltr')
  };

  const mockAuthService = {
    hasPermission: vi.fn().mockReturnValue(true)
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [SettingsPageComponent],
      providers: [
        provideRouter([]),
        { provide: ClinicThemeService, useValue: { load: () => of({ ...DEFAULT_CLINIC_THEME, canManage: true }) } },
        { provide: SettingsApiService, useValue: mockSettingsApi },
        { provide: LocalizationService, useValue: mockLocalizationService },
        { provide: AuthService, useValue: mockAuthService }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(SettingsPageComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create the component and load settings', () => {
    expect(component).toBeTruthy();
    expect(mockSettingsApi.getSettings).toHaveBeenCalled();
  });
});


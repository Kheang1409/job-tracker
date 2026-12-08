import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, Subject } from 'rxjs';
import { HomeComponent } from './home.component';
import { JobApplicationsDataService } from '../services/job-applications-data.service';
import { JobApplication } from '../classes/job-application';
import { JobApplicationChange, PagedResponse } from '../services/job-applications-data.service';

describe('HomeComponent', () => {
  let component: HomeComponent;
  let fixture: ComponentFixture<HomeComponent>;
  let service: jasmine.SpyObj<JobApplicationsDataService>;

  beforeEach(async () => {
    service = jasmine.createSpyObj<JobApplicationsDataService>(
      'JobApplicationsDataService',
      ['getAll', 'create', 'update', 'delete', 'connectToUpdates', 'disconnectFromUpdates'],
      { changes$: new Subject() }
    );
    const emptyResponse: PagedResponse<JobApplication> = { items: [], totalCount: 0, pageNumber: 1, pageSize: 20, totalPages: 0, hasPreviousPage: false, hasNextPage: false };
    service.getAll.and.returnValue(of(emptyResponse));

    await TestBed.configureTestingModule({
      imports: [HomeComponent],
      providers: [{ provide: JobApplicationsDataService, useValue: service }]
    }).compileComponents();

    fixture = TestBed.createComponent(HomeComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('creates an empty tracking dashboard', () => {
    expect(component).toBeTruthy();
    expect(component.applications).toEqual([]);
    expect(component.activeApplications.length).toBe(0);
  });

  it('creates an application through the API service', () => {
    const created = application('app-1', 'Acme Inc.', 'Applied');
    service.create.and.returnValue(of(created));
    component.newApplication.company = 'Acme Inc.';
    component.newApplication.role = 'Product Designer';

    component.addApplication();

    expect(component.applications.length).toBe(1);
    expect(component.applications[0].company).toBe('Acme Inc.');
    expect(service.create).toHaveBeenCalled();
  });

  it('calculates pipeline percentages from application statuses', () => {
    component.applications = [
      application('1', 'Acme', 'Interview'),
      application('2', 'Beta', 'Rejected'),
      application('3', 'Gamma', 'Applied')
    ];

    const interview = component.statusSummary.find(summary => summary.status === 'Interview');
    const rejected = component.statusSummary.find(summary => summary.status === 'Rejected');

    expect(interview?.count).toBe(1);
    expect(interview?.percent).toBe(33);
    expect(rejected?.count).toBe(1);
    expect(component.activeApplications.length).toBe(2);
  });

  it('applies real-time application updates without creating duplicates', () => {
    component.applications = [application('1', 'Acme', 'Applied')];
    const changes = service.changes$ as Subject<JobApplicationChange>;

    changes.next({ type: 'upsert', application: application('1', 'Acme', 'Interview') });
    changes.next({ type: 'upsert', application: application('2', 'Beta', 'Applied') });

    expect(component.applications.length).toBe(2);
    expect(component.applications.find(item => item.id === '1')?.status).toBe('Interview');

    changes.next({ type: 'delete', id: '1' });
    expect(component.applications.map(item => item.id)).toEqual(['2']);
  });

  it('returns six monthly activity points for the report chart', () => {
    expect(component.activityByMonth.length).toBe(6);
    expect(component.maxMonthlyApplications).toBe(1);
    expect(component.statusBarClass('Offer')).toBe('bar-offer');
  });
});

function application(id: string, company: string, status: JobApplication['status']): JobApplication {
  return {
    id, company, status, role: 'Engineer', source: 'LinkedIn', appliedOn: '2026-09-01',
    url: '', notes: '', reminderAt: null, createdAt: '2026-09-01T00:00:00Z', modifiedAt: '2026-09-01T00:00:00Z'
  };
}

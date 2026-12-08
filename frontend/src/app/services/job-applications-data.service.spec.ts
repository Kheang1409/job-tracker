import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { JobApplicationsDataService } from './job-applications-data.service';
import { JobApplicationRequest } from '../classes/job-application';

describe('JobApplicationsDataService', () => {
  let service: JobApplicationsDataService;
  let http: HttpTestingController;
  const request: JobApplicationRequest = {
    company: 'Acme', role: 'Engineer', source: 'LinkedIn', status: 'Applied',
    appliedOn: '2026-09-01', url: '', notes: '', reminderAt: null
  };

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    service = TestBed.inject(JobApplicationsDataService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('uses the authenticated job application endpoints', () => {
    service.getAll().subscribe();
    http.expectOne('/api/job-applications').flush([]);

    service.create(request).subscribe();
    const create = http.expectOne('/api/job-applications');
    expect(create.request.method).toBe('POST');
    expect(create.request.body).toEqual(request);
    create.flush({ id: '1', ...request });

    service.update('1', request).subscribe();
    const update = http.expectOne('/api/job-applications/1');
    expect(update.request.method).toBe('PUT');
    update.flush({ id: '1', ...request });

    service.delete('1').subscribe();
    const remove = http.expectOne('/api/job-applications/1');
    expect(remove.request.method).toBe('DELETE');
    remove.flush(null);
  });
});

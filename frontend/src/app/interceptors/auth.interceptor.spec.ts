import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { authInterceptor } from './auth.interceptor';

describe('authInterceptor', () => {
  let client: HttpClient;
  let http: HttpTestingController;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [provideHttpClient(withInterceptors([authInterceptor])), provideHttpClientTesting()]
    });
    client = TestBed.inject(HttpClient);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    localStorage.clear();
    http.verify();
  });

  it('does not send an Authorization header while logged out', () => {
    client.get('/api/test').subscribe();
    const request = http.expectOne('/api/test');
    expect(request.request.headers.has('Authorization')).toBeFalse();
    request.flush({});
  });

  it('adds the bearer token while logged in', () => {
    localStorage.setItem('authToken', 'jwt-token');
    client.get('/api/test').subscribe();
    const request = http.expectOne('/api/test');
    expect(request.request.headers.get('Authorization')).toBe('Bearer jwt-token');
    request.flush({});
  });
});

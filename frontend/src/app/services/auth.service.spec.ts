import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { AuthService } from './auth.service';

function token(payload: Record<string, unknown>): string {
  const encode = (value: object) => btoa(JSON.stringify(value)).replace(/=/g, '').replace(/\+/g, '-').replace(/\//g, '_');
  return `${encode({ alg: 'none', typ: 'JWT' })}.${encode(payload)}.signature`;
}

describe('AuthService', () => {
  let service: AuthService;
  let http: HttpTestingController;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [AuthService, provideHttpClient(), provideHttpClientTesting()]
    });
    service = TestBed.inject(AuthService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    localStorage.clear();
    http.verify();
  });

  it('starts logged out and publishes login state changes', () => {
    const states: boolean[] = [];
    service.loginState$.subscribe(state => states.push(state));

    service.setToken(token({ sub: 'user-1', exp: Math.floor(Date.now() / 1000) + 3600 }));

    expect(service.isLoggedIn()).toBeTrue();
    expect(service.userId()).toBe('user-1');
    expect(states).toEqual([false, true]);
  });

  it('clears expired tokens and logs out', () => {
    localStorage.setItem('authToken', token({ sub: 'user-1', exp: Math.floor(Date.now() / 1000) - 1 }));

    expect(service.isLoggedIn()).toBeFalse();
    expect(localStorage.getItem('authToken')).toBeNull();
  });

  it('posts login credentials to the backend auth endpoint', () => {
    service.login('user@example.com', 'password').subscribe();

    const request = http.expectOne('/api/auth/login');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ email: 'user@example.com', password: 'password' });
    request.flush({ token: 'server-token' });
  });

  it('posts email, otp, and password for password reset', () => {
    service.resetPassword('user@example.com', '123456', 'NewPassword1').subscribe();

    const request = http.expectOne('/api/auth/reset-password');
    expect(request.request.body).toEqual({ email: 'user@example.com', otp: '123456', password: 'NewPassword1' });
    request.flush(null);
  });

  it('handles malformed stored tokens without throwing', () => {
    localStorage.setItem('authToken', 'not-a-jwt');
    expect(service.isLoggedIn()).toBeFalse();
    expect(service.userId()).toBe('');
  });
});

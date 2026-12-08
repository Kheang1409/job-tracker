import { fakeAsync, TestBed, tick } from '@angular/core/testing';
import { ActivatedRoute, Router } from '@angular/router';
import { of } from 'rxjs';
import { AuthService } from '../services/auth.service';
import { ResetPasswordComponent } from './reset-password.component';

describe('ResetPasswordComponent', () => {
  it('redirects to login after a successful reset', fakeAsync(() => {
    const navigate = jasmine.createSpy('navigate').and.resolveTo(true);
    const resetPassword = jasmine.createSpy('resetPassword').and.returnValue(of(void 0));
    TestBed.configureTestingModule({
      imports: [ResetPasswordComponent],
      providers: [
        { provide: AuthService, useValue: { resetPassword } },
        { provide: Router, useValue: { navigate } },
        { provide: ActivatedRoute, useValue: { snapshot: { queryParamMap: { get: (key: string) => key === 'email' ? 'user@example.com' : '123456' } } } }
      ]
    });
    const fixture = TestBed.createComponent(ResetPasswordComponent);
    fixture.detectChanges();
    const component = fixture.componentInstance;
    component.resetPasswordForm.setValue({ otp: '123456', password: 'SecurePass', confirmPassword: 'SecurePass' });

    component.onSubmit();

    expect(resetPassword).toHaveBeenCalledWith('user@example.com', '123456', 'SecurePass');
    expect(component.successMessage).toContain('Password updated');
    tick(1200);
    expect(navigate).toHaveBeenCalledWith(['/login'], jasmine.any(Object));
    fixture.destroy();
  }));
});

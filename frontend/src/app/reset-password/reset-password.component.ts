import { Component, OnDestroy, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { AuthService } from '../services/auth.service';
import { Router, RouterModule } from '@angular/router';
import { ActivatedRoute } from '@angular/router';

@Component({
  selector: 'app-reset-password',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterModule],
  templateUrl: './reset-password.component.html',
  styleUrls: ['./reset-password.component.css']
})
export class ResetPasswordComponent implements OnInit, OnDestroy {
  resetPasswordForm: FormGroup;
  errorMessage: string | null = null;
  successMessage: string | null = null;
  submitting = false;
  email: string | null = null;
  token: string | null = null;
  showPassword = false;
  showConfirmPassword = false;

  private timeoutId: ReturnType<typeof setTimeout> | undefined;
  private redirectTimeoutId: ReturnType<typeof setTimeout> | undefined;
  private readonly TIMEOUT = 3 * 60 * 1000;
  private readonly REDIRECT_DELAY = 1200;

  constructor(
    private fb: FormBuilder,
    private _router: Router,
    private _authService: AuthService,
    private _route: ActivatedRoute
  ) {
    this.resetPasswordForm = this.fb.group({
      otp: ['', [Validators.required, Validators.pattern(/^\d{6}$/)]],
      password: ['', [Validators.required, Validators.minLength(6), Validators.pattern(/^(?=.*[a-z])(?=.*[A-Z]).{6,}$/)]],
      confirmPassword: ['', Validators.required]
    }, {
      validators: this.passwordsMatchValidator
    });
  }

  ngOnInit(): void {
    const email = this._route.snapshot.queryParamMap.get('email');
    const otp = this._route.snapshot.queryParamMap.get('otp');
    const navState = history.state;
    if ((!email || !otp) && (!navState?.email || !navState?.token)) {
      this._router.navigate(['/forgot-password']);
    } else {
      this.email = email || navState.email;
      this.token = otp || navState.token;
      this.resetPasswordForm.patchValue({ otp: this.token });
    }

    this.startInactivityTimeout();
  }

  startInactivityTimeout(): void {
    this.clearInactivityTimeout();

    this.timeoutId = setTimeout(() => {
      void this._router.navigate(['/forgot-password'], {
        state: { message: 'Your reset link expired. Please request a new one.' }
      });
    }, this.TIMEOUT);
  }

  clearInactivityTimeout(): void {
    if (this.timeoutId) {
      clearTimeout(this.timeoutId);
    }
  }

  ngOnDestroy(): void {
    this.clearInactivityTimeout();
    if (this.redirectTimeoutId) clearTimeout(this.redirectTimeoutId);
  }

  passwordsMatchValidator(form: FormGroup) {
    const password = form.get('password')?.value;
    const confirm = form.get('confirmPassword')?.value;
    return password === confirm ? null : { passwordMismatch: true };
  }

  onSubmit(): void {
    if (this.resetPasswordForm.invalid) {
      this.resetPasswordForm.markAllAsTouched();
      return;
    }

    this.submitting = true;
    this.errorMessage = null;
    this.successMessage = null;
    this._authService.resetPassword(
        this.email!,
        this.resetPasswordForm.value.otp,
        this.resetPasswordForm.value.password
      ).subscribe({
        next: () => {
          this.successMessage = 'Password updated. Taking you to sign in…';
          this.submitting = false;
          this.clearInactivityTimeout();
          this.resetPasswordForm.reset();
          this.redirectTimeoutId = setTimeout(() => {
            void this._router.navigate(['/login'], {
              state: { message: 'Password updated successfully. Sign in with your new password.' }
            });
          }, this.REDIRECT_DELAY);
        },
        error: (error) => {
          // console.error(error);
          this.errorMessage = error?.message || 'Failed to reset password. Please try again.';
          this.submitting = false;
        }
    });
  }

  togglePasswordVisibility(): void {
    this.showPassword = !this.showPassword;
  }

  toggleConfirmPasswordVisibility(): void {
    this.showConfirmPassword = !this.showConfirmPassword;
  }

  hasPasswordRequirement(requirement: 'length' | 'uppercase' | 'lowercase'): boolean {
    const password = this.resetPasswordForm.get('password')?.value ?? '';
    switch (requirement) {
      case 'length': return password.length >= 6;
      case 'uppercase': return /[A-Z]/.test(password);
      case 'lowercase': return /[a-z]/.test(password);
    }
  }
}

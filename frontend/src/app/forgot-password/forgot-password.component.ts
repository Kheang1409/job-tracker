import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { AuthService } from '../services/auth.service';

@Component({
  selector: 'app-forgot-password',
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './forgot-password.component.html',
  styleUrl: './forgot-password.component.css'
})
export class ForgotPasswordComponent {
  forgotPasswordForm: FormGroup;
  errorMessage: string | null = null;
  successMessage: string | null = null;
  submitting = false;

  constructor(
    private fb: FormBuilder, 
    private _authService: AuthService
  ) {
    this.forgotPasswordForm = this.fb.group({
      email: ['', [Validators.required, Validators.email]]
    });
  }

  onSubmit(): void {
    this.errorMessage = null;
    this.successMessage = null;

    if (this.forgotPasswordForm.valid) {
      this.submitting = true;
      this._authService.forgotPassword(this.forgotPasswordForm.value.email).subscribe({
        next: () => {
          this.successMessage = 'If an account exists, a reset link has been sent. Check your email.';
          this.submitting = false;
        },
        error: (error) => {
          this.errorMessage = error?.message || 'Failed to send reset link. Please try again.';
          this.submitting = false;
        }
      });
    } else {
      this.forgotPasswordForm.markAllAsTouched();
    }
  }
}

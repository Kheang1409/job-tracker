import { CommonModule } from '@angular/common';
import { Component, OnInit } from '@angular/core';
import { ActivatedRoute, RouterModule } from '@angular/router';
import { AuthService } from '../services/auth.service';

@Component({
  selector: 'app-verify-email',
  standalone: true,
  imports: [CommonModule, RouterModule],
  templateUrl: './verify-email.component.html'
})
export class VerifyEmailComponent implements OnInit {
  status: 'verifying' | 'success' | 'error' = 'verifying';
  message = 'Verifying your email address...';

  constructor(
    private readonly route: ActivatedRoute,
    private readonly authService: AuthService
  ) {}

  ngOnInit(): void {
    const email = this.route.snapshot.queryParamMap.get('email');
    const token = this.route.snapshot.queryParamMap.get('token');

    if (!email || !token) {
      this.status = 'error';
      this.message = 'This verification link is incomplete.';
      return;
    }

    this.authService.verifyEmail(email, token).subscribe({
      next: () => {
        this.status = 'success';
        this.message = 'Your email has been verified. You can now sign in.';
      },
      error: (error) => {
        this.status = 'error';
        this.message = error?.message || 'This verification link is invalid or has expired.';
      }
    });
  }
}

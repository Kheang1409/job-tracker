import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, Router, RouterModule } from '@angular/router';
import { AuthService } from '../services/auth.service';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ApiError } from '../untils/error-handler-utils';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [CommonModule, RouterModule, ReactiveFormsModule],
  templateUrl: './login.component.html',
  styleUrl: './login.component.css'
})
export class LoginComponent implements OnInit{

  loginForm = new FormGroup({
    email: new FormControl('', [Validators.required, Validators.email]),
    password: new FormControl('', Validators.required)
  });

  errorMessage: string | null = null;
  returnUrl: string | null = null;
  
  constructor(
    private _authService: AuthService,
    private _route: ActivatedRoute,
    private _router: Router
  ){

  }

  ngOnInit(): void {
    this.returnUrl = this._route.snapshot.queryParams['returnUrl'] || '/home';
  }

  login(){
    if (this.loginForm.invalid) {
      return;
    }
    this._authService.login(
      this.loginForm.value?.email || '',
      this.loginForm.value?.password || ''
    ).subscribe({
      next: (response) => {
        this._authService.setToken(response.token);
        this.errorMessage = null;  
      },
      error: (error) => {
        this.errorMessage = this.getLoginErrorMessage(error);
      },
      complete:() =>{
        if (this.errorMessage === null) {
          this._router.navigateByUrl(this.returnUrl!);
        }
      }
    });
  }

  private getLoginErrorMessage(error: unknown): string {
    if (error instanceof ApiError) {
      switch (error.code) {
        case 'email-not-verified':
          return 'Please verify your email before signing in.';
        case 'invalid-credentials':
          return 'The email or password is incorrect.';
        default:
          return error.message;
      }
    }

    return 'Unable to sign in. Please try again.';
  }
}

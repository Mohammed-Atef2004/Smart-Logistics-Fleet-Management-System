import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';
import { parseApiError } from '../../core/utils/error-parser';
import { AuthLayoutComponent } from './auth-layout.component';

@Component({
  selector: 'app-forgot-password',
  standalone: true,
  imports: [FormsModule, RouterLink, AuthLayoutComponent],
  template: `
    <app-auth-layout>
      <div class="auth-head">
        <h2>Reset your password</h2>
        <p>Enter your account email and we will send a password reset link.</p>
      </div>

      @if (errorMsg()) {
        <div class="alert alert-danger">{{ errorMsg() }}</div>
      }
      @if (successMsg()) {
        <div class="alert alert-success">{{ successMsg() }}</div>
      }

      <form (ngSubmit)="submit()" class="auth-form">
        <div class="form-field">
          <label for="email">Email Address</label>
          <input id="email" name="email" type="email" required [(ngModel)]="email" placeholder="you@company.com" />
        </div>

        <button type="submit" class="btn btn-primary full-btn" [disabled]="loading()">
          {{ loading() ? 'Sending...' : 'Send Reset Link' }}
        </button>
      </form>

      <div class="auth-foot">
        <a routerLink="/auth/login">Back to Sign In</a> ·
        <a routerLink="/auth/reset-password">Already have a token?</a>
      </div>
    </app-auth-layout>
  `,
  styles: [`
    .auth-head {
      margin-bottom: 20px;
      h2 { margin: 0 0 6px; font-size: 21px; font-weight: 700; }
      p { margin: 0; color: var(--text-secondary); font-size: 13.5px; }
    }
    .auth-form { display: flex; flex-direction: column; gap: 14px; }
    .full-btn { width: 100%; height: 40px; }
    .auth-foot { margin-top: 20px; text-align: center; font-size: 13px; color: var(--text-secondary); }
  `]
})
export class ForgotPasswordComponent {
  private readonly auth = inject(AuthService);

  email = '';
  readonly loading = signal(false);
  readonly errorMsg = signal('');
  readonly successMsg = signal('');

  submit(): void {
    this.errorMsg.set('');
    this.successMsg.set('');
    this.loading.set(true);

    this.auth.forgotPassword({ email: this.email.trim() }).subscribe({
      next: (msg) => {
        this.loading.set(false);
        this.successMsg.set(msg || 'If your email exists, a reset link has been sent.');
      },
      error: (err) => {
        this.loading.set(false);
        this.errorMsg.set(parseApiError(err));
      }
    });
  }
}

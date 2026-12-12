import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../services/auth.service';

@Component({
  selector: 'app-signup-page',
  imports: [CommonModule, FormsModule, RouterLink],
  templateUrl: './signup.component.html',
  styleUrl: './signup.component.css'
})
export class SignupComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected fullName = '';
  protected username = '';
  protected email = '';
  protected role: 'Editor' | 'Viewer' = 'Viewer';
  protected password = '';
  protected confirmPassword = '';
  protected readonly error = signal('');
  protected readonly showPassword = signal(false);
  protected readonly showConfirmPassword = signal(false);
  protected readonly submitting = signal(false);

  protected submit(): void {
    this.error.set('');

    const payload = {
      fullName: this.fullName.trim(),
      username: this.username.trim(),
      email: this.email.trim(),
      password: this.password,
      role: this.role
    };

    if (!payload.fullName || !payload.username || !payload.email || !payload.password) {
      this.error.set('All fields are required.');
      return;
    }

    if (payload.password.length < 6) {
      this.error.set('Password must be at least 6 characters.');
      return;
    }

    if (this.password !== this.confirmPassword) {
      this.error.set('Passwords do not match.');
      return;
    }

    this.submitting.set(true);
    this.auth.register(payload).subscribe({
      next: () => {
        this.submitting.set(false);
        this.router.navigateByUrl('/me');
      },
      error: (error: HttpErrorResponse) => {
        this.submitting.set(false);
        this.error.set(typeof error.error === 'string' ? error.error : 'Sign up failed. Please try again.');
      }
    });
  }

  protected togglePasswordVisibility(): void {
    this.showPassword.update((visible) => !visible);
  }

  protected toggleConfirmPasswordVisibility(): void {
    this.showConfirmPassword.update((visible) => !visible);
  }
}

import { CommonModule } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { AuthService } from '../../services/auth.service';

@Component({
  selector: 'app-login-page',
  imports: [CommonModule, FormsModule, RouterLink],
  templateUrl: './login.component.html',
  styleUrl: './login.component.css'
})
export class LoginComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  protected username = '';
  protected password = '';
  protected readonly error = signal('');
  protected readonly showPassword = signal(false);
  protected readonly submitting = signal(false);

  protected submit(): void {
    this.error.set('');
    this.submitting.set(false);

    const payload = {
      usernameOrEmail: this.username.trim(),
      password: this.password.trim()
    };

    if (!payload.usernameOrEmail || !payload.password) {
      this.error.set('Username/email and password required.');
      return;
    }

    this.submitting.set(true);
    this.auth.login(payload).subscribe({
      next: () => {
        const redirectTo = this.route.snapshot.queryParamMap.get('redirectTo') || '/';
        this.submitting.set(false);
        this.router.navigateByUrl(redirectTo);
      },
      error: (error: HttpErrorResponse) => {
        this.submitting.set(false);
        this.error.set(typeof error.error === 'string' ? error.error : 'Login failed. Please try again.');
      }
    });
  }

  protected togglePasswordVisibility(): void {
    this.showPassword.update((visible) => !visible);
  }
}

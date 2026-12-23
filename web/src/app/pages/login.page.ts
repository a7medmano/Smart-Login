import { Component, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../auth/auth.service';

@Component({
  selector: 'app-login',
  imports: [FormsModule, RouterLink],
  template: `
    <!-- Login card: the whole page is this form and the link to sign up. -->
    <div class="container my-5 w-75 text-center">
      <div class="w-75 m-auto p-5 bg-form">
        <h1>Smart Login System</h1>

        <div class="my-3">
          <input
            type="email"
            class="form-control text-light"
            placeholder="Enter your email"
            [ngModel]="email()"
            (ngModelChange)="email.set($event)"
            (keyup.enter)="submit()"
          />
        </div>

        <div class="my-3">
          <input
            type="password"
            class="form-control"
            placeholder="Enter your password"
            [ngModel]="password()"
            (ngModelChange)="password.set($event)"
            (keyup.enter)="submit()"
          />
        </div>

        <button
          id="btnLogin"
          type="submit"
          class="btn btn-outline-info my-3 w-100"
          [disabled]="busy()"
          (click)="submit()"
        >
          Login
        </button>

        @if (error()) {
          <p class="text-danger mb-0" role="alert">{{ error() }}</p>
        }

        <p class="text-light">
          Don’t have an account?
          <a routerLink="/signup" class="text-light text-decoration-none">Sign Up</a>
        </p>
      </div>
    </div>
  `,
})
export class LoginPage {
  readonly email = signal('');
  readonly password = signal('');
  readonly error = signal('');
  readonly busy = signal(false);

  constructor(
    private readonly auth: AuthService,
    private readonly router: Router,
  ) {}

  async submit(): Promise<void> {
    if (this.busy()) return;
    this.error.set('');
    if (!this.email().trim() || !this.password()) {
      this.error.set('Enter your email and password.');
      return;
    }
    this.busy.set(true);
    try {
      await this.auth.signIn(this.email().trim(), this.password());
      await this.router.navigate(['/home']);
    } catch (error) {
      this.error.set(AuthService.message(error));
    } finally {
      this.busy.set(false);
    }
  }
}

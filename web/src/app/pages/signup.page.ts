import { Component, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AuthService } from '../auth/auth.service';

/** The same rules the API applies, so the page can answer before a round trip. */
const NAME = /^[A-Z][a-z]{1,15}( [A-Z][a-z]{1,15}){0,2}$/;
const PASSWORD = /^(?=.*[0-9])(?=.*[!@#$%^&*])[a-zA-Z0-9!@#$%^&*]{6,16}$/;
const EMAIL = /^[^\s@]+@[^\s@]+\.[A-Za-z]{2,}$/;

@Component({
  selector: 'app-signup',
  imports: [FormsModule, RouterLink],
  template: `
    <!-- Sign-up card: the only block on this page. -->
    <div class="container my-5 w-75 text-center">
      <div class="w-75 m-auto p-5 bg-form">
        <h1>Smart Login System</h1>

        <div class="my-3">
          <input
            type="text"
            class="form-control text-light"
            placeholder="Enter your name"
            [ngModel]="name()"
            (ngModelChange)="name.set($event)"
          />
        </div>
        <div class="my-3">
          <input
            type="email"
            class="form-control text-light"
            placeholder="Enter your email"
            [ngModel]="email()"
            (ngModelChange)="email.set($event)"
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
          id="btnRegister"
          type="submit"
          class="btn btn-outline-info my-3 w-100"
          [disabled]="busy()"
          (click)="submit()"
        >
          Sign Up
        </button>
        <span class="" [class.text-danger]="failed()">{{ status() }}</span>

        <p class="text-light">
          Already have an account?
          <a routerLink="/" class="text-light text-decoration-none">Sign in</a>
        </p>
      </div>
    </div>
  `,
})
export class SignupPage {
  readonly name = signal('');
  readonly email = signal('');
  readonly password = signal('');
  readonly status = signal('');
  readonly failed = signal(false);
  readonly busy = signal(false);

  constructor(private readonly auth: AuthService) {}

  async submit(): Promise<void> {
    if (this.busy()) return;
    this.status.set('');
    this.failed.set(false);

    const name = this.name().trim();
    const email = this.email().trim();
    if (!NAME.test(name) || !EMAIL.test(email) || !PASSWORD.test(this.password())) {
      this.fail();
      return;
    }

    this.busy.set(true);
    try {
      await this.auth.signUp(name, email, this.password());
      this.name.set('');
      this.email.set('');
      this.password.set('');
      this.status.set('Success');
    } catch (error) {
      this.status.set(AuthService.message(error));
      this.failed.set(true);
    } finally {
      this.busy.set(false);
    }
  }

  private fail(): void {
    this.status.set('Invalid input');
    this.failed.set(true);
  }
}

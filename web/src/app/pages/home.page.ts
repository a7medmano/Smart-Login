import { Component, OnInit, signal } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../auth/auth.service';

@Component({
  selector: 'app-home',
  template: `
    <!-- Signed-in home: the only block on this page. -->
    <nav class="navbar navbar-expand-lg">
      <div class="container">
        <a class="navbar-brand text-light" href="#">SMART LOGIN</a>
        <button
          class="navbar-toggler"
          type="button"
          data-bs-toggle="collapse"
          data-bs-target="#navbarSupportedContent"
          aria-controls="navbarSupportedContent"
          aria-expanded="false"
          aria-label="Toggle navigation"
        >
          <span class="navbar-toggler-icon"></span>
        </button>
        <div class="collapse navbar-collapse justify-content-end" id="navbarSupportedContent">
          <button class="btn btn-outline-warning w-100 text-light" (click)="signOut()">
            Logout
          </button>
        </div>
      </div>
    </nav>

    <section class="d-flex justify-content-center align-items-center vh-100">
      <div class="container w-75 text-center my-5">
        <div class="w-75 m-auto p-5 bg-form">
          <h1 id="h1UserName">{{ greeting() }}</h1>
        </div>
      </div>
    </section>
  `,
})
export class HomePage implements OnInit {
  readonly greeting = signal('');

  constructor(
    private readonly auth: AuthService,
    private readonly router: Router,
  ) {}

  async ngOnInit(): Promise<void> {
    try {
      // The name comes from the API rather than from whatever the browser stored, so the page
      // proves the session is real instead of trusting a string anyone could edit.
      const account = await this.auth.loadAccount();
      this.greeting.set(`Welcome ${account.name}`);
    } catch {
      this.auth.signOut();
      await this.router.navigate(['/']);
    }
  }

  async signOut(): Promise<void> {
    this.auth.signOut();
    await this.router.navigate(['/']);
  }
}

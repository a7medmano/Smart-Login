import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../environments/environment';

export interface Account {
  id: string;
  name: string;
  email: string;
}

/** What the API says when a request fails, in the shape every one of these APIs uses. */
interface Problem {
  title?: string;
  detail?: string;
  errors?: Record<string, string[]>;
  /** The API's request id, written into every problem document it returns. */
  traceId?: string;
}

const TOKEN_KEY = 'smartlogin.token';

/**
 * Talks to `/api/auth` and holds the session: the token in local storage, the account in a signal.
 * A page reads `account()` and calls `loadAccount()` when it needs the truth from the API.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly base = `${environment.apiUrl}/api/auth`;
  /** The signed-in account, once it has been read back from the API. */
  readonly account = signal<Account | null>(null);

  constructor(private readonly http: HttpClient) {}

  /** The stored bearer token, or null when nobody is signed in. */
  get token(): string | null {
    return localStorage.getItem(TOKEN_KEY);
  }

  /**
   * Creates an account. It does not sign the person in; the page sends them to the form after.
   * @param name One to three capitalised words.
   * @param email The address; the API normalises it to lower case.
   * @param password Six to sixteen characters with a digit and one symbol.
   * @returns The created account.
   * @throws An `HttpErrorResponse` carrying the API's problem document, whose `errors` map names
   * the fields to mark.
   */
  signUp(name: string, email: string, password: string): Promise<Account> {
    return firstValueFrom(
      this.http.post<Account>(`${this.base}/register`, { name, email, password }),
    );
  }

  /**
   * Signs in and stores the token.
   * @param email The address as typed.
   * @param password The plain password.
   * @returns The signed-in account.
   * @throws An `HttpErrorResponse` with a 401 when the pair is wrong; the API does not say which half.
   */
  async signIn(email: string, password: string): Promise<Account> {
    const answer = await firstValueFrom(
      this.http.post<{ token: string; expiresAt: string; user: Account }>(`${this.base}/login`, {
        email,
        password,
      }),
    );
    localStorage.setItem(TOKEN_KEY, answer.token);
    this.account.set(answer.user);
    return answer.user;
  }

  /** Reads the account the token names, so a page shows a real session and not a stale string. */
  async loadAccount(): Promise<Account> {
    const token = this.token;
    if (!token) throw new Error('Not signed in.');
    const account = await firstValueFrom(
      this.http.get<Account>(`${this.base}/me`, {
        headers: { Authorization: `Bearer ${token}` },
      }),
    );
    this.account.set(account);
    return account;
  }

  /** Forgets the token and the account. The API has no revocation yet, so the token stays valid until it expires. */
  signOut(): void {
    localStorage.removeItem(TOKEN_KEY);
    this.account.set(null);
  }

  /**
   * The reference a person can quote: the API's request id, read from the X-Request-Id header, or
   * from the problem document's traceId when a proxy has dropped the header. Both are the value the
   * API logged, so one quote finds one log line.
   */
  static reference(error: unknown): string | null {
    if (!(error instanceof HttpErrorResponse)) return null;
    const header = error.headers?.get('X-Request-Id');
    if (header) return header;
    const problem = error.error as Problem | null;
    return problem?.traceId || null;
  }

  /** Turns a failed response into one sentence a person can act on, ending with the reference. */
  static message(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      const problem = error.error as Problem | null;
      const reference = AuthService.reference(error);
      // One console line with the same id, so the tab and the API's log meet on one string.
      console.warn(`[auth] ${error.status} ${error.url ?? ''} reference=${reference ?? 'none'}`);

      const suffix = reference ? ` (ref ${reference})` : '';
      if (problem?.errors) {
        const first = Object.values(problem.errors)[0];
        if (first?.length) return first[0] + suffix;
      }
      if (problem?.detail) return problem.detail + suffix;
      if (error.status === 0) return 'The server could not be reached. Try again.';
      return `The server answered ${error.status}. Try again.${suffix}`;
    }
    return 'Something went wrong. Try again.';
  }
}

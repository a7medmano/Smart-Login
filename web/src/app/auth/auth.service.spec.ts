import { HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { AuthService } from './auth.service';

const failure = (init: { status?: number; body?: unknown; requestId?: string; traceId?: string }) => {
  const headers = new HttpHeaders(init.requestId ? { 'X-Request-Id': init.requestId } : {});
  const body = init.traceId ? { detail: 'Nope', traceId: init.traceId } : init.body;
  return new HttpErrorResponse({ status: init.status ?? 500, error: body, headers, url: '/api/auth/login' });
};

describe('AuthService.reference', () => {
  it('takes the request id from the header', () => {
    expect(AuthService.reference(failure({ requestId: 'req-abc-123' }))).toBe('req-abc-123');
  });

  it('falls back to the problem document when the header is gone', () => {
    expect(AuthService.reference(failure({ traceId: '0HNPROBLEM' }))).toBe('0HNPROBLEM');
  });

  it('prefers the header when both are present', () => {
    expect(AuthService.reference(failure({ requestId: 'req-header', traceId: '0HNBODY' }))).toBe('req-header');
  });

  it('is null when the failure carries no id at all', () => {
    expect(AuthService.reference(failure({ body: { detail: 'Nope' } }))).toBeNull();
    expect(AuthService.reference(new Error('not an http failure'))).toBeNull();
  });
});

describe('AuthService.message', () => {
  it('ends the sentence a person reads with the reference they can quote', () => {
    const text = AuthService.message(failure({ status: 401, body: { detail: 'Wrong email or password.' }, requestId: 'req-9f2c' }));
    expect(text).toBe('Wrong email or password. (ref req-9f2c)');
  });

  it('says nothing about a reference when there is none', () => {
    const text = AuthService.message(failure({ status: 500, body: { detail: 'Boom' } }));
    expect(text).toBe('Boom');
  });

  it('keeps the field error first, because that is what the person has to fix', () => {
    const text = AuthService.message(failure({
      status: 400,
      body: { errors: { password: ['Use six to sixteen characters.'] } },
      requestId: 'req-field-1'
    }));
    expect(text).toBe('Use six to sixteen characters. (ref req-field-1)');
  });

  it('logs one line carrying the same id', () => {
    const warn = vi.spyOn(console, 'warn').mockImplementation(() => {});
    AuthService.message(failure({ status: 500, body: { detail: 'Boom' }, requestId: 'req-9f2c' }));
    expect(warn).toHaveBeenCalledTimes(1);
    expect(String(warn.mock.calls[0][0])).toContain('reference=req-9f2c');
    warn.mockRestore();
  });
});

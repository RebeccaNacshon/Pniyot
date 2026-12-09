import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import {
  ActivatedRouteSnapshot,
  Router,
  RouterStateSnapshot,
  provideRouter,
} from '@angular/router';
import { authGuard } from './auth.guard';
import { authInterceptor } from './auth.interceptor';
import { AuthService } from './auth-service';

describe('Login and token', () => {
  let http: HttpClient;
  let backend: HttpTestingController;
  let auth: AuthService;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'login', children: [] }]),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpClient);
    backend = TestBed.inject(HttpTestingController);
    auth = TestBed.inject(AuthService);
  });

  afterEach(() => backend.verify());

  function signIn(expiresAt = new Date(Date.now() + 60_000).toISOString()): void {
    auth.login('dana', 'secret').subscribe();
    backend.expectOne('/api/v1/auth/login').flush({
      accessToken: 'token-1',
      expiresAt,
      userName: 'dana',
      displayName: 'Dana Levi',
    });
  }

  it('sends the token with every call after signing in', () => {
    signIn();

    http.get('/api/v1/requests').subscribe();
    const call = backend.expectOne('/api/v1/requests');

    expect(call.request.headers.get('Authorization')).toBe('Bearer token-1');
    expect(auth.user()).toBe('Dana Levi');
    call.flush([]);
  });

  it('does not send the token to another address', () => {
    signIn();

    http.get('https://fonts.example.com/font.css').subscribe();
    const call = backend.expectOne('https://fonts.example.com/font.css');

    expect(call.request.headers.has('Authorization')).toBe(false);
    call.flush('');
  });

  it('signs out when the server rejects the token', () => {
    signIn();

    http.get('/api/v1/requests').subscribe({ error: () => undefined });
    backend.expectOne('/api/v1/requests').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(auth.isLoggedIn()).toBe(false);
    expect(localStorage.getItem('pniyot.session')).toBeNull();
  });

  it('goes to the login page once when several calls are rejected together', () => {
    signIn();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate');

    http.get('/api/v1/requests').subscribe({ error: () => undefined });
    http.get('/api/v1/requests/summary').subscribe({ error: () => undefined });
    backend.expectOne('/api/v1/requests').flush(null, { status: 401, statusText: 'Unauthorized' });
    backend
      .expectOne('/api/v1/requests/summary')
      .flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(navigate).toHaveBeenCalledTimes(1);
  });

  it('sends a signed-out user to the login page', () => {
    const result = TestBed.runInInjectionContext(() =>
      authGuard({} as ActivatedRouteSnapshot, { url: '/requests' } as RouterStateSnapshot),
    );

    expect(TestBed.inject(Router).serializeUrl(result as never)).toBe(
      '/login?returnUrl=%2Frequests',
    );
  });

  it('treats an expired session as signed out', () => {
    signIn(new Date(Date.now() - 1000).toISOString());

    expect(auth.isLoggedIn()).toBe(false);
  });
});

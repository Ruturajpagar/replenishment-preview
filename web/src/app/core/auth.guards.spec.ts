import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, Router, RouterStateSnapshot, UrlTree, provideRouter } from '@angular/router';
import { adminGuard, authGuard } from './auth.guards';
import { AuthService } from './auth.service';

describe('Route guards', () => {
  let http: HttpTestingController;
  let router: Router;

  const runGuard = (guard: typeof authGuard, url = '/runs') =>
    TestBed.runInInjectionContext(() => guard({} as ActivatedRouteSnapshot, { url } as RouterStateSnapshot));

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
  });

  afterEach(() => http.verify());

  it('sends a signed-out user to login with the page to return to', async () => {
    const result = runGuard(authGuard) as Promise<boolean | UrlTree>;
    http.expectOne('/api/auth/me').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(router.serializeUrl((await result) as UrlTree)).toBe('/login?returnUrl=%2Fruns');
  });

  it('lets a user with a valid session in', async () => {
    const result = runGuard(authGuard) as Promise<boolean | UrlTree>;
    http.expectOne('/api/auth/me').flush({ email: 'admin@test.local', roles: ['Admin'] });

    expect(await result).toBe(true);
  });

  it('sends a Viewer to the no-access page and lets an Admin through', async () => {
    const auth = TestBed.inject(AuthService);

    const viewerLogin = auth.login('viewer@test.local', 'x');
    http.expectOne('/api/auth/login').flush({ email: 'viewer@test.local', roles: ['Viewer'] });
    await viewerLogin;
    expect(router.serializeUrl(runGuard(adminGuard) as UrlTree)).toBe('/no-access');

    const adminLogin = auth.login('admin@test.local', 'x');
    http.expectOne('/api/auth/login').flush({ email: 'admin@test.local', roles: ['Admin'] });
    await adminLogin;
    expect(runGuard(adminGuard)).toBe(true);
  });
});

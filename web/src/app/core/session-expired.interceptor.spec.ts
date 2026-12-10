import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { sessionExpiredInterceptor } from './session-expired.interceptor';

describe('Session expired interceptor', () => {
  let http: HttpTestingController;
  let client: HttpClient;
  let navigate: ReturnType<typeof vi.spyOn>;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(withInterceptors([sessionExpiredInterceptor])), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
    client = TestBed.inject(HttpClient);
    navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
  });

  it('sends the user to login with the expired message when an API call returns 401', () => {
    client.get('/api/runs').subscribe({ error: () => undefined });
    http.expectOne('/api/runs').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(navigate).toHaveBeenCalledWith(['/login'], { queryParams: { expired: true, returnUrl: '/' } });
  });

  it('leaves a failed login alone', () => {
    client.post('/api/auth/login', {}).subscribe({ error: () => undefined });
    http.expectOne('/api/auth/login').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(navigate).not.toHaveBeenCalled();
  });

  it('does not redirect on other errors such as 404', () => {
    client.get('/api/runs/R-999').subscribe({ error: () => undefined });
    http.expectOne('/api/runs/R-999').flush(null, { status: 404, statusText: 'Not Found' });

    expect(navigate).not.toHaveBeenCalled();
  });
});

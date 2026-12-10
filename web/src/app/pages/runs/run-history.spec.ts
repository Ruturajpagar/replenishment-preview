import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { RunHistory } from './run-history';

describe('Run history page', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideRouter([{ path: 'runs', component: RunHistory }]), provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
  });

  it('asks for the page in the URL and lists the runs', async () => {
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/runs?page=2');

    const request = http.expectOne((r) => r.url === '/api/runs');
    expect(request.request.params.get('page')).toBe('2');
    expect(request.request.params.get('pageSize')).toBe('10');
    request.flush({ items: [{ runCode: 'R-101', runDate: '2026-09-13', totalAllocatedUnits: 1 }], page: 2, pageSize: 10, totalCount: 11, totalPages: 2 });
    harness.detectChanges();
    const page = harness.routeNativeElement as HTMLElement;

    expect(page.querySelector('tbody a')?.textContent).toContain('R-101');
    expect(page.textContent).toContain('Page 2 of 2');
  });

  it('shows the empty state when there are no runs', async () => {
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/runs');

    http.expectOne((r) => r.url === '/api/runs').flush({ items: [], page: 1, pageSize: 10, totalCount: 0, totalPages: 0 });
    harness.detectChanges();

    expect((harness.routeNativeElement as HTMLElement).textContent).toContain('No allocation runs yet.');
  });
});

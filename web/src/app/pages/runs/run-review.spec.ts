import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { RunReview } from './run-review';

describe('Run review page', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideRouter([{ path: 'runs/:runCode', component: RunReview }]), provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
  });

  it('shows the run totals and its gaps', async () => {
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/runs/R-102');

    http.expectOne((request) => request.url === '/api/runs/R-102').flush({
      runCode: 'R-102', runDate: '2026-09-14', gapCount: 3, totalShortfall: 11, totalAllocatedUnits: 5, totalRemainingUnits: 6,
      filledCount: 1, partiallyFilledCount: 1, unfilledCount: 1, exceptionCount: 2, exceptionsOnly: false,
      gaps: [
        { gapCode: 'G-01', storeCode: 'A', brand: 'X', productType: 'Frames', shortfall: 5, allocatedUnits: 3, remainingUnits: 2, status: 'PartiallyFilled', isException: true },
      ],
    });
    harness.detectChanges();
    const page = harness.routeNativeElement as HTMLElement;

    expect(page.querySelector('h2')?.textContent).toContain('Run R-102');
    expect(page.textContent).toContain('5 of 11 units allocated');
    expect(page.querySelector('tbody tr')?.textContent).toContain('Partially filled');
  });

  it('says when the run does not exist', async () => {
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/runs/R-999');

    http.expectOne((request) => request.url === '/api/runs/R-999').flush(
      { title: "Run 'R-999' was not found.", status: 404, correlationId: 'abc-123' },
      { status: 404, statusText: 'Not Found' },
    );
    harness.detectChanges();
    const alert = (harness.routeNativeElement as HTMLElement).querySelector('[role="alert"]');

    expect(alert?.textContent).toContain('Run R-999 was not found.');
    expect(alert?.textContent).toContain('abc-123');
  });
});

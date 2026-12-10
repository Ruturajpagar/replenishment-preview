import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Preview } from './preview';

describe('Preview page', () => {
  let http: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Preview],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('sends the form to the API and shows the result (brief example: breadth stops an unfinished gap)', async () => {
    const fixture = TestBed.createComponent(Preview);
    await fixture.whenStable();
    const page = fixture.nativeElement as HTMLElement;

    (page.querySelector('button[type="submit"]') as HTMLButtonElement).click();

    const request = http.expectOne('/api/preview');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({
      remainingShortfall: 5,
      earlierAllocations: [],
      warehouseStock: [
        { sku: 'A', units: 3 },
        { sku: 'B', units: 3 },
        { sku: 'C', units: 3 },
      ],
    });

    request.flush({
      newAllocations: [
        { sku: 'A', units: 1 },
        { sku: 'B', units: 1 },
        { sku: 'C', units: 1 },
      ],
      totalNewUnits: 3,
      unitsStillNeeded: 2,
      stopReason: 'BreadthLimit',
    });
    await fixture.whenStable();

    const rows = Array.from(page.querySelectorAll('tbody tr')).map((row) =>
      Array.from(row.querySelectorAll('td')).map((cell) => cell.textContent?.trim()),
    );
    expect(rows).toEqual([['A', '1'], ['B', '1'], ['C', '1']]);
    expect(page.textContent).toContain('85% distinct SKUs');
  });

  it('shows the API validation errors next to the fields', async () => {
    const fixture = TestBed.createComponent(Preview);
    await fixture.whenStable();
    const page = fixture.nativeElement as HTMLElement;

    (page.querySelector('button[type="submit"]') as HTMLButtonElement).click();

    http.expectOne('/api/preview').flush(
      { title: 'One or more validation errors occurred.', status: 400, errors: { 'warehouseStock[1].sku': ['SKU B is listed more than once.'] } },
      { status: 400, statusText: 'Bad Request' },
    );
    await fixture.whenStable();

    expect(page.querySelector('.field-error')?.textContent).toContain('SKU B is listed more than once.');
    expect(page.querySelector('[role="alert"]')?.textContent).toContain('Please fix the highlighted fields.');
  });
});

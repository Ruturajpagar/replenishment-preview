import { DatePipe } from '@angular/common';
import { Component, OnInit, signal } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ApiError } from '../../core/api-error';
import { GapStatus, RunReview as RunReviewData, RunsService } from '../../core/runs.service';

/** One run's gaps with whole-run totals. The exceptions filter is kept in the URL (?exceptionsOnly=true). */
@Component({
  selector: 'app-run-review',
  imports: [RouterLink, DatePipe],
  templateUrl: './run-review.html',
})
export class RunReview implements OnInit {
  private readonly runsService: RunsService;
  private readonly route: ActivatedRoute;
  private readonly router: Router;

  readonly runCode = signal('');
  readonly exceptionsOnly = signal(false);
  readonly loading = signal(true);
  readonly error = signal<ApiError | null>(null);
  readonly review = signal<RunReviewData | null>(null);

  constructor(runsService: RunsService, route: ActivatedRoute, router: Router) {
    this.runsService = runsService;
    this.route = route;
    this.router = router;
  }

  ngOnInit(): void {
    this.exceptionsOnly.set(this.route.snapshot.queryParamMap.get('exceptionsOnly') === 'true');
    this.route.paramMap.subscribe((params) => {
      this.runCode.set(params.get('runCode') ?? '');
      this.load();
    });
    this.route.queryParamMap.subscribe((params) => {
      const exceptionsOnly = params.get('exceptionsOnly') === 'true';
      if (exceptionsOnly !== this.exceptionsOnly()) {
        this.exceptionsOnly.set(exceptionsOnly);
        this.load();
      }
    });
  }

  setExceptionsOnly(value: boolean): void {
    void this.router.navigate([], { queryParams: { exceptionsOnly: value || null } });
  }

  /** Share of the shortfall covered, for the fill bars (capped at 100%). */
  percent(allocated: number, shortfall: number): number {
    return shortfall === 0 ? 100 : Math.min(100, (allocated / shortfall) * 100);
  }

  statusLabel(status: GapStatus): string {
    return status === 'PartiallyFilled' ? 'Partially filled' : status;
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);

    this.runsService.getReview(this.runCode(), this.exceptionsOnly()).subscribe({
      next: (review) => {
        this.review.set(review);
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.review.set(null);
        this.error.set(ApiError.from(error));
        this.loading.set(false);
      },
    });
  }
}

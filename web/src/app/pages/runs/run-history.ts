import { DatePipe } from '@angular/common';
import { Component, OnInit, signal } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ApiError } from '../../core/api-error';
import { PagedResult, RunSummary, RunsService } from '../../core/runs.service';

/** Paged list of allocation runs, newest first. The page number is kept in the URL (?page=2). */
@Component({
  selector: 'app-run-history',
  imports: [RouterLink, DatePipe],
  templateUrl: './run-history.html',
})
export class RunHistory implements OnInit {
  private static readonly PageSize = 10;

  private readonly runsService: RunsService;
  private readonly route: ActivatedRoute;
  private readonly router: Router;

  readonly loading = signal(true);
  readonly error = signal<ApiError | null>(null);
  readonly result = signal<PagedResult<RunSummary> | null>(null);

  constructor(runsService: RunsService, route: ActivatedRoute, router: Router) {
    this.runsService = runsService;
    this.route = route;
    this.router = router;
  }

  ngOnInit(): void {
    this.route.queryParamMap.subscribe((params) => {
      const page = Number(params.get('page') ?? '1');
      this.load(Number.isInteger(page) && page > 0 ? page : 1);
    });
  }

  goToPage(page: number): void {
    void this.router.navigate([], { queryParams: { page } });
  }

  reload(): void {
    this.load(this.result()?.page ?? 1);
  }

  private load(page: number): void {
    this.loading.set(true);
    this.error.set(null);

    this.runsService.getHistory(page, RunHistory.PageSize).subscribe({
      next: (result) => {
        this.result.set(result);
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.error.set(ApiError.from(error));
        this.loading.set(false);
      },
    });
  }
}

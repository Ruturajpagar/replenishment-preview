import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface RunSummary {
  runCode: string;
  runDate: string;
  totalAllocatedUnits: number;
}

export type GapStatus = 'Filled' | 'PartiallyFilled' | 'Unfilled';

export interface GapRow {
  gapCode: string;
  storeCode: string;
  brand: string;
  productType: string;
  shortfall: number;
  allocatedUnits: number;
  remainingUnits: number;
  status: GapStatus;
  isException: boolean;
}

export interface RunReview {
  runCode: string;
  runDate: string;
  gapCount: number;
  totalShortfall: number;
  totalAllocatedUnits: number;
  totalRemainingUnits: number;
  filledCount: number;
  partiallyFilledCount: number;
  unfilledCount: number;
  exceptionCount: number;
  exceptionsOnly: boolean;
  gaps: GapRow[];
}

/** Calls the run history and run review endpoints. */
@Injectable({ providedIn: 'root' })
export class RunsService {
  private readonly http: HttpClient;

  constructor(http: HttpClient) {
    this.http = http;
  }

  getHistory(page: number, pageSize: number): Observable<PagedResult<RunSummary>> {
    const params = new HttpParams().set('page', page).set('pageSize', pageSize);
    return this.http.get<PagedResult<RunSummary>>('/api/runs', { params });
  }

  getReview(runCode: string, exceptionsOnly: boolean): Observable<RunReview> {
    const params = new HttpParams().set('exceptionsOnly', exceptionsOnly);
    return this.http.get<RunReview>(`/api/runs/${encodeURIComponent(runCode)}`, { params });
  }
}

import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';

export interface SkuQuantity {
  sku: string;
  units: number | null;
}

export interface PreviewRequest {
  remainingShortfall: number | null;
  earlierAllocations: SkuQuantity[];
  warehouseStock: SkuQuantity[];
}

export type PreviewStopReason = 'NoEligibleSku' | 'BreadthLimit';

export interface PreviewResult {
  newAllocations: { sku: string; units: number }[];
  totalNewUnits: number;
  unitsStillNeeded: number;
  stopReason: PreviewStopReason | null;
}

/** Calls the preview calculation. Nothing is saved by the API. */
@Injectable({ providedIn: 'root' })
export class PreviewService {
  private readonly http: HttpClient;

  constructor(http: HttpClient) {
    this.http = http;
  }

  preview(request: PreviewRequest): Observable<PreviewResult> {
    return this.http.post<PreviewResult>('/api/preview', request);
  }
}

import { Component, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiError } from '../../core/api-error';
import { PreviewResult, PreviewService, PreviewStopReason, SkuQuantity } from '../../core/preview.service';

/**
 * Replenishment preview: enter the shortfall, what the store already has and the ranked warehouse stock,
 * and see which SKUs would be sent. Validation is done by the API; its field errors are shown next to each field.
 */
@Component({
  selector: 'app-preview',
  imports: [FormsModule],
  templateUrl: './preview.html',
})
export class Preview {
  private readonly previewService: PreviewService;

  remainingShortfall: number | null = 5;
  earlierAllocations: SkuQuantity[] = [];
  warehouseStock: SkuQuantity[] = [
    { sku: 'A', units: 3 },
    { sku: 'B', units: 3 },
    { sku: 'C', units: 3 },
  ];

  readonly submitting = signal(false);
  readonly result = signal<PreviewResult | null>(null);
  readonly error = signal<ApiError | null>(null);

  constructor(previewService: PreviewService) {
    this.previewService = previewService;
  }

  addRow(list: SkuQuantity[]): void {
    list.push({ sku: '', units: null });
  }

  removeRow(list: SkuQuantity[], index: number): void {
    list.splice(index, 1);
  }

  /** Field errors from the API, e.g. errorsFor('warehouseStock[1].sku'). */
  errorsFor(field: string): string[] {
    return this.error()?.fieldErrors[field] ?? [];
  }

  stopReasonText(reason: PreviewStopReason | null): string {
    switch (reason) {
      case 'BreadthLimit':
        return 'Stopped: another unit would take the store below 85% distinct SKUs.';
      case 'NoEligibleSku':
        return 'Stopped: no warehouse SKU has stock left under the 2-units-per-SKU limit.';
      default:
        return 'The whole shortfall can be filled.';
    }
  }

  submit(): void {
    this.submitting.set(true);
    this.error.set(null);
    this.result.set(null);

    this.previewService
      .preview({
        remainingShortfall: this.remainingShortfall,
        earlierAllocations: this.earlierAllocations.map((row) => ({ sku: row.sku.trim(), units: row.units })),
        warehouseStock: this.warehouseStock.map((row) => ({ sku: row.sku.trim(), units: row.units })),
      })
      .subscribe({
        next: (result) => {
          this.result.set(result);
          this.submitting.set(false);
        },
        error: (error: unknown) => {
          this.error.set(ApiError.from(error));
          this.submitting.set(false);
        },
      });
  }
}

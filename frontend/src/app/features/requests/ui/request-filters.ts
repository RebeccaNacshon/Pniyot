import { ChangeDetectionStrategy, Component, effect, input, output } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatDatepickerIntl, MatDatepickerModule } from '@angular/material/datepicker';
import { HebrewDatepickerIntl } from '../../../core/hebrew-datepicker-intl';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import {
  REQUEST_PRIORITIES,
  REQUEST_STATUSES,
  RequestPriority,
  RequestStatus,
} from '../../../api/models';
import { LabelPipe } from '../../../shared/labels';
import { RequestQuery } from '../data-access/request-query';

export type FilterChange = Partial<
  Pick<
    RequestQuery,
    'status' | 'priority' | 'organizationName' | 'assignedTo' | 'createdFrom' | 'createdTo'
  >
>;

@Component({
  selector: 'app-request-filters',
  imports: [
    ReactiveFormsModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatDatepickerModule,
    MatButtonModule,
    MatIconModule,
    LabelPipe,
  ],
  providers: [{ provide: MatDatepickerIntl, useClass: HebrewDatepickerIntl }],
  templateUrl: './request-filters.html',
  styleUrl: './request-filters.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RequestFilters {
  readonly query = input.required<RequestQuery>();
  readonly searchText = input.required<string>();
  readonly hasFilters = input(false);

  readonly searchChange = output<string>();
  readonly filtersChange = output<FilterChange>();
  readonly clear = output<void>();

  protected readonly statuses = REQUEST_STATUSES;
  protected readonly priorities = REQUEST_PRIORITIES;
  protected readonly range = new FormGroup({
    start: new FormControl<Date | null>(null),
    end: new FormControl<Date | null>(null),
  });

  constructor() {
    effect(() => {
      const { createdFrom, createdTo } = this.query();
      this.range.setValue(
        { start: toDate(createdFrom), end: toDate(createdTo) },
        { emitEvent: false },
      );
    });
  }

  protected text(event: Event): string {
    return (event.target as HTMLInputElement).value;
  }

  protected setStatus(status: RequestStatus[]): void {
    this.filtersChange.emit({ status });
  }

  protected setPriority(priority: RequestPriority[]): void {
    this.filtersChange.emit({ priority });
  }

  protected setText(key: 'organizationName' | 'assignedTo', value: string): void {
    const trimmed = value.trim();
    if (trimmed !== this.query()[key]) this.filtersChange.emit({ [key]: trimmed });
  }

  protected applyRange(): void {
    const { start, end } = this.range.value;
    if (start && end) this.filtersChange.emit({ createdFrom: toDay(start), createdTo: toDay(end) });
  }

  protected clearRange(): void {
    this.range.reset();
    this.filtersChange.emit({ createdFrom: null, createdTo: null });
  }
}

function toDay(date: Date | null): string | null {
  if (!date) return null;
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
}

function toDate(day: string | null): Date | null {
  if (!day) return null;
  const [y, m, d] = day.split('-').map(Number);
  return new Date(y, m - 1, d);
}

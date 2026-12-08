import { DatePipe, DecimalPipe, PercentPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input, output, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatTooltipModule } from '@angular/material/tooltip';
import { RequestSummaryDto } from '../../../api/models';
import { ApiError } from '../../../core/http/problem-details';
import { StatusChip } from '../../../shared/ui/status-chip';
import { StatusColumns3d } from './status-columns-3d';

@Component({
  selector: 'app-summary-cards',
  imports: [
    DatePipe,
    DecimalPipe,
    PercentPipe,
    MatIconModule,
    MatButtonModule,
    MatTooltipModule,
    MatProgressBarModule,
    StatusChip,
    StatusColumns3d,
  ],
  templateUrl: './summary-cards.html',
  styleUrl: './summary-cards.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SummaryCards {
  readonly summary = input<RequestSummaryDto | null>(null);
  readonly error = input<ApiError | null>(null);
  readonly refresh = output<void>();

  protected readonly chartShown = signal(false);
  protected readonly topCount = computed(() => this.summary()?.topAssignees[0]?.openCount ?? 0);
}

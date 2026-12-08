import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RequestPriority, RequestStatus } from '../../api/models';
import { LabelPipe } from '../labels';

@Component({
  selector: 'app-status-chip',
  imports: [LabelPipe],
  template: `<span class="chip" [attr.data-value]="value()">{{ value() | label }}</span>`,
  styles: `
    .chip {
      display: inline-block;
      padding: 2px 10px;
      border-radius: 999px;
      white-space: nowrap;
      font: var(--mat-sys-label-medium);
      background: var(--mat-sys-surface-container-high);
      color: var(--mat-sys-on-surface);
    }
    [data-value='New'] {
      background: #e3f2fd;
      color: #0d47a1;
    }
    [data-value='InProgress'] {
      background: #fff3e0;
      color: #8a4b00;
    }
    [data-value='Waiting'] {
      background: #f3e5f5;
      color: #6a1b9a;
    }
    [data-value='Completed'] {
      background: #e8f5e9;
      color: #1b5e20;
    }
    [data-value='High'] {
      background: #ffebee;
      color: #b71c1c;
    }
    [data-value='Medium'] {
      background: #fffde7;
      color: #6d5d00;
    }
    [data-value='Low'] {
      background: #eceff1;
      color: #37474f;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StatusChip {
  readonly value = input.required<RequestStatus | RequestPriority>();
}

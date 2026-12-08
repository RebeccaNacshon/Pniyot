import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, Injector, computed, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialog, MatDialogModule } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { RequestDto } from '../../../api/models';
import { toApiError } from '../../../core/http/problem-details';
import { Notifier } from '../../../core/notifier';
import { label, LabelPipe } from '../../../shared/labels';
import { StatusChip } from '../../../shared/ui/status-chip';
import { RequestsApi } from '../data-access/requests-api';
import { RequestsStore } from '../data-access/requests-store';
import { StatusChangeDialog } from './status-change-dialog';

@Component({
  selector: 'app-request-details-dialog',
  imports: [
    DatePipe,
    MatDialogModule,
    MatButtonModule,
    MatIconModule,
    MatProgressBarModule,
    LabelPipe,
    StatusChip,
  ],
  templateUrl: './request-details-dialog.html',
  styleUrl: './request-details-dialog.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RequestDetailsDialog {
  private readonly api = inject(RequestsApi);
  private readonly store = inject(RequestsStore);
  private readonly dialog = inject(MatDialog);
  private readonly injector = inject(Injector);
  private readonly notifier = inject(Notifier);
  private readonly id = inject<RequestDto>(MAT_DIALOG_DATA).id;

  protected readonly details = rxResource({ stream: () => this.api.get(this.id) });
  protected readonly history = rxResource({ stream: () => this.api.history(this.id) });

  protected canChangeStatus(): boolean {
    const request = this.details.value();
    // Until the workflow is known we can't tell if the status may change.
    return !!request && this.workflowLoaded() && this.store.canChangeFrom(request.status);
  }

  protected readonly workflowFailed = this.store.workflowFailed;
  protected readonly workflowLoaded = computed(() => this.store.workflow() !== null);

  protected retryWorkflow(): void {
    this.store.loadWorkflow();
  }

  // Empty until the workflow has loaded, and for a final status.
  protected nextStatuses(): string {
    const request = this.details.value();
    return request ? this.store.allowedFrom(request.status).map(label).join(', ') : '';
  }

  protected errorMessage(error: unknown): string {
    return toApiError(error).message;
  }

  protected changeStatus(): void {
    const request = this.details.value();
    if (!request) return;

    this.dialog
      .open(StatusChangeDialog, { data: request, injector: this.injector, width: '520px' })
      .afterClosed()
      .subscribe((updated) => {
        if (!updated) return;
        this.notifier.success(`פנייה ${updated.id} הועברה לסטטוס ${label(updated.status)}.`);
        this.details.reload();
        this.history.reload();
      });
  }
}

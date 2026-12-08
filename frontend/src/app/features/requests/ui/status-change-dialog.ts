import { DatePipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  signal,
} from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatRadioModule } from '@angular/material/radio';
import { finalize } from 'rxjs';
import { RequestDto, RequestStatus } from '../../../api/models';
import { toApiError } from '../../../core/http/problem-details';
import { label, LabelPipe } from '../../../shared/labels';
import { StatusChip } from '../../../shared/ui/status-chip';
import { RequestsApi } from '../data-access/requests-api';
import { RequestsStore } from '../data-access/requests-store';

type Problem =
  | { kind: 'conflict'; message: string }
  | { kind: 'not-allowed'; message: string }
  | { kind: 'gone'; message: string }
  | { kind: 'error'; message: string };

@Component({
  selector: 'app-status-change-dialog',
  imports: [
    DatePipe,
    MatDialogModule,
    MatButtonModule,
    MatIconModule,
    MatRadioModule,
    MatProgressBarModule,
    LabelPipe,
    StatusChip,
  ],
  templateUrl: './status-change-dialog.html',
  styleUrl: './status-change-dialog.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StatusChangeDialog {
  private readonly store = inject(RequestsStore);
  private readonly api = inject(RequestsApi);
  private readonly dialogRef = inject<MatDialogRef<StatusChangeDialog, RequestDto>>(MatDialogRef);

  protected readonly request = signal(inject<RequestDto>(MAT_DIALOG_DATA));
  protected readonly target = signal<RequestStatus | null>(null);
  protected readonly saving = signal(false);
  protected readonly problem = signal<Problem | null>(null);
  protected readonly options = computed(() => this.store.allowedFrom(this.request().status));
  protected readonly workflowFailed = this.store.workflowFailed;
  protected readonly workflowLoaded = computed(() => this.store.workflow() !== null);
  protected readonly targetIsFinal = computed(() => {
    const target = this.target();
    return !!target && this.store.isFinal(target);
  });

  constructor() {
    effect(() => (this.dialogRef.disableClose = this.saving()));
  }

  protected retryWorkflow(): void {
    this.store.loadWorkflow();
  }

  protected save(): void {
    const status = this.target();
    if (!status || this.saving()) return;

    this.saving.set(true);
    this.problem.set(null);
    this.store
      .changeStatus(this.request(), status)
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: (updated) => this.dialogRef.close(updated),
        error: (error: unknown) => this.handleError(error),
      });
  }

  private handleError(error: unknown): void {
    const apiError = toApiError(error);
    switch (apiError.status) {
      case 409:
        this.loadLatest();
        return;
      case 422: {
        const allowed =
          (apiError.problem?.['allowedStatuses'] as RequestStatus[] | undefined) ?? [];
        this.problem.set({
          kind: 'not-allowed',
          message: allowed.length
            ? `${apiError.message} מהסטטוס "${label(this.request().status)}" אפשר לעבור אל: ${allowed.map(label).join(', ')}.`
            : apiError.message,
        });
        return;
      }
      case 404:
        this.problem.set({ kind: 'gone', message: 'הפנייה הזו כבר לא קיימת.' });
        this.store.reload();
        return;
      default:
        this.problem.set({ kind: 'error', message: apiError.message });
    }
  }

  private loadLatest(): void {
    const before = this.request();
    this.saving.set(true);
    this.api
      .get(before.id)
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: (latest) => {
          this.request.set(latest);
          this.store.replaceItem(latest);
          if (!this.options().includes(this.target()!)) this.target.set(null);
          this.problem.set({
            kind: 'conflict',
            message:
              latest.status === before.status
                ? 'משתמש אחר עדכן את הפנייה בזמן שצפית בה. הגרסה העדכנית מוצגת למטה; בחרו שוב כדי להחיל את השינוי.'
                : `משתמש אחר העביר את הפנייה מהסטטוס "${label(before.status)}" לסטטוס "${label(latest.status)}" בזמן שצפית בה. בדקו ובחרו שוב.`,
          });
        },
        error: (error: unknown) => {
          const e = toApiError(error);
          this.problem.set(
            e.status === 404
              ? { kind: 'gone', message: 'הפנייה הזו כבר לא קיימת.' }
              : { kind: 'error', message: e.message },
          );
        },
      });
  }
}

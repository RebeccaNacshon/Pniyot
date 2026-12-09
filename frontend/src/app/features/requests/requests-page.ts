import { DecimalPipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  Injector,
  computed,
  effect,
  inject,
  signal,
  untracked,
} from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatMenuModule } from '@angular/material/menu';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { filter, finalize, of, switchMap } from 'rxjs';
import { REQUEST_STATUSES, RequestDto, RequestStatus } from '../../api/models';
import { toApiError } from '../../core/http/problem-details';
import { Notifier } from '../../core/notifier';
import { label, LabelPipe } from '../../shared/labels';
import { ConfirmData, ConfirmDialog } from '../../shared/ui/confirm-dialog';
import { EmptyState } from '../../shared/ui/empty-state';
import { ErrorState } from '../../shared/ui/error-state';
import { fromQueryParams, hasActiveFilters, toQueryParams } from './data-access/request-query';
import { RequestsStore } from './data-access/requests-store';
import { BulkResultDialog } from './ui/bulk-result-dialog';
import { RequestDetailsDialog } from './ui/request-details-dialog';
import { RequestFilters } from './ui/request-filters';
import { RequestTable } from './ui/request-table';
import { StatusChangeDialog } from './ui/status-change-dialog';
import { SummaryCards } from './ui/summary-cards';

export const MAX_BULK_ITEMS = 100;

@Component({
  selector: 'app-requests-page',
  imports: [
    DecimalPipe,
    MatButtonModule,
    MatIconModule,
    MatMenuModule,
    LabelPipe,
    RequestFilters,
    RequestTable,
    SummaryCards,
    EmptyState,
    ErrorState,
  ],
  providers: [RequestsStore],
  templateUrl: './requests-page.html',
  styleUrl: './requests-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RequestsPage {
  protected readonly store = inject(RequestsStore);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly dialog = inject(MatDialog);
  private readonly injector = inject(Injector);
  private readonly notifier = inject(Notifier);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly selected = signal<ReadonlySet<number>>(new Set());
  protected readonly bulkSaving = signal(false);
  protected readonly hasFilters = computed(() => hasActiveFilters(this.store.query()));
  protected readonly selectedItems = computed(() =>
    this.store.items().filter((i) => this.selected().has(i.id)),
  );

  protected readonly bulkTargets = computed(() =>
    REQUEST_STATUSES.map((status) => ({
      status,
      movable: this.selectedItems().filter((i) => this.store.allowedFrom(i.status).includes(status))
        .length,
    })),
  );

  constructor() {
    this.store.init(fromQueryParams(this.route.snapshot.queryParams));

    effect(() => {
      const queryParams = toQueryParams(this.store.query());
      untracked(() =>
        this.router.navigate([], { relativeTo: this.route, queryParams, replaceUrl: true }),
      );
    });

    // The selection only covers rows on screen, so a new page or filter clears it. Say so, rather than
    // leaving the user to find out at the next bulk change.
    effect(() => {
      this.store.query();
      untracked(() => {
        if (!this.selected().size) return;
        this.clearSelection();
        this.notifier.info('הבחירה נוקתה כי הרשימה השתנתה.');
      });
    });

    this.destroyRef.onDestroy(() => this.dialog.closeAll());
  }

  protected clearSelection(): void {
    this.selected.set(new Set());
  }

  // The page owns the selection and always updates it from its latest value,
  // so quick clicks never work from an outdated copy.
  protected toggleRow(id: number): void {
    this.selected.update((current) => {
      const next = new Set(current);
      if (!next.delete(id)) next.add(id);
      return next;
    });
  }

  protected togglePage(ids: number[]): void {
    this.selected.update((current) => {
      const allSelected = ids.every((id) => current.has(id));
      const next = new Set(current);
      ids.forEach((id) => (allSelected ? next.delete(id) : next.add(id)));
      return next;
    });
  }

  protected openStatusChange(request: RequestDto): void {
    this.dialog
      .open(StatusChangeDialog, {
        data: request,
        injector: this.injector,
        width: '520px',
        autoFocus: 'first-tabbable',
      })
      .afterClosed()
      .subscribe((updated) => {
        if (updated)
          this.notifier.success(`פנייה ${updated.id} הועברה לסטטוס ${label(updated.status)}.`);
      });
  }

  protected openDetails(request: RequestDto): void {
    this.dialog.open(RequestDetailsDialog, {
      data: request,
      injector: this.injector,
      width: '640px',
    });
  }

  protected readonly canChangeStatus = (status: RequestStatus) => this.store.canChangeFrom(status);

  // Moving many requests into a final status can't be undone, so ask first. Other moves go straight through.
  private confirmBulk(items: readonly RequestDto[], status: RequestStatus) {
    if (!this.store.isFinal(status)) return of(true);

    const movable = items.filter((i) => this.store.allowedFrom(i.status).includes(status)).length;
    return this.dialog
      .open<ConfirmDialog, ConfirmData, boolean>(ConfirmDialog, {
        data: {
          title: `להעביר ${movable} פניות לסטטוס ${label(status)}?`,
          message: `"${label(status)}" הוא סטטוס סופי: אחרי ההעברה אי אפשר לשנות את הסטטוס של הפניות האלה.`,
          confirmLabel: `העברה ל${label(status)}`,
        },
        width: '460px',
      })
      .afterClosed();
  }

  protected applyBulk(status: RequestStatus): void {
    const items = this.selectedItems();
    if (!items.length || items.length > MAX_BULK_ITEMS || this.bulkSaving()) return;

    this.confirmBulk(items, status)
      .pipe(
        filter(Boolean),
        switchMap(() => {
          this.bulkSaving.set(true);
          return this.store
            .bulkChangeStatus(items, status)
            .pipe(finalize(() => this.bulkSaving.set(false)));
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (result) => {
          this.clearSelection();
          if (result.failed === 0) {
            this.notifier.success(`${result.succeeded} פניות הועברו לסטטוס ${label(status)}.`);
          } else {
            this.dialog.open(BulkResultDialog, { data: result, width: '620px' });
          }
        },
        error: (error: unknown) => {
          const apiError = toApiError(error);
          if (apiError.status > 0 && apiError.status < 500) this.notifier.error(apiError.message);
          // A server error or a lost connection can stop the bulk change halfway, even though some items were
          // already saved. Reload, so the next attempt doesn't run into version conflicts.
          if (apiError.status === 0 || apiError.status >= 500) {
            this.store.reload();
            this.store.refreshSummary();
          }
        },
      });
  }
}

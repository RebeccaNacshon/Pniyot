import { DestroyRef, Injectable, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import {
  Observable,
  Subject,
  catchError,
  combineLatest,
  debounceTime,
  distinctUntilChanged,
  map,
  of,
  switchMap,
  tap,
} from 'rxjs';
import {
  BulkStatusChangeResult,
  PagedResult,
  RequestDto,
  RequestStatus,
  RequestSummaryDto,
  Workflow,
} from '../../../api/models';
import { ApiError, toApiError } from '../../../core/http/problem-details';
import { DEFAULT_QUERY, RequestQuery } from './request-query';
import { RequestsApi } from './requests-api';

export const SEARCH_DEBOUNCE_MS = 300;

interface ListState {
  readonly data: PagedResult<RequestDto> | null;
  readonly loading: boolean;
  readonly error: ApiError | null;
}

@Injectable()
export class RequestsStore {
  private readonly api = inject(RequestsApi);
  private readonly destroyRef = inject(DestroyRef);

  private readonly queryState = signal<RequestQuery>(DEFAULT_QUERY);
  private readonly reloadCount = signal(0);
  private readonly listState = signal<ListState>({ data: null, loading: true, error: null });
  private readonly summaryRefresh = new Subject<void>();

  readonly searchText = signal('');
  readonly query = this.queryState.asReadonly();

  readonly items = computed(() => this.listState().data?.items ?? []);
  readonly totalCount = computed(() => this.listState().data?.totalCount ?? 0);
  readonly loading = computed(() => this.listState().loading);
  readonly error = computed(() => this.listState().error);
  readonly isEmpty = computed(() => {
    const state = this.listState();
    return !state.loading && !state.error && state.data?.totalCount === 0;
  });

  readonly summary = signal<RequestSummaryDto | null>(null);
  readonly summaryError = signal<ApiError | null>(null);
  readonly workflow = signal<Workflow | null>(null);
  readonly workflowFailed = signal(false);

  constructor() {
    // Search text only reaches the query after the user stops typing.
    toObservable(this.searchText)
      .pipe(
        debounceTime(SEARCH_DEBOUNCE_MS),
        map((text) => text.trim()),
        distinctUntilChanged(),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((search) => {
        if (search !== this.queryState().search) {
          this.queryState.update((q) => ({ ...q, search, page: 1 }));
        }
      });

    // switchMap cancels the previous HTTP call, so a slow old response never replaces a newer one.
    // catchError is inside switchMap so one failed call doesn't kill the stream.
    combineLatest([toObservable(this.queryState), toObservable(this.reloadCount)])
      .pipe(
        tap(() => this.listState.update((s) => ({ ...s, loading: true, error: null }))),
        switchMap(([query]) =>
          this.api.list(query).pipe(
            map((data): ListState => ({ data, loading: false, error: null })),
            catchError((error: unknown) =>
              of<ListState>({ data: null, loading: false, error: toApiError(error) }),
            ),
          ),
        ),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((state) => this.listState.set(state));

    this.summaryRefresh
      .pipe(
        switchMap(() =>
          this.api.summary().pipe(
            tap(() => this.summaryError.set(null)),
            catchError((error: unknown) => {
              this.summaryError.set(toApiError(error));
              return of(null);
            }),
          ),
        ),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((summary) => summary && this.summary.set(summary));
  }

  init(query: RequestQuery): void {
    this.searchText.set(query.search);
    this.queryState.set(query);
    this.refreshSummary();
    this.loadWorkflow();
  }

  loadWorkflow(): void {
    this.workflowFailed.set(false);
    this.api
      .workflow()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (workflow) => this.workflow.set(workflow),
        error: () => this.workflowFailed.set(true),
      });
  }

  canChangeFrom(status: RequestStatus): boolean {
    // While the workflow is loading we can't tell, so the action stays off. If it failed to load, the dialog
    // explains that and offers a retry, so the action stays on.
    return this.workflow() ? this.allowedFrom(status).length > 0 : this.workflowFailed();
  }

  setFilters(
    filters: Partial<
      Omit<RequestQuery, 'search' | 'sortBy' | 'sortDirection' | 'page' | 'pageSize'>
    >,
  ): void {
    this.queryState.update((q) => ({ ...q, ...filters, page: 1 }));
  }

  setSort(sortBy: RequestQuery['sortBy'], sortDirection: RequestQuery['sortDirection']): void {
    this.queryState.update((q) => ({ ...q, sortBy, sortDirection, page: 1 }));
  }

  setPage(page: number, pageSize: number): void {
    this.queryState.update((q) => ({ ...q, page: pageSize === q.pageSize ? page : 1, pageSize }));
  }

  clearFilters(): void {
    this.searchText.set('');
    this.queryState.update((q) => ({
      ...DEFAULT_QUERY,
      sortBy: q.sortBy,
      sortDirection: q.sortDirection,
      pageSize: q.pageSize,
    }));
  }

  reload(): void {
    this.reloadCount.update((n) => n + 1);
  }

  refreshSummary(): void {
    this.summaryRefresh.next();
  }

  // A final status has nowhere to go, so moving a request into it can't be undone.
  isFinal(status: RequestStatus): boolean {
    const workflow = this.workflow();
    return !!workflow && (workflow[status] ?? []).length === 0;
  }

  allowedFrom(status: RequestStatus): RequestStatus[] {
    return this.workflow()?.[status] ?? [];
  }

  changeStatus(request: RequestDto, status: RequestStatus): Observable<RequestDto> {
    return this.api.changeStatus(request.id, status, request.version).pipe(
      tap((updated) => {
        const q = this.query();
        if (q.status.length || q.sortBy === 'Status' || q.sortBy === 'UpdatedAt') this.reload();
        else this.replaceItem(updated);
        this.refreshSummary();
      }),
    );
  }

  bulkChangeStatus(
    requests: readonly RequestDto[],
    status: RequestStatus,
  ): Observable<BulkStatusChangeResult> {
    const items = requests.map((r) => ({ id: r.id, expectedVersion: r.version }));
    return this.api.bulkChangeStatus({ status, items }).pipe(
      tap((result) => {
        if (result.succeeded > 0) {
          this.reload();
          this.refreshSummary();
        }
      }),
    );
  }

  replaceItem(updated: RequestDto): void {
    this.listState.update((state) =>
      state.data
        ? {
            ...state,
            data: {
              ...state.data,
              items: state.data.items.map((i) => (i.id === updated.id ? updated : i)),
            },
          }
        : state,
    );
  }
}

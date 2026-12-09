import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { Observable, Subject, of } from 'rxjs';
import { PagedResult, RequestDto } from '../../../api/models';
import { DEFAULT_QUERY, RequestQuery } from './request-query';
import { RequestsApi } from './requests-api';
import { RequestsStore, SEARCH_DEBOUNCE_MS } from './requests-store';

class FakeRequestsApi {
  readonly calls: { query: RequestQuery; response: Subject<PagedResult<RequestDto>> }[] = [];

  list(query: RequestQuery): Observable<PagedResult<RequestDto>> {
    const response = new Subject<PagedResult<RequestDto>>();
    this.calls.push({ query, response });
    return response;
  }
  summary = () => new Subject<never>();
  workflow = () =>
    of({ New: ['InProgress', 'Completed'], InProgress: [], Waiting: [], Completed: [] });

  last() {
    return this.calls[this.calls.length - 1];
  }
}

const page = (titles: string[]): PagedResult<RequestDto> => ({
  items: titles.map((title, i) => ({
    id: i + 1,
    title,
    organizationName: 'Org',
    status: 'New',
    priority: 'Low',
    assignedTo: null,
    createdAt: '2026-01-01T00:00:00Z',
    updatedAt: '2026-01-01T00:00:00Z',
    version: 1,
  })),
  page: 1,
  pageSize: 20,
  totalCount: titles.length,
  totalPages: 1,
});

describe('RequestsStore', () => {
  let api: FakeRequestsApi;
  let store: RequestsStore;

  beforeEach(() => {
    vi.useFakeTimers();
    TestBed.configureTestingModule({
      providers: [RequestsStore, { provide: RequestsApi, useClass: FakeRequestsApi }],
    });
    api = TestBed.inject(RequestsApi) as unknown as FakeRequestsApi;
    store = TestBed.inject(RequestsStore);
    store.init(DEFAULT_QUERY);
    TestBed.tick();
  });

  afterEach(() => vi.useRealTimers());

  const typeAndWait = (text: string, ms: number) => {
    store.searchText.set(text);
    TestBed.tick();
    vi.advanceTimersByTime(ms);
    TestBed.tick();
  };

  it('waits for a typing pause and sends one request with the final text', () => {
    const before = api.calls.length;

    typeAndWait('p', 100);
    typeAndWait('pe', 100);
    typeAndWait('per', 100);
    expect(api.calls.length).toBe(before);

    typeAndWait('perm', SEARCH_DEBOUNCE_MS);
    expect(api.calls.length).toBe(before + 1);
    expect(api.last().query.search).toBe('perm');
    expect(api.last().query.page).toBe(1);
  });

  it('does not search again when only surrounding spaces changed', () => {
    typeAndWait('perm', SEARCH_DEBOUNCE_MS);
    const before = api.calls.length;

    typeAndWait('perm  ', SEARCH_DEBOUNCE_MS);
    expect(api.calls.length).toBe(before);
  });

  it('ignores a slow old response once a newer query started (switchMap)', () => {
    store.setPage(2, 20);
    TestBed.tick();
    const slow = api.last();
    store.setPage(3, 20);
    TestBed.tick();
    const fast = api.last();

    fast.response.next(page(['page 3']));
    slow.response.next(page(['page 2']));

    expect(slow.response.observed).toBe(false);
    expect(store.items().map((i) => i.title)).toEqual(['page 3']);
  });

  it('shows the error, keeps working and recovers on retry', () => {
    api.last().response.error(new HttpErrorResponse({ status: 0 }));
    expect(store.error()?.message).toContain('אין חיבור לשרת');
    expect(store.loading()).toBe(false);

    store.reload();
    TestBed.tick();
    expect(store.error()).toBeNull();
    expect(store.loading()).toBe(true);

    api.last().response.next(page(['back']));
    expect(store.items().length).toBe(1);
  });

  it('tells empty results apart from loading and error', () => {
    expect(store.isEmpty()).toBe(false);
    api.last().response.next(page([]));
    expect(store.isEmpty()).toBe(true);
  });

  it('goes back to page 1 when a filter changes', () => {
    store.setPage(4, 20);
    store.setFilters({ status: ['Waiting'] });
    expect(store.query().page).toBe(1);
  });

  it('offers a status change only when the workflow allows it, and not while it is still loading', () => {
    expect(store.canChangeFrom('New')).toBe(true);
    expect(store.canChangeFrom('InProgress')).toBe(false);

    store.workflow.set(null);
    expect(store.canChangeFrom('New')).toBe(false);

    store.workflowFailed.set(true);
    expect(store.canChangeFrom('New')).toBe(true);
  });
});

import { HttpParams } from '@angular/common/http';
import { Params } from '@angular/router';
import {
  REQUEST_PRIORITIES,
  REQUEST_STATUSES,
  RequestPriority,
  RequestSortField,
  RequestStatus,
  SortDirection,
} from '../../../api/models';

export interface RequestQuery {
  readonly search: string;
  readonly status: readonly RequestStatus[];
  readonly priority: readonly RequestPriority[];
  readonly organizationName: string;
  readonly assignedTo: string;
  readonly createdFrom: string | null;
  readonly createdTo: string | null;
  readonly sortBy: RequestSortField;
  readonly sortDirection: SortDirection;
  readonly page: number;
  readonly pageSize: number;
}

export const SORT_FIELDS: readonly RequestSortField[] = [
  'CreatedAt',
  'UpdatedAt',
  'Priority',
  'Status',
  'Title',
  'OrganizationName',
];
export const PAGE_SIZES = [10, 20, 50, 100] as const;

export const DEFAULT_QUERY: RequestQuery = {
  search: '',
  status: [],
  priority: [],
  organizationName: '',
  assignedTo: '',
  createdFrom: null,
  createdTo: null,
  sortBy: 'CreatedAt',
  sortDirection: 'Desc',
  page: 1,
  pageSize: 20,
};

export function toHttpParams(query: RequestQuery): HttpParams {
  let params = new HttpParams()
    .set('sortBy', query.sortBy)
    .set('sortDirection', query.sortDirection)
    .set('page', query.page)
    .set('pageSize', query.pageSize);

  if (query.search) params = params.set('search', query.search);
  if (query.organizationName) params = params.set('organizationName', query.organizationName);
  if (query.assignedTo) params = params.set('assignedTo', query.assignedTo);
  if (query.createdFrom) params = params.set('createdFrom', localDayStart(query.createdFrom));
  if (query.createdTo) params = params.set('createdTo', localDayEnd(query.createdTo));
  query.status.forEach((s) => (params = params.append('status', s)));
  query.priority.forEach((p) => (params = params.append('priority', p)));
  return params;
}

export function toQueryParams(query: RequestQuery): Params {
  const params: Params = {};
  for (const key of Object.keys(DEFAULT_QUERY) as (keyof RequestQuery)[]) {
    const value = query[key];
    const fallback = DEFAULT_QUERY[key];
    const isDefault = Array.isArray(value) ? value.length === 0 : value === fallback;
    if (!isDefault) params[key] = value;
  }
  return params;
}

export function fromQueryParams(params: Params): RequestQuery {
  const list = (key: string): string[] => {
    const value = params[key];
    return value === undefined ? [] : Array.isArray(value) ? value : [value];
  };
  const text = (key: string): string => {
    const value: unknown = params[key];
    return typeof value === 'string' || typeof value === 'number' ? String(value).trim() : '';
  };
  const date = (key: string): string | null =>
    /^\d{4}-\d{2}-\d{2}$/.test(text(key)) ? text(key) : null;
  const int = (key: string, fallback: number, min: number, max: number): number => {
    const value = Number.parseInt(text(key), 10);
    return Number.isInteger(value) && value >= min && value <= max ? value : fallback;
  };
  const oneOf = <T extends string>(value: string, allowed: readonly T[], fallback: T): T =>
    (allowed as readonly string[]).includes(value) ? (value as T) : fallback;

  return {
    search: text('search'),
    status: list('status').filter((s): s is RequestStatus =>
      (REQUEST_STATUSES as readonly string[]).includes(s),
    ),
    priority: list('priority').filter((p): p is RequestPriority =>
      (REQUEST_PRIORITIES as readonly string[]).includes(p),
    ),
    organizationName: text('organizationName'),
    assignedTo: text('assignedTo'),
    createdFrom: date('createdFrom'),
    createdTo: date('createdTo'),
    sortBy: oneOf(text('sortBy'), SORT_FIELDS, DEFAULT_QUERY.sortBy),
    sortDirection: oneOf(
      text('sortDirection'),
      ['Asc', 'Desc'] as const,
      DEFAULT_QUERY.sortDirection,
    ),
    page: int('page', DEFAULT_QUERY.page, 1, 10_000),
    pageSize: (PAGE_SIZES as readonly number[]).includes(int('pageSize', 0, 1, 100))
      ? int('pageSize', DEFAULT_QUERY.pageSize, 1, 100)
      : DEFAULT_QUERY.pageSize,
  };
}

export function hasActiveFilters(query: RequestQuery): boolean {
  return Boolean(
    query.search ||
    query.status.length ||
    query.priority.length ||
    query.organizationName ||
    query.assignedTo ||
    query.createdFrom ||
    query.createdTo,
  );
}

export function localDayStart(day: string): string {
  const [y, m, d] = day.split('-').map(Number);
  return new Date(y, m - 1, d).toISOString();
}

export function localDayEnd(day: string): string {
  const [y, m, d] = day.split('-').map(Number);
  return new Date(y, m - 1, d, 23, 59, 59, 999).toISOString();
}

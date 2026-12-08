import type { components } from './schema';

type Schemas = components['schemas'];

export type RequestDto = Schemas['RequestDto'];
export type RequestDetailsDto = Schemas['RequestDetailsDto'];
export type LoginResponse = Schemas['LoginResponse'];
export type RequestStatus = Schemas['RequestStatus'];
export type RequestPriority = Schemas['RequestPriority'];
export type RequestSortField = Schemas['RequestSortField'];
export type SortDirection = Schemas['SortDirection'];
export type StatusChangeDto = Schemas['StatusChangeDto'];
export type RequestSummaryDto = Schemas['RequestSummaryDto'];
export type ChangeStatusCommand = Schemas['ChangeStatusCommand'];
export type BulkChangeStatusCommand = Schemas['BulkChangeStatusCommand'];
export type BulkStatusChangeResult = Schemas['BulkStatusChangeResult'];
export type BulkStatusChangeItemResult = Schemas['BulkStatusChangeItemResult'];
export type StatusChangeOutcome = Schemas['StatusChangeOutcome'];
export type PagedResult<T> = Omit<Schemas['PagedResultOfRequestDto'], 'items'> & { items: T[] };

export type Workflow = Record<RequestStatus, RequestStatus[]>;

export const REQUEST_STATUSES: readonly RequestStatus[] = [
  'New',
  'InProgress',
  'Waiting',
  'Completed',
];
export const REQUEST_PRIORITIES: readonly RequestPriority[] = ['Low', 'Medium', 'High'];

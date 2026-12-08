import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../core/api-config';
import {
  BulkChangeStatusCommand,
  BulkStatusChangeResult,
  PagedResult,
  RequestDetailsDto,
  RequestDto,
  RequestStatus,
  RequestSummaryDto,
  StatusChangeDto,
  Workflow,
} from '../../../api/models';
import { RequestQuery, toHttpParams } from './request-query';

@Injectable({ providedIn: 'root' })
export class RequestsApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${inject(API_BASE_URL)}/requests`;

  list(query: RequestQuery): Observable<PagedResult<RequestDto>> {
    return this.http.get<PagedResult<RequestDto>>(this.baseUrl, { params: toHttpParams(query) });
  }

  get(id: number): Observable<RequestDetailsDto> {
    return this.http.get<RequestDetailsDto>(`${this.baseUrl}/${id}`);
  }

  history(id: number): Observable<StatusChangeDto[]> {
    return this.http.get<StatusChangeDto[]>(`${this.baseUrl}/${id}/history`);
  }

  summary(): Observable<RequestSummaryDto> {
    return this.http.get<RequestSummaryDto>(`${this.baseUrl}/summary`);
  }

  workflow(): Observable<Workflow> {
    return this.http.get<Workflow>(`${this.baseUrl}/workflow`);
  }

  changeStatus(id: number, status: RequestStatus, expectedVersion: number): Observable<RequestDto> {
    return this.http.patch<RequestDto>(`${this.baseUrl}/${id}/status`, { status, expectedVersion });
  }

  bulkChangeStatus(command: BulkChangeStatusCommand): Observable<BulkStatusChangeResult> {
    return this.http.post<BulkStatusChangeResult>(`${this.baseUrl}/status/bulk`, command);
  }
}

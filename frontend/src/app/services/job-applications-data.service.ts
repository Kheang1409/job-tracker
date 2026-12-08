import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { catchError, map, Observable } from 'rxjs';
import { Subject } from 'rxjs';
import { HubConnection, HubConnectionBuilder, HubConnectionState } from '@microsoft/signalr';
import { environment } from '../../environments/environment';
import { handler } from '../untils/error-handler-utils';
import { JobApplication, JobApplicationRequest } from '../classes/job-application';

export type { JobApplication, JobApplicationRequest, ApplicationStatus } from '../classes/job-application';

export interface JobApplicationFilters {
  pageNumber?: number;
  pageSize?: number;
  searchTerm?: string;
  status?: string;
  company?: string;
  fromDate?: Date;
  toDate?: Date;
}

export interface PagedResponse<T> {
  items: T[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
  totalPages: number;
  hasNextPage: boolean;
  hasPreviousPage: boolean;
}

export interface JobApplicationStatistics {
  totalApplications: number;
  savedCount: number;
  appliedCount: number;
  interviewCount: number;
  offerCount: number;
  rejectedCount: number;
  applicationsByMonth: Record<string, number>;
  applicationsBySource: Record<string, number>;
  topCompanies: Record<string, number>;
}

export interface BulkOperationRequest {
  ids: string[];
  status: string;
}

export interface BulkOperationResponse {
  affectedCount: number;
}

export interface ExportRequest {
  searchTerm?: string;
  status?: string;
  company?: string;
  fromDate?: Date;
  toDate?: Date;
  format?: 'csv' | 'json' | 'excel';
}

@Injectable({ providedIn: 'root' })
export class JobApplicationsDataService {
  private readonly url = `${environment.api.baseUrl}/job-applications`;
  private readonly changesSubject = new Subject<JobApplicationChange>();
  private hubConnection?: HubConnection;
  private reconnectTimer?: ReturnType<typeof setTimeout>;

  readonly changes$ = this.changesSubject.asObservable();

  constructor(private readonly http: HttpClient) {}

  getAll(filters: JobApplicationFilters = {}): Observable<PagedResponse<JobApplication>> {
    let params = new HttpParams();

    if (filters.pageNumber) params = params.set('pageNumber', filters.pageNumber.toString());
    if (filters.pageSize) params = params.set('pageSize', filters.pageSize.toString());
    if (filters.searchTerm) params = params.set('searchTerm', filters.searchTerm);
    if (filters.status) params = params.set('status', filters.status);
    if (filters.company) params = params.set('company', filters.company);
    if (filters.fromDate) params = params.set('fromDate', filters.fromDate.toISOString());
    if (filters.toDate) params = params.set('toDate', filters.toDate.toISOString());

    return this.http.get<PagedResponse<JobApplication>>(this.url, { params }).pipe(catchError(handler));
  }

  getStatistics(): Observable<JobApplicationStatistics> {
    return this.http.get<JobApplicationStatistics>(`${this.url}/statistics`).pipe(catchError(handler));
  }

  create(application: JobApplicationRequest): Observable<JobApplication> {
    return this.http.post<JobApplication>(this.url, application).pipe(catchError(handler));
  }

  update(id: string, application: JobApplicationRequest): Observable<JobApplication> {
    return this.http.put<JobApplication>(`${this.url}/${id}`, application).pipe(catchError(handler));
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`${this.url}/${id}`).pipe(catchError(handler));
  }

  bulkUpdateStatus(request: BulkOperationRequest): Observable<BulkOperationResponse> {
    return this.http.post<BulkOperationResponse>(`${this.url}/bulk/update-status`, request).pipe(catchError(handler));
  }

  bulkDelete(ids: string[]): Observable<BulkOperationResponse> {
    return this.http.post<BulkOperationResponse>(`${this.url}/bulk/delete`, { ids, status: '' }).pipe(catchError(handler));
  }

  exportApplications(request: ExportRequest): Observable<Blob> {
    let params = new HttpParams();

    if (request.searchTerm) params = params.set('searchTerm', request.searchTerm);
    if (request.status) params = params.set('status', request.status);
    if (request.company) params = params.set('company', request.company);
    if (request.fromDate) params = params.set('fromDate', request.fromDate.toISOString());
    if (request.toDate) params = params.set('toDate', request.toDate.toISOString());
    if (request.format) params = params.set('format', request.format);

    return this.http.post(`${this.url}/export`, request, {
      params,
      responseType: 'blob',
      observe: 'response'
    }).pipe(
      catchError(handler),
      map(response => response.body as Blob)
    );
  }

  connectToUpdates(): void {
    if (this.hubConnection) return;

    this.hubConnection = new HubConnectionBuilder()
      .withUrl(`${environment.api.baseUrl}/job-applications-hub`, {
        accessTokenFactory: () => localStorage.getItem(environment.keys.tokenKey) ?? ''
      })
      .withAutomaticReconnect()
      .build();

    this.hubConnection.on('ApplicationCreated', application =>
      this.changesSubject.next({ type: 'upsert', application }));
    this.hubConnection.on('ApplicationUpdated', application =>
      this.changesSubject.next({ type: 'upsert', application }));
    this.hubConnection.on('ApplicationDeleted', id =>
      this.changesSubject.next({ type: 'delete', id }));
    this.hubConnection.onclose(() => this.scheduleReconnect());

    void this.startConnection();
  }

  disconnectFromUpdates(): void {
    if (this.reconnectTimer) clearTimeout(this.reconnectTimer);
    this.reconnectTimer = undefined;
    const connection = this.hubConnection;
    this.hubConnection = undefined;
    if (connection) void connection.stop();
  }

  private async startConnection(): Promise<void> {
    const connection = this.hubConnection;
    if (!connection || connection.state !== HubConnectionState.Disconnected) return;

    try {
      await connection.start();
    } catch {
      this.scheduleReconnect();
    }
  }

  private scheduleReconnect(): void {
    if (!this.hubConnection || this.reconnectTimer) return;
    this.reconnectTimer = setTimeout(() => {
      this.reconnectTimer = undefined;
      void this.startConnection();
    }, 5000);
  }
}

export type JobApplicationChange =
  | { type: 'upsert'; application: JobApplication }
  | { type: 'delete'; id: string };
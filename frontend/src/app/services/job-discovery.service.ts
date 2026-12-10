import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { catchError, Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { handler } from '../untils/error-handler-utils';

export interface JobSearchFilters {
  query?: string;
  location?: string;
  remote?: boolean;
  experienceLevel?: string[];
  jobType?: string[];
  salaryMin?: number;
  salaryMax?: number;
  datePosted?: '24h' | 'week' | 'month' | 'any';
  source?: string;
  pageNumber?: number;
  pageSize?: number;
  sortBy?: 'relevance' | 'date' | 'salary';
}

export interface JobSearchResult {
  id: string;
  title: string;
  company: string;
  companyLogo?: string;
  location: string;
  isRemote: boolean;
  jobType: string[];
  experienceLevel: string;
  salaryMin?: number;
  salaryMax?: number;
  salaryCurrency: string;
  description: string;
  requirements: string[];
  benefits: string[];
  postedDate: string;
  source: string;
  sourceUrl: string;
  matchingScore?: number;
  isDuplicate?: boolean;
  duplicateOf?: string;
}

export interface PagedJobSearchResponse {
  items: JobSearchResult[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
  totalPages: number;
  hasNextPage: boolean;
  hasPreviousPage: boolean;
}

export interface JobDetail extends JobSearchResult {
  fullDescription: string;
  applicationUrl: string;
  companyDescription?: string;
  companySize?: string;
  companyIndustry?: string;
  skills: string[];
  matchedSkills: string[];
  missingSkills: string[];
}

export interface SavedSearch {
  id: string;
  name: string;
  filters: JobSearchFilters;
  createdAt: string;
  lastRunAt?: string;
  alertEnabled: boolean;
  alertFrequency: 'daily' | 'weekly';
}

export interface JobAlert {
  id: string;
  searchId: string;
  jobId: string;
  jobTitle: string;
  company: string;
  sentAt: string;
  read: boolean;
}

export interface SyncStatus {
  lastSyncTime?: string;
  lastSyncJobCount: number;
  lastSyncTimeAgo: string;
}

@Injectable({ providedIn: 'root' })
export class JobDiscoveryService {
  private readonly baseUrl = `${environment.api.baseUrl}/job-discovery`;

  constructor(private readonly http: HttpClient) {}

  searchJobs(filters: JobSearchFilters = {}): Observable<PagedJobSearchResponse> {
    let params = new HttpParams();

    if (filters.query) params = params.set('query', filters.query);
    if (filters.location) params = params.set('location', filters.location);
    if (filters.remote !== undefined) params = params.set('remote', filters.remote.toString());
    if (filters.experienceLevel?.length) params = params.set('experienceLevel', filters.experienceLevel.join(','));
    if (filters.jobType?.length) params = params.set('jobType', filters.jobType.join(','));
    if (filters.salaryMin) params = params.set('salaryMin', filters.salaryMin.toString());
    if (filters.salaryMax) params = params.set('salaryMax', filters.salaryMax.toString());
    if (filters.datePosted) params = params.set('datePosted', filters.datePosted);
    if (filters.source) params = params.set('source', filters.source);
    if (filters.pageNumber) params = params.set('pageNumber', filters.pageNumber.toString());
    if (filters.pageSize) params = params.set('pageSize', filters.pageSize.toString());
    if (filters.sortBy) params = params.set('sortBy', filters.sortBy);

    return this.http.get<PagedJobSearchResponse>(`${this.baseUrl}/search`, { params }).pipe(
      catchError(handler)
    );
  }

  getJobDetail(jobId: string): Observable<JobDetail> {
    return this.http.get<JobDetail>(`${this.baseUrl}/jobs/${jobId}`).pipe(
      catchError(handler)
    );
  }

  getMatchingScore(jobId: string): Observable<{ jobId: string; score: number; matchedSkills: string[]; missingSkills: string[] }> {
    return this.http.get<{ jobId: string; score: number; matchedSkills: string[]; missingSkills: string[] }>(`${this.baseUrl}/jobs/${jobId}/matching-score`).pipe(
      catchError(handler)
    );
  }

  checkDuplicate(job: Partial<JobSearchResult>): Observable<{ isDuplicate: boolean; duplicateOf?: string; existingJobId?: string }> {
    return this.http.post<{ isDuplicate: boolean; duplicateOf?: string; existingJobId?: string }>(`${this.baseUrl}/check-duplicate`, job).pipe(
      catchError(handler)
    );
  }

  // Saved Searches
  getSavedSearches(): Observable<SavedSearch[]> {
    return this.http.get<SavedSearch[]>(`${this.baseUrl}/saved-searches`).pipe(
      catchError(handler)
    );
  }

  createSavedSearch(search: Omit<SavedSearch, 'id' | 'createdAt' | 'lastRunAt'>): Observable<SavedSearch> {
    return this.http.post<SavedSearch>(`${this.baseUrl}/saved-searches`, search).pipe(
      catchError(handler)
    );
  }

  updateSavedSearch(id: string, search: Partial<SavedSearch>): Observable<SavedSearch> {
    return this.http.put<SavedSearch>(`${this.baseUrl}/saved-searches/${id}`, search).pipe(
      catchError(handler)
    );
  }

  deleteSavedSearch(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/saved-searches/${id}`).pipe(
      catchError(handler)
    );
  }

  runSavedSearch(id: string): Observable<PagedJobSearchResponse> {
    return this.http.post<PagedJobSearchResponse>(`${this.baseUrl}/saved-searches/${id}/run`, {}).pipe(
      catchError(handler)
    );
  }

  // Job Alerts
  getJobAlerts(unreadOnly = false): Observable<JobAlert[]> {
    let params = new HttpParams();
    if (unreadOnly) params = params.set('unreadOnly', 'true');
    return this.http.get<JobAlert[]>(`${this.baseUrl}/alerts`, { params }).pipe(
      catchError(handler)
    );
  }

  markAlertAsRead(id: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/alerts/${id}/read`, {}).pipe(
      catchError(handler)
    );
  }

  dismissAlert(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/alerts/${id}`).pipe(
      catchError(handler)
    );
  }

  // Capture from extension
  captureJobFromExtension(jobData: any): Observable<JobSearchResult> {
    return this.http.post<JobSearchResult>(`${this.baseUrl}/capture`, jobData).pipe(
      catchError(handler)
    );
  }

  getSyncStatus(): Observable<SyncStatus> {
    return this.http.get<SyncStatus>(`${this.baseUrl}/sync-status`).pipe(
      catchError(handler)
    );
  }
}
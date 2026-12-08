import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { catchError, Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { handler } from '../untils/error-handler-utils';

export interface MasterProfile {
  id: string;
  userId: string;
  status: MasterProfileStatus;
  originalResumeFileName: string;
  originalResumeContentType: string;
  originalResumeSize: number;
  extractedData: ExtractedProfileData | null;
  approvedData: ApprovedProfileData | null;
  createdAt: string;
  updatedAt: string;
  approvedAt: string | null;
}

export type MasterProfileStatus = 'Draft' | 'PendingReview' | 'Approved' | 'Rejected';

export interface ExtractedProfileData {
  firstName: string;
  lastName: string;
  email: string;
  phone: string;
  location: string;
  summary: string;
  skills: string[];
  experiences: ExtractedExperience[];
  education: ExtractedEducation[];
  projects: ExtractedProject[];
  certifications: ExtractedCertification[];
  languages: ExtractedLanguage[];
  links: ExtractedLink[];
}

export interface ExtractedExperience {
  company: string;
  position: string;
  startDate: string;
  endDate: string | null;
  isCurrent: boolean;
  description: string;
  location: string;
}

export interface ExtractedEducation {
  institution: string;
  degree: string;
  fieldOfStudy: string;
  startDate: string;
  endDate: string | null;
  gpa: string | null;
  location: string;
}

export interface ExtractedProject {
  name: string;
  description: string;
  startDate: string;
  endDate: string | null;
  url: string;
  technologies: string[];
}

export interface ExtractedCertification {
  name: string;
  issuer: string;
  issueDate: string;
  expiryDate: string | null;
  credentialId: string | null;
  url: string;
}

export interface ExtractedLanguage {
  language: string;
  proficiency: string;
}

export interface ExtractedLink {
  type: string;
  url: string;
  label: string;
}

export interface ApprovedProfileData {
  firstName: string;
  lastName: string;
  email: string;
  phone: string;
  location: string;
  summary: string;
  skills: string[];
  experiences: ApprovedExperience[];
  education: ApprovedEducation[];
  projects: ApprovedProject[];
  certifications: ApprovedCertification[];
  languages: ApprovedLanguage[];
  links: ApprovedLink[];
}

export interface ApprovedExperience {
  company: string;
  position: string;
  startDate: string;
  endDate: string | null;
  isCurrent: boolean;
  description: string;
  location: string;
  bulletPoints: string[];
}

export interface ApprovedEducation {
  institution: string;
  degree: string;
  fieldOfStudy: string;
  startDate: string;
  endDate: string | null;
  gpa: string | null;
  location: string;
}

export interface ApprovedProject {
  name: string;
  description: string;
  startDate: string;
  endDate: string | null;
  url: string;
  technologies: string[];
}

export interface ApprovedCertification {
  name: string;
  issuer: string;
  issueDate: string;
  expiryDate: string | null;
  credentialId: string | null;
  url: string;
}

export interface ApprovedLanguage {
  language: string;
  proficiency: string;
}

export interface ApprovedLink {
  type: string;
  url: string;
  label: string;
}

export interface ResumeUploadResponse {
  masterProfileId: string;
  extractedData: ExtractedProfileData;
}

export interface ProfileApprovalRequest {
  approvedData: ApprovedProfileData;
}

export interface ProfileExtractionStatus {
  masterProfileId: string;
  status: 'Processing' | 'Completed' | 'Failed';
  progress: number;
  error: string | null;
}

@Injectable({ providedIn: 'root' })
export class MasterProfileService {
  private readonly baseUrl = `${environment.api.baseUrl}/master-profile`;

  constructor(private readonly http: HttpClient) {}

  uploadResume(file: File): Observable<ResumeUploadResponse> {
    const formData = new FormData();
    formData.append('resume', file);

    return this.http.post<ResumeUploadResponse>(`${this.baseUrl}/upload`, formData).pipe(
      catchError(handler)
    );
  }

  getMasterProfile(): Observable<MasterProfile> {
    return this.http.get<MasterProfile>(`${this.baseUrl}`).pipe(
      catchError(handler)
    );
  }

  getExtractionStatus(masterProfileId: string): Observable<ProfileExtractionStatus> {
    return this.http.get<ProfileExtractionStatus>(`${this.baseUrl}/${masterProfileId}/extraction-status`).pipe(
      catchError(handler)
    );
  }

  approveProfile(request: ProfileApprovalRequest): Observable<MasterProfile> {
    return this.http.post<MasterProfile>(`${this.baseUrl}/approve`, request).pipe(
      catchError(handler)
    );
  }

  rejectProfile(masterProfileId: string, reason: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${masterProfileId}/reject`, { reason }).pipe(
      catchError(handler)
    );
  }

  downloadOriginalResume(masterProfileId: string): Observable<Blob> {
    return this.http.get(`${this.baseUrl}/${masterProfileId}/resume`, {
      responseType: 'blob',
      observe: 'response'
    }).pipe(
      catchError(handler),
      // @ts-ignore
      map(response => response.body as Blob)
    );
  }

  deleteMasterProfile(): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}`).pipe(
      catchError(handler)
    );
  }
}
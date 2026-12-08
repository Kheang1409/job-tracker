import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { catchError, Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { handler } from '../untils/error-handler-utils';

export interface TailoredDocumentRequest {
  jobApplicationId: string;
  masterProfileId: string;
  documentType: 'resume' | 'cover-letter';
  jobDescription: string;
  companyName: string;
  roleTitle: string;
  customInstructions?: string;
}

export interface TailoredDocument {
  id: string;
  jobApplicationId: string;
  masterProfileId: string;
  documentType: 'resume' | 'cover-letter';
  status: 'Generating' | 'Ready' | 'Failed';
  content: string;
  originalContent?: string;
  createdAt: string;
  updatedAt: string;
  generatedAt?: string;
  error?: string;
}

export interface DocumentComparison {
  original: string;
  tailored: string;
  additions: DiffSegment[];
  deletions: DiffSegment[];
  modifications: DiffSegment[];
}

export interface DiffSegment {
  type: 'added' | 'removed' | 'modified';
  originalText?: string;
  newText?: string;
  position: number;
  context?: string;
}

export interface DocumentReview {
  documentId: string;
  approved: boolean;
  feedback?: string;
  reviewedAt: string;
}

export interface GenerationProgress {
  documentId: string;
  status: 'Generating' | 'Ready' | 'Failed';
  progress: number;
  currentStep: string;
}

@Injectable({ providedIn: 'root' })
export class TailoredDocumentsService {
  private readonly baseUrl = `${environment.api.baseUrl}/tailored-documents`;

  constructor(private readonly http: HttpClient) {}

  generateDocument(request: TailoredDocumentRequest): Observable<TailoredDocument> {
    return this.http.post<TailoredDocument>(`${this.baseUrl}/generate`, request).pipe(
      catchError(handler)
    );
  }

  getDocument(documentId: string): Observable<TailoredDocument> {
    return this.http.get<TailoredDocument>(`${this.baseUrl}/${documentId}`).pipe(
      catchError(handler)
    );
  }

  getDocumentsForApplication(jobApplicationId: string): Observable<TailoredDocument[]> {
    return this.http.get<TailoredDocument[]>(`${this.baseUrl}/application/${jobApplicationId}`).pipe(
      catchError(handler)
    );
  }

  getGenerationProgress(documentId: string): Observable<GenerationProgress> {
    return this.http.get<GenerationProgress>(`${this.baseUrl}/${documentId}/progress`).pipe(
      catchError(handler)
    );
  }

  approveDocument(documentId: string, feedback?: string): Observable<TailoredDocument> {
    return this.http.post<TailoredDocument>(`${this.baseUrl}/${documentId}/approve`, { feedback }).pipe(
      catchError(handler)
    );
  }

  rejectDocument(documentId: string, feedback: string): Observable<TailoredDocument> {
    return this.http.post<TailoredDocument>(`${this.baseUrl}/${documentId}/reject`, { feedback }).pipe(
      catchError(handler)
    );
  }

  compareDocuments(originalId: string, tailoredId: string): Observable<DocumentComparison> {
    return this.http.get<DocumentComparison>(`${this.baseUrl}/compare`, {
      params: { originalId, tailoredId }
    }).pipe(catchError(handler));
  }

  downloadDocument(documentId: string, format: 'pdf' | 'docx' | 'txt' = 'pdf'): Observable<Blob> {
    return this.http.get(`${this.baseUrl}/${documentId}/download`, {
      params: { format },
      responseType: 'blob',
      observe: 'response'
    }).pipe(
      catchError(handler),
      // @ts-ignore
      map(response => response.body as Blob)
    );
  }

  regenerateDocument(documentId: string, customInstructions?: string): Observable<TailoredDocument> {
    return this.http.post<TailoredDocument>(`${this.baseUrl}/${documentId}/regenerate`, { customInstructions }).pipe(
      catchError(handler)
    );
  }

  deleteDocument(documentId: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${documentId}`).pipe(
      catchError(handler)
    );
  }
}
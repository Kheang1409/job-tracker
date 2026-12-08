import { CommonModule } from '@angular/common';
import { Component, OnInit, OnDestroy, ViewChild, ElementRef } from '@angular/core';
import { FormBuilder, FormGroup, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterModule, Router, ActivatedRoute } from '@angular/router';
import { Subject, takeUntil, finalize, combineLatest } from 'rxjs';
import { TailoredDocumentsService, TailoredDocument, TailoredDocumentRequest, DocumentComparison, DiffSegment, GenerationProgress } from '../services/tailored-documents.service';
import { JobApplicationsDataService, JobApplication } from '../services/job-applications-data.service';
import { MasterProfileService, MasterProfile } from '../services/master-profile.service';
import { AuthService } from '../services/auth.service';
import { environment } from '../../environments/environment';

@Component({
  selector: 'app-tailored-documents',
  standalone: true,
  imports: [CommonModule, FormsModule, ReactiveFormsModule, RouterModule],
  templateUrl: './tailored-documents.component.html',
  styleUrl: './tailored-documents.component.css'
})
export class TailoredDocumentsComponent implements OnInit, OnDestroy {
  private readonly destroy$ = new Subject<void>();

  // Data
  jobApplications: JobApplication[] = [];
  masterProfile: MasterProfile | null = null;
  documents: TailoredDocument[] = [];
  selectedDocument: TailoredDocument | null = null;
  comparison: DocumentComparison | null = null;

  // UI State
  isLoading = false;
  generating = false;
  generatingDocId: string | null = null;
  generationProgress: GenerationProgress | null = null;
  showGenerationModal = false;
  showComparisonModal = false;
  activeTab = 'resume';
  error: string | null = null;
  successMessage: string | null = null;

  // Generation Form
  generationForm: FormGroup;
  selectedApplication: JobApplication | null = null;
  selectedDocumentType: 'resume' | 'cover-letter' = 'resume';

  // Polling
  pollingInterval: ReturnType<typeof setInterval> | null = null;

  @ViewChild('comparisonContainer') comparisonContainer!: ElementRef<HTMLDivElement>;

  constructor(
    private fb: FormBuilder,
    private tailoredDocsService: TailoredDocumentsService,
    private jobAppsService: JobApplicationsDataService,
    private masterProfileService: MasterProfileService,
    private authService: AuthService,
    private router: Router,
    private route: ActivatedRoute
  ) {
    this.generationForm = this.fb.group({
      jobDescription: ['', [Validators.required, Validators.minLength(50)]],
      customInstructions: [''],
      companyName: ['', Validators.required],
      roleTitle: ['', Validators.required]
    });
  }

  ngOnInit(): void {
    if (!this.authService.isLoggedIn()) {
      this.router.navigate([environment.urlFrontend.login]);
      return;
    }
    this.loadData();
    this.checkRouteParams();
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
    this.stopPolling();
  }

  private loadData(): void {
    this.isLoading = true;
    combineLatest([
      this.jobAppsService.getAll({ pageSize: 100 }),
      this.masterProfileService.getMasterProfile()
    ]).pipe(
      takeUntil(this.destroy$),
      finalize(() => this.isLoading = false)
    ).subscribe({
      next: ([appsResponse, profile]) => {
        this.jobApplications = appsResponse.items;
        this.masterProfile = profile;
        this.loadDocuments();
      },
      error: (err) => {
        this.error = 'Failed to load data';
        console.error('Load data error:', err);
      }
    });
  }

  private checkRouteParams(): void {
    this.route.queryParams.pipe(takeUntil(this.destroy$)).subscribe(params => {
      if (params['applicationId'] && params['type']) {
        this.selectedApplication = this.jobApplications.find(a => a.id === params['applicationId']) || null;
        this.selectedDocumentType = params['type'] as 'resume' | 'cover-letter';
        this.generationForm.patchValue({
          companyName: params['company'] || this.selectedApplication?.company || '',
          roleTitle: params['role'] || this.selectedApplication?.role || ''
        });
        this.showGenerationModal = true;
      }
    });
  }

  loadDocuments(): void {
    if (!this.selectedApplication) return;

    this.tailoredDocsService.getDocumentsForApplication(this.selectedApplication.id).pipe(
      takeUntil(this.destroy$)
    ).subscribe({
      next: (docs) => {
        this.documents = docs;
      },
      error: (err) => {
        console.error('Load documents error:', err);
      }
    });
  }

  openGenerationModal(application?: JobApplication, type: 'resume' | 'cover-letter' = 'resume'): void {
    this.selectedApplication = application || null;
    this.selectedDocumentType = type;
    if (application) {
      this.generationForm.patchValue({
        companyName: application.company,
        roleTitle: application.role
      });
    } else {
      this.generationForm.reset();
    }
    this.showGenerationModal = true;
  }

  closeGenerationModal(): void {
    this.showGenerationModal = false;
    this.generating = false;
    this.generationProgress = null;
    this.selectedApplication = null;
  }

  generateDocument(): void {
    if (this.generationForm.invalid || !this.masterProfile) return;

    this.generating = true;
    this.error = null;
    this.successMessage = null;

    const request: TailoredDocumentRequest = {
      jobApplicationId: this.selectedApplication?.id || '',
      masterProfileId: this.masterProfile.id,
      documentType: this.selectedDocumentType,
      jobDescription: this.generationForm.value.jobDescription,
      companyName: this.generationForm.value.companyName,
      roleTitle: this.generationForm.value.roleTitle,
      customInstructions: this.generationForm.value.customInstructions
    };

    this.tailoredDocsService.generateDocument(request).pipe(
      takeUntil(this.destroy$),
      finalize(() => {
        this.generating = false;
      })
    ).subscribe({
      next: (document) => {
        this.successMessage = `${this.selectedDocumentType === 'resume' ? 'Resume' : 'Cover letter'} generation started!`;
        this.generatingDocId = document.id;
        this.startProgressPolling(document.id);
        this.closeGenerationModal();
      },
      error: (err) => {
        this.error = err?.message || 'Failed to start document generation';
      }
    });
  }

  private startProgressPolling(documentId: string): void {
    this.stopPolling();
    this.generationProgress = { documentId, status: 'Generating', progress: 0, currentStep: 'Initializing...' };

    this.pollingInterval = setInterval(() => {
      this.tailoredDocsService.getGenerationProgress(documentId).pipe(
        takeUntil(this.destroy$)
      ).subscribe({
        next: (progress) => {
          this.generationProgress = progress;
          if (progress.status === 'Ready' || progress.status === 'Failed') {
            this.stopPolling();
            this.loadDocuments();
            if (progress.status === 'Ready') {
              this.successMessage = 'Document generated successfully!';
            } else {
              this.error = progress.currentStep || 'Generation failed';
            }
          }
        },
        error: () => {
          this.stopPolling();
          this.error = 'Failed to check generation progress';
        }
      });
    }, 2000);
  }

  private stopPolling(): void {
    if (this.pollingInterval) {
      clearInterval(this.pollingInterval);
      this.pollingInterval = null;
    }
  }

  viewDocument(document: TailoredDocument): void {
    this.selectedDocument = document;
    this.activeTab = document.documentType;
  }

  closeDocumentView(): void {
    this.selectedDocument = null;
  }

  compareWithOriginal(document: TailoredDocument): void {
    if (!document.originalContent) {
      this.error = 'No original content available for comparison';
      return;
    }

    // For demo, we'll create a simple comparison
    // In a real app, this would call the compare API
    this.comparison = this.createDiff(document.originalContent, document.content);
    this.showComparisonModal = true;
  }

  private createDiff(original: string, tailored: string): DocumentComparison {
    // Simple line-by-line diff for demonstration
    const origLines = original.split('\n');
    const tailoredLines = tailored.split('\n');
    const additions: DiffSegment[] = [];
    const deletions: DiffSegment[] = [];
    const modifications: DiffSegment[] = [];

    // Very basic diff - in production, use a proper diff library
    tailoredLines.forEach((line, i) => {
      if (i >= origLines.length) {
        additions.push({ type: 'added', newText: line, position: i });
      } else if (line !== origLines[i]) {
        modifications.push({ type: 'modified', originalText: origLines[i], newText: line, position: i });
      }
    });

    origLines.forEach((line, i) => {
      if (i >= tailoredLines.length) {
        deletions.push({ type: 'removed', originalText: line, position: i });
      }
    });

    return { original, tailored, additions, deletions, modifications };
  }

  closeComparisonModal(): void {
    this.showComparisonModal = false;
    this.comparison = null;
  }

  approveDocument(document: TailoredDocument): void {
    const feedback = prompt('Any feedback for this document? (Optional)');
    this.tailoredDocsService.approveDocument(document.id, feedback || undefined).pipe(
      takeUntil(this.destroy$)
    ).subscribe({
      next: (updated) => {
        const idx = this.documents.findIndex(d => d.id === document.id);
        if (idx >= 0) this.documents[idx] = updated;
        if (this.selectedDocument?.id === document.id) this.selectedDocument = updated;
        this.successMessage = 'Document approved!';
      },
      error: (err) => {
        this.error = err?.message || 'Failed to approve document';
      }
    });
  }

  rejectDocument(document: TailoredDocument): void {
    const feedback = prompt('Please provide feedback for rejection:');
    if (!feedback?.trim()) return;

    this.tailoredDocsService.rejectDocument(document.id, feedback).pipe(
      takeUntil(this.destroy$)
    ).subscribe({
      next: (updated) => {
        const idx = this.documents.findIndex(d => d.id === document.id);
        if (idx >= 0) this.documents[idx] = updated;
        if (this.selectedDocument?.id === document.id) this.selectedDocument = updated;
        this.successMessage = 'Document rejected. You can regenerate with feedback.';
      },
      error: (err) => {
        this.error = err?.message || 'Failed to reject document';
      }
    });
  }

  regenerateDocument(document: TailoredDocument): void {
    const instructions = prompt('Additional instructions for regeneration:');
    this.tailoredDocsService.regenerateDocument(document.id, instructions || undefined).pipe(
      takeUntil(this.destroy$)
    ).subscribe({
      next: (newDoc) => {
        const idx = this.documents.findIndex(d => d.id === document.id);
        if (idx >= 0) this.documents[idx] = newDoc;
        this.generatingDocId = newDoc.id;
        this.startProgressPolling(newDoc.id);
        this.successMessage = 'Regeneration started!';
      },
      error: (err) => {
        this.error = err?.message || 'Failed to regenerate document';
      }
    });
  }

  downloadDocument(document: TailoredDocument, format: 'pdf' | 'docx' | 'txt' = 'pdf'): void {
    this.tailoredDocsService.downloadDocument(document.id, format).pipe(
      takeUntil(this.destroy$)
    ).subscribe({
      next: (blob) => {
        const url = window.URL.createObjectURL(blob);
        const link = document.createElement('a');
        link.href = url;
        link.download = `${document.documentType}-${document.companyName}-${document.roleTitle}.${format}`;
        link.click();
        window.URL.revokeObjectURL(url);
      },
      error: (err) => {
        this.error = err?.message || 'Failed to download document';
      }
    });
  }

  deleteDocument(document: TailoredDocument): void {
    if (!confirm('Are you sure you want to delete this document?')) return;

    this.tailoredDocsService.deleteDocument(document.id).pipe(
      takeUntil(this.destroy$)
    ).subscribe({
      next: () => {
        this.documents = this.documents.filter(d => d.id !== document.id);
        if (this.selectedDocument?.id === document.id) this.selectedDocument = null;
        this.successMessage = 'Document deleted';
      },
      error: (err) => {
        this.error = err?.message || 'Failed to delete document';
      }
    });
  }

  getStatusBadgeClass(status: string): string {
    switch (status) {
      case 'Generating': return 'status-generating';
      case 'Ready': return 'status-ready';
      case 'Failed': return 'status-failed';
      default: return '';
    }
  }

  getStatusLabel(status: string): string {
    return status;
  }

  getProgressPercent(): number {
    return this.generationProgress?.progress || 0;
  }

  getProgressStep(): string {
    return this.generationProgress?.currentStep || 'Processing...';
  }

  formatDate(dateStr: string): string {
    const date = new Date(dateStr);
    return date.toLocaleDateString('en-US', { year: 'numeric', month: 'short', day: 'numeric', hour: '2-digit', minute: '2-digit' });
  }

  trackById(index: number, doc: TailoredDocument): string {
    return doc.id;
  }
}
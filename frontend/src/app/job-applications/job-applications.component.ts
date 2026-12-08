import { Component, OnInit, OnDestroy, ViewChild, ElementRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterModule, Router } from '@angular/router';
import { Subject, takeUntil, debounceTime, distinctUntilChanged, combineLatest } from 'rxjs';
import { JobApplicationsDataService, JobApplication, JobApplicationFilters, PagedResponse, BulkOperationRequest, BulkOperationResponse, ExportRequest } from '../services/job-applications-data.service';
import { AuthService } from '../services/auth.service';
import { SelectOptionComponent, SelectOption } from '../shared/select-option/select-option.component';
import { FilterTagComponent } from '../shared/filter-tag/filter-tag.component';
import { EmptyStateButtonComponent } from '../shared/empty-state-button/empty-state-button.component';
import { TextContentComponent } from '../shared/text-content/text-content.component';

type ApplicationStatus = 'Saved' | 'Applied' | 'Interview' | 'Offer' | 'Rejected';

@Component({
  selector: 'app-job-applications',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule, SelectOptionComponent, FilterTagComponent, EmptyStateButtonComponent, TextContentComponent],
  templateUrl: './job-applications.component.html',
  styleUrls: ['./job-applications.component.css']
})
export class JobApplicationsComponent implements OnInit, OnDestroy {
  private readonly destroy$ = new Subject<void>();
  private readonly searchSubject$ = new Subject<string>();

  applications: JobApplication[] = [];
  pagination: PagedResponse<JobApplication> | null = null;
  isLoading = false;
  error: string | null = null;

  // Filters
  filters: JobApplicationFilters = {
    pageNumber: 1,
    pageSize: 20,
    searchTerm: '',
    status: '',
    company: '',
    fromDate: undefined,
    toDate: undefined
  };

  statuses: ApplicationStatus[] = ['Saved', 'Applied', 'Interview', 'Offer', 'Rejected'];
  statusOptions = [
    { value: 'Saved', label: 'Saved' },
    { value: 'Applied', label: 'Applied' },
    { value: 'Interview', label: 'Interview' },
    { value: 'Offer', label: 'Offer' },
    { value: 'Rejected', label: 'Rejected' }
  ];
  pageSizeOptions = [
    { value: '10', label: '10 per page' },
    { value: '20', label: '20 per page' },
    { value: '50', label: '50 per page' },
    { value: '100', label: '100 per page' }
  ];

  // Bulk operations
  selectedIds = new Set<string>();
  selectAll = false;
  isBulkOperation = false;

  // Export dropdown
  showExportDropdown = false;

  // Status colors
  private readonly statusColors: Record<string, string> = {
    'Saved': '#6b7280',
    'Applied': '#3b82f6',
    'Interview': '#f59e0b',
    'Offer': '#10b981',
    'Rejected': '#ef4444'
  };

  @ViewChild('searchInput') searchInput!: ElementRef<HTMLInputElement>;

  constructor(
    private readonly jobApplicationsService: JobApplicationsDataService,
    private readonly authService: AuthService,
    private readonly router: Router
  ) {}

  ngOnInit(): void {
    this.setupSearchDebounce();
    this.loadApplications();
    this.subscribeToUpdates();
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  private setupSearchDebounce(): void {
    this.searchSubject$.pipe(
      debounceTime(300),
      distinctUntilChanged(),
      takeUntil(this.destroy$)
    ).subscribe(() => {
      this.filters.pageNumber = 1;
      this.loadApplications();
    });
  }

  private subscribeToUpdates(): void {
    this.jobApplicationsService.changes$.pipe(takeUntil(this.destroy$)).subscribe(() => {
      this.loadApplications();
    });
  }

  loadApplications(): void {
    this.isLoading = true;
    this.error = null;

    this.jobApplicationsService.getAll(this.filters).pipe(takeUntil(this.destroy$)).subscribe({
      next: (response) => {
        this.applications = response.items;
        this.pagination = response;
        this.selectedIds.clear();
        this.selectAll = false;
        this.isLoading = false;
      },
      error: (err) => {
        this.error = 'Failed to load applications';
        this.isLoading = false;
        console.error('Load applications error:', err);
      }
    });
  }

  onSearchChange(event: Event): void {
    const value = (event.target as HTMLInputElement).value;
    this.searchSubject$.next(value);
  }

  onFilterChange(): void {
    this.filters.pageNumber = 1;
    this.loadApplications();
  }

  onPageChange(page: number): void {
    if (page >= 1 && page <= (this.pagination?.totalPages || 1)) {
      this.filters.pageNumber = page;
      this.loadApplications();
    }
  }

  onPageSizeChange(): void {
    this.filters.pageNumber = 1;
    this.loadApplications();
  }

  onPageSizeSelectChange(value: string): void {
    this.filters.pageSize = +value;
    this.onPageSizeChange();
  }

  clearFilters(): void {
    this.filters = {
      pageNumber: 1,
      pageSize: this.filters.pageSize || 20,
      searchTerm: '',
      status: '',
      company: '',
      fromDate: undefined,
      toDate: undefined
    };
    if (this.searchInput) {
      this.searchInput.nativeElement.value = '';
    }
    this.loadApplications();
  }

  // Selection handlers
  toggleSelectAll(event: Event): void {
    this.selectAll = (event.target as HTMLInputElement).checked;
    if (this.selectAll) {
      this.applications.forEach(app => this.selectedIds.add(app.id));
    } else {
      this.selectedIds.clear();
    }
  }

  toggleSelection(id: string, event: Event): void {
    const checked = (event.target as HTMLInputElement).checked;
    if (checked) {
      this.selectedIds.add(id);
    } else {
      this.selectedIds.delete(id);
    }
    this.selectAll = this.selectedIds.size === this.applications.length && this.applications.length > 0;
  }

  isSelected(id: string): boolean {
    return this.selectedIds.has(id);
  }

  // Bulk operations
  async bulkUpdateStatus(status: ApplicationStatus): Promise<void> {
    if (this.selectedIds.size === 0) return;

    this.isBulkOperation = true;
    const request: BulkOperationRequest = {
      ids: Array.from(this.selectedIds),
      status
    };

    try {
      const response = await this.jobApplicationsService.bulkUpdateStatus(request).toPromise();
      this.selectedIds.clear();
      this.selectAll = false;
      this.loadApplications();
    } catch (err) {
      this.error = `Failed to update status: ${err}`;
    } finally {
      this.isBulkOperation = false;
    }
  }

  async bulkDelete(): Promise<void> {
    if (this.selectedIds.size === 0) return;
    if (!confirm(`Are you sure you want to delete ${this.selectedIds.size} application(s)? This cannot be undone.`)) {
      return;
    }

    this.isBulkOperation = true;

    try {
      const response = await this.jobApplicationsService.bulkDelete(Array.from(this.selectedIds)).toPromise();
      this.selectedIds.clear();
      this.selectAll = false;
      this.loadApplications();
    } catch (err) {
      this.error = `Failed to delete applications: ${err}`;
    } finally {
      this.isBulkOperation = false;
    }
  }

  // Navigation
  viewApplication(id: string): void {
    this.router.navigate(['/job-applications', id]);
  }

  newApplication(): void {
    this.router.navigate(['/job-applications/new']);
  }

  editApplication(id: string, event: Event): void {
    event.stopPropagation();
    this.router.navigate(['/job-applications', id, 'edit']);
  }

  async deleteSingle(id: string, event: Event): Promise<void> {
    event.stopPropagation();
    if (!confirm('Are you sure you want to delete this application? This cannot be undone.')) {
      return;
    }

    try {
      await this.jobApplicationsService.delete(id).toPromise();
      this.loadApplications();
    } catch (err) {
      this.error = `Failed to delete application: ${err}`;
    }
  }

  isOverdue(reminderAt: string): boolean {
    return new Date(reminderAt) < new Date();
  }

  // Helpers
  getStatusColor(status: string): string {
    return this.statusColors[status] || '#6b7280';
  }

  formatDate(dateStr: string): string {
    const date = new Date(dateStr);
    return date.toLocaleDateString('en-US', { year: 'numeric', month: 'short', day: 'numeric' });
  }

  getPageNumbers(): number[] {
    if (!this.pagination) return [];
    const total = this.pagination.totalPages;
    const current = this.pagination.pageNumber;
    const pages: number[] = [];

    const start = Math.max(1, current - 2);
    const end = Math.min(total, current + 2);

    for (let i = start; i <= end; i++) {
      pages.push(i);
    }
    return pages;
  }

  trackById(index: number, app: JobApplication): string {
    return app.id;
  }

  hasActiveFilters(): boolean {
    return !!(
      this.filters.searchTerm ||
      this.filters.status ||
      this.filters.company ||
      this.filters.fromDate ||
      this.filters.toDate
    );
  }

  getEndItem(): number {
    if (!this.pagination) return 0;
    return Math.min(this.pagination.pageNumber * this.pagination.pageSize, this.pagination.totalCount);
  }

  getPaginationInfo(): string {
    if (!this.pagination) return '';
    const start = (this.pagination.pageNumber - 1) * this.pagination.pageSize + 1;
    const end = this.getEndItem();
    return `Showing ${start} to ${end} of ${this.pagination.totalCount}`;
  }

  getPageAriaLabel(page: number): string {
    return `Page ${page}`;
  }

  getBulkInfoText(): string {
    return `${this.selectedIds.size} selected`;
  }

  getSelectAriaLabel(company: string): string {
    return `Select ${company} application`;
  }

  getViewAriaLabel(company: string): string {
    return `View ${company} application`;
  }

  getEditAriaLabel(company: string): string {
    return `Edit ${company} application`;
  }

  getDeleteAriaLabel(company: string): string {
    return `Delete ${company} application`;
  }

  parseDateValue(value: string): Date | undefined {
    return value ? new Date(value) : undefined;
  }

  clearSelection(): void {
    this.selectedIds.clear();
    this.selectAll = false;
  }

  emptyStateAction(): void {
    if (this.hasActiveFilters()) {
      this.clearFilters();
    } else {
      this.newApplication();
    }
  }

  getStatusLabel(status: string): string {
    return status;
  }

  // Export methods
  toggleExportDropdown(): void {
    this.showExportDropdown = !this.showExportDropdown;
  }

  async exportApplications(format: 'csv' | 'json'): Promise<void> {
    this.showExportDropdown = false;

    const request: ExportRequest = {
      searchTerm: this.filters.searchTerm || undefined,
      status: this.filters.status || undefined,
      company: this.filters.company || undefined,
      fromDate: this.filters.fromDate,
      toDate: this.filters.toDate,
      format
    };

    try {
      const blob = await this.jobApplicationsService.exportApplications(request).toPromise();
      if (blob) {
        const url = window.URL.createObjectURL(blob);
        const link = document.createElement('a');
        link.href = url;
        const timestamp = new Date().toISOString().slice(0, 19).replace(/:/g, '-');
        link.download = `job-applications-${timestamp}.${format}`;
        link.click();
        window.URL.revokeObjectURL(url);
      }
    } catch (err) {
      this.error = `Failed to export applications: ${err}`;
    }
  }
}
import { CommonModule } from '@angular/common';
import { Component, OnInit, OnDestroy, ViewChild, ElementRef } from '@angular/core';
import { FormBuilder, FormGroup, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterModule, Router } from '@angular/router';
import { Subject, takeUntil, debounceTime, distinctUntilChanged, combineLatest } from 'rxjs';
import { JobDiscoveryService, JobSearchFilters, JobSearchResult, PagedJobSearchResponse, SavedSearch, JobAlert, SyncStatus } from '../services/job-discovery.service';
import { AuthService } from '../services/auth.service';
import { environment } from '../../environments/environment';
import { SelectOptionComponent, SelectOption } from '../shared/select-option/select-option.component';
import { FilterTagComponent } from '../shared/filter-tag/filter-tag.component';
import { EmptyStateButtonComponent } from '../shared/empty-state-button/empty-state-button.component';

@Component({
  selector: 'app-job-discovery',
  standalone: true,
  imports: [CommonModule, FormsModule, ReactiveFormsModule, RouterModule, SelectOptionComponent, FilterTagComponent, EmptyStateButtonComponent],
  templateUrl: './job-discovery.component.html',
  styleUrl: './job-discovery.component.css'
})
export class JobDiscoveryComponent implements OnInit, OnDestroy {
  private readonly destroy$ = new Subject<void>();
  private readonly searchSubject$ = new Subject<JobSearchFilters>();

  jobs: JobSearchResult[] = [];
  pagination: PagedJobSearchResponse | null = null;
  isLoading = false;
  error: string | null = null;

  // Filters
  filters: JobSearchFilters = {
    query: '',
    location: '',
    remote: undefined,
    experienceLevel: [],
    jobType: [],
    salaryMin: undefined,
    salaryMax: undefined,
    datePosted: 'week',
    source: '',
    pageNumber: 1,
    pageSize: 20,
    sortBy: 'relevance'
  };

  // UI state
  showAdvancedFilters = false;
  showSavedSearches = false;
  selectedJob: JobSearchResult | null = null;
  showJobDetail = false;
  alerts: JobAlert[] = [];
  unreadAlertsCount = 0;
  syncStatus: SyncStatus | null = null;

  // Filter options
  experienceLevels = [
    { value: 'entry', label: 'Entry Level' },
    { value: 'mid', label: 'Mid Level' },
    { value: 'senior', label: 'Senior Level' },
    { value: 'lead', label: 'Lead/Principal' },
    { value: 'executive', label: 'Executive' }
  ];

  jobTypes = [
    { value: 'full-time', label: 'Full-time' },
    { value: 'part-time', label: 'Part-time' },
    { value: 'contract', label: 'Contract' },
    { value: 'internship', label: 'Internship' },
    { value: 'temporary', label: 'Temporary' }
  ];

  datePostedOptions = [
    { value: '24h', label: 'Last 24 hours' },
    { value: 'week', label: 'Last week' },
    { value: 'month', label: 'Last month' },
    { value: 'any', label: 'Any time' }
  ];

  sortOptions = [
    { value: 'relevance', label: 'Relevance' },
    { value: 'date', label: 'Date Posted' },
    { value: 'salary', label: 'Salary' }
  ];

  sourceOptions = [
    { value: '', label: 'All Sources' },
    { value: 'rss:weworkremotely', label: 'WeWorkRemotely' },
    { value: 'rss:remotive', label: 'Remotive' },
    { value: 'rss:ycombinator', label: 'Hacker News (YC)' },
    { value: 'adzuna', label: 'Adzuna' },
    { value: 'jooble', label: 'Jooble' }
  ];

  pageSizeOptions = [
    { value: '10', label: '10 per page' },
    { value: '20', label: '20 per page' },
    { value: '50', label: '50 per page' },
    { value: '100', label: '100 per page' }
  ];

  // Saved search form
  savedSearchForm: FormGroup;
  savingSearch = false;

  @ViewChild('searchInput') searchInput!: ElementRef<HTMLInputElement>;

  constructor(
    private fb: FormBuilder,
    private jobDiscoveryService: JobDiscoveryService,
    private authService: AuthService,
    private router: Router
  ) {
    this.savedSearchForm = this.fb.group({
      name: ['', [Validators.required, Validators.minLength(2)]]
    });
  }

  ngOnInit(): void {
    if (!this.authService.isLoggedIn()) {
      this.router.navigate([environment.urlFrontend.login]);
      return;
    }
    this.setupSearchDebounce();
    this.loadJobs();
    this.loadAlerts();
    this.loadSyncStatus();
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  private setupSearchDebounce(): void {
    this.searchSubject$.pipe(
      debounceTime(300),
      distinctUntilChanged((a, b) => JSON.stringify(a) === JSON.stringify(b)),
      takeUntil(this.destroy$)
    ).subscribe(filters => {
      this.filters = { ...filters, pageNumber: 1 };
      this.loadJobs();
    });
  }

  loadJobs(): void {
    this.isLoading = true;
    this.error = null;

    this.jobDiscoveryService.searchJobs(this.filters).pipe(takeUntil(this.destroy$)).subscribe({
      next: (response) => {
        this.jobs = response.items;
        this.pagination = response;
        this.isLoading = false;
      },
      error: (err) => {
        this.error = 'Failed to load jobs';
        this.isLoading = false;
        console.error('Load jobs error:', err);
      }
    });
  }

  loadAlerts(): void {
    this.jobDiscoveryService.getJobAlerts().pipe(takeUntil(this.destroy$)).subscribe({
      next: (alerts) => {
        this.alerts = alerts;
        this.unreadAlertsCount = alerts.filter(a => !a.read).length;
      },
      error: () => {}
    });
  }

  loadSyncStatus(): void {
    this.jobDiscoveryService.getSyncStatus().pipe(takeUntil(this.destroy$)).subscribe({
      next: (status) => {
        this.syncStatus = status;
      },
      error: () => {}
    });
  }

  onSearchChange(event: Event): void {
    const value = (event.target as HTMLInputElement).value;
    this.searchSubject$.next({ ...this.filters, query: value });
  }

  onFilterChange(): void {
    this.searchSubject$.next(this.filters);
  }

  onPageChange(page: number): void {
    if (page >= 1 && page <= (this.pagination?.totalPages || 1)) {
      this.filters.pageNumber = page;
      this.loadJobs();
    }
  }

  onPageSizeChange(): void {
    this.filters.pageNumber = 1;
    this.loadJobs();
  }

  clearFilters(): void {
    this.filters = {
      query: '',
      location: '',
      remote: undefined,
      experienceLevel: [],
      jobType: [],
      salaryMin: undefined,
      salaryMax: undefined,
      datePosted: 'week',
      source: '',
      pageNumber: 1,
      pageSize: this.filters.pageSize || 20,
      sortBy: 'relevance'
    };
    if (this.searchInput) {
      this.searchInput.nativeElement.value = '';
    }
    this.loadJobs();
  }

  toggleAdvancedFilters(): void {
    this.showAdvancedFilters = !this.showAdvancedFilters;
  }

  toggleSavedSearches(): void {
    this.showSavedSearches = !this.showSavedSearches;
  }

  viewJobDetail(job: JobSearchResult): void {
    this.selectedJob = job;
    this.showJobDetail = true;
    // In a real app, you'd fetch full details here
  }

  closeJobDetail(): void {
    this.showJobDetail = false;
    this.selectedJob = null;
  }

  applyToJob(job: JobSearchResult): void {
    this.router.navigate(['/job-applications/new'], {
      queryParams: {
        company: job.company,
        role: job.title,
        source: job.source,
        url: job.sourceUrl
      }
    });
  }

  saveJob(job: JobSearchResult): void {
    // Navigate to job applications with pre-filled data
    this.router.navigate(['/job-applications/new'], {
      queryParams: {
        company: job.company,
        role: job.title,
        source: job.source,
        url: job.sourceUrl,
        status: 'Saved'
      }
    });
  }

  checkDuplicate(job: JobSearchResult): void {
    this.jobDiscoveryService.checkDuplicate(job).pipe(takeUntil(this.destroy$)).subscribe({
      next: (result) => {
        if (result.isDuplicate) {
          alert(`This job appears to be a duplicate of an existing application (ID: ${result.existingJobId})`);
        } else {
          alert('No duplicate found');
        }
      },
      error: () => alert('Failed to check for duplicates')
    });
  }

  openSavedSearchModal(): void {
    this.savedSearchForm.reset();
    this.savingSearch = false;
    // In a real app, this would open a modal
    const name = prompt('Enter a name for this search:');
    if (name?.trim()) {
      this.saveSearch(name.trim());
    }
  }

  saveSearch(name: string): void {
    this.savingSearch = true;
    this.jobDiscoveryService.createSavedSearch({
      name,
      filters: { ...this.filters },
      alertEnabled: false,
      alertFrequency: 'daily'
    }).pipe(takeUntil(this.destroy$)).subscribe({
      next: () => {
        this.savingSearch = false;
        alert('Search saved successfully!');
      },
      error: (err) => {
        this.savingSearch = false;
        alert('Failed to save search: ' + (err?.message || 'Unknown error'));
      }
    });
  }

  getMatchingScore(job: JobSearchResult): number {
    return job.matchingScore ?? 0;
  }

  getMatchingScoreLabel(score: number): string {
    if (score >= 80) return 'Excellent Match';
    if (score >= 60) return 'Good Match';
    if (score >= 40) return 'Fair Match';
    return 'Low Match';
  }

  getMatchingScoreClass(score: number): string {
    if (score >= 80) return 'score-excellent';
    if (score >= 60) return 'score-good';
    if (score >= 40) return 'score-fair';
    return 'score-low';
  }

  hasActiveFilters(): boolean {
    return !!(
      this.filters.query ||
      this.filters.location ||
      this.filters.remote !== undefined ||
      (this.filters.experienceLevel?.length ?? 0) > 0 ||
      (this.filters.jobType?.length ?? 0) > 0 ||
      this.filters.salaryMin !== undefined ||
      this.filters.salaryMax !== undefined ||
      this.filters.datePosted !== 'week' ||
      this.filters.source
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

  formatSalary(min?: number, max?: number, currency = 'USD'): string {
    if (!min && !max) return 'Not specified';
    const format = (val: number) => new Intl.NumberFormat('en-US', {
      style: 'currency',
      currency,
      maximumFractionDigits: 0
    }).format(val);

    if (min && max) return `${format(min)} - ${format(max)}`;
    if (min) return `From ${format(min)}`;
    return `Up to ${format(max!)}`;
  }

  formatDate(dateStr: string): string {
    const date = new Date(dateStr);
    return date.toLocaleDateString('en-US', { year: 'numeric', month: 'short', day: 'numeric' });
  }

  getJobTypeLabels(types: string[]): string {
    return types.map(t => t.replace('-', ' ').replace(/\b\w/g, c => c.toUpperCase())).join(', ');
  }

  trackById(index: number, job: JobSearchResult): string {
    return job.id;
  }

  markAlertAsRead(alert: JobAlert): void {
    this.jobDiscoveryService.markAlertAsRead(alert.id).pipe(takeUntil(this.destroy$)).subscribe({
      next: () => {
        alert.read = true;
        this.unreadAlertsCount = Math.max(0, this.unreadAlertsCount - 1);
      }
    });
  }

  dismissAlert(alert: JobAlert): void {
    this.jobDiscoveryService.dismissAlert(alert.id).pipe(takeUntil(this.destroy$)).subscribe({
      next: () => {
        this.alerts = this.alerts.filter(a => a.id !== alert.id);
        if (!alert.read) {
          this.unreadAlertsCount = Math.max(0, this.unreadAlertsCount - 1);
        }
      }
    });
  }

  onLocationChange(event: Event): void {
    const value = (event.target as HTMLInputElement).value;
    this.searchSubject$.next({ ...this.filters, location: value });
  }

  toggleExperienceLevel(value: string, event: Event): void {
    const checked = (event.target as HTMLInputElement).checked;
    const current = this.filters.experienceLevel || [];
    const updated = checked
      ? [...current, value]
      : current.filter(v => v !== value);
    this.searchSubject$.next({ ...this.filters, experienceLevel: updated });
  }

  removeExperienceLevel(value: string): void {
    const updated = (this.filters.experienceLevel || []).filter(v => v !== value);
    this.searchSubject$.next({ ...this.filters, experienceLevel: updated });
  }

  getExperienceLabel(value: string): string {
    const found = this.experienceLevels.find(l => l.value === value);
    return found?.label || value;
  }

  toggleJobType(value: string, event: Event): void {
    const checked = (event.target as HTMLInputElement).checked;
    const current = this.filters.jobType || [];
    const updated = checked
      ? [...current, value]
      : current.filter(v => v !== value);
    this.searchSubject$.next({ ...this.filters, jobType: updated });
  }

  removeJobType(value: string): void {
    const updated = (this.filters.jobType || []).filter(v => v !== value);
    this.searchSubject$.next({ ...this.filters, jobType: updated });
  }

  getJobTypeLabel(value: string): string {
    const found = this.jobTypes.find(t => t.value === value);
    return found?.label || value;
  }

  getSourceLabel(value: string): string {
    const found = this.sourceOptions.find(s => s.value === value);
    return found?.label || value.replace('rss:', '').replace('html-scraper:', '');
  }

  getSourceDisplay(job: JobSearchResult): string {
    // Parse source like "rss:weworkremotely" -> "WeWorkRemotely"
    if (job.source.startsWith('rss:')) {
      return job.source.substring(4);
    }
    if (job.source.startsWith('html-scraper:')) {
      return job.source.substring(13);
    }
    return job.source;
  }

  clearSalary(): void {
    this.searchSubject$.next({ ...this.filters, salaryMin: undefined, salaryMax: undefined });
  }

  onSalaryMinChange(event: Event): void {
    const value = (event.target as HTMLInputElement).value;
    const num = value ? parseInt(value, 10) : undefined;
    this.searchSubject$.next({ ...this.filters, salaryMin: num });
  }

  onSalaryMaxChange(event: Event): void {
    const value = (event.target as HTMLInputElement).value;
    const num = value ? parseInt(value, 10) : undefined;
    this.searchSubject$.next({ ...this.filters, salaryMax: num });
  }

  onRemoteChange(event: Event, value: boolean): void {
    const checked = (event.target as HTMLInputElement).checked;
    const remote = checked ? value : undefined;
    this.searchSubject$.next({ ...this.filters, remote });
  }
}
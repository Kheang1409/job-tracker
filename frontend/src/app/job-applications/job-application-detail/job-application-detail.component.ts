import { Component, OnInit, OnDestroy, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router, ActivatedRoute, RouterModule } from '@angular/router';
import { Subject, takeUntil } from 'rxjs';
import { JobApplicationsDataService, JobApplication } from '../../services/job-applications-data.service';
import { AuthService } from '../../services/auth.service';
import { TextContentDirective } from '../../directives/text-content.directive';

@Component({
  selector: 'app-job-application-detail',
  standalone: true,
  imports: [CommonModule, RouterModule, TextContentDirective],
  templateUrl: './job-application-detail.component.html',
  styleUrls: ['./job-application-detail.component.css']
})
export class JobApplicationDetailComponent implements OnInit, OnDestroy {
  private readonly destroy$ = new Subject<void>();
  private readonly jobApplicationsService = inject(JobApplicationsDataService);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  application: JobApplication | null = null;
  isLoading = true;
  error: string | null = null;

  // Status colors
  private readonly statusColors: Record<string, string> = {
    'Saved': '#6b7280',
    'Applied': '#2563eb',
    'Interview': '#f59e0b',
    'Offer': '#10b981',
    'Rejected': '#ef4444'
  };

  ngOnInit(): void {
    this.route.paramMap.pipe(takeUntil(this.destroy$)).subscribe(params => {
      const id = params.get('id');
      if (id) {
        this.loadApplication(id);
      } else {
        this.error = 'Application ID not provided';
        this.isLoading = false;
      }
    });
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  private loadApplication(id: string): void {
    this.isLoading = true;
    this.error = null;

    this.jobApplicationsService.getAll({ pageNumber: 1, pageSize: 1 }).pipe(takeUntil(this.destroy$)).subscribe({
      next: (response) => {
        const app = response.items.find(a => a.id === id);
        if (app) {
          this.application = app;
        } else {
          this.error = 'Application not found';
        }
        this.isLoading = false;
      },
      error: () => {
        this.error = 'Failed to load application';
        this.isLoading = false;
      }
    });
  }

  getStatusColor(status: string): string {
    return this.statusColors[status] || '#6b7280';
  }

  isOverdue(reminderAt: string): boolean {
    return new Date(reminderAt) < new Date();
  }

  formatDate(dateStr: string): string {
    const date = new Date(dateStr);
    return date.toLocaleDateString('en-US', { year: 'numeric', month: 'long', day: 'numeric' });
  }

  formatDateTime(dateStr: string): string {
    const date = new Date(dateStr);
    return date.toLocaleDateString('en-US', { year: 'numeric', month: 'long', day: 'numeric', hour: '2-digit', minute: '2-digit' });
  }

  editApplication(): void {
    if (this.application) {
      this.router.navigate(['/job-applications', this.application.id, 'edit']);
    }
  }

  async deleteApplication(): Promise<void> {
    if (!this.application) return;

    if (!confirm('Are you sure you want to delete this application? This cannot be undone.')) {
      return;
    }

    try {
      await this.jobApplicationsService.delete(this.application.id).toPromise();
      this.router.navigate(['/job-applications']);
    } catch (err) {
      this.error = 'Failed to delete application';
    }
  }

  goBack(): void {
    this.router.navigate(['/job-applications']);
  }
}
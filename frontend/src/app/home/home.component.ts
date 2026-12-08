import { CommonModule } from '@angular/common';
import { Component, OnDestroy } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { JobApplicationsDataService, PagedResponse } from '../services/job-applications-data.service';
import { ApplicationStatus, JobApplication, JobApplicationRequest } from '../classes/job-application';
import { Subscription } from 'rxjs';

interface StatusSummary {
  status: ApplicationStatus;
  count: number;
  percent: number;
}

interface ActivityPoint {
  label: string;
  count: number;
}

@Component({
  selector: 'app-home',
  imports: [CommonModule, FormsModule],
  templateUrl: './home.component.html',
  styleUrl: './home.component.css'
})
export class HomeComponent implements OnDestroy {
  readonly statuses: ApplicationStatus[] = ['Saved', 'Applied', 'Interview', 'Offer', 'Rejected'];
  readonly sources = ['LinkedIn', 'Indeed', 'Company site', 'Referral', 'Other'];
  applications: JobApplication[] = [];
  isFormOpen = false;
  formError = '';
  newApplication: JobApplicationRequest = this.emptyApplication();
  private readonly updatesSubscription: Subscription;

  constructor(private readonly applicationsService: JobApplicationsDataService) {
    this.applicationsService.connectToUpdates();
    this.updatesSubscription = this.applicationsService.changes$.subscribe(change => {
      if (change.type === 'delete') {
        this.applications = this.applications.filter(application => application.id !== change.id);
      } else {
        this.upsertApplication(change.application);
      }
    });
    this.applicationsService.getAll().subscribe({
      next: (response: PagedResponse<JobApplication>) => this.applications = response.items,
      error: error => this.formError = error?.message || 'Unable to load your applications.'
    });
  }

  ngOnDestroy(): void {
    this.updatesSubscription.unsubscribe();
    this.applicationsService.disconnectFromUpdates();
  }

  get activeApplications(): JobApplication[] {
    return this.applications.filter(application => !['Offer', 'Rejected'].includes(application.status));
  }

  get interviewCount(): number {
    return this.applications.filter(application => application.status === 'Interview').length;
  }

  get responseRate(): number {
    const decided = this.applications.filter(application => ['Interview', 'Offer', 'Rejected'].includes(application.status)).length;
    const positive = this.applications.filter(application => ['Interview', 'Offer'].includes(application.status)).length;
    return decided ? Math.round((positive / decided) * 100) : 0;
  }

  get statusSummary(): StatusSummary[] {
    const total = this.applications.length;
    return this.statuses.map(status => {
      const count = this.applications.filter(application => application.status === status).length;
      return { status, count, percent: total ? Math.round((count / total) * 100) : 0 };
    });
  }

  get activityByMonth(): ActivityPoint[] {
    const now = new Date();
    const months: ActivityPoint[] = [];
    for (let offset = 5; offset >= 0; offset -= 1) {
      const date = new Date(now.getFullYear(), now.getMonth() - offset, 1);
      const month = date.toLocaleDateString('en-US', { month: 'short' });
      const count = this.applications.filter(application => {
        const appliedDate = new Date(`${application.appliedOn}T00:00:00`);
        return appliedDate.getFullYear() === date.getFullYear() && appliedDate.getMonth() === date.getMonth();
      }).length;
      months.push({ label: month, count });
    }
    return months;
  }

  get maxMonthlyApplications(): number {
    return Math.max(...this.activityByMonth.map(point => point.count), 1);
  }

  statusBarClass(status: ApplicationStatus): string {
    return {
      Saved: 'bar-saved',
      Applied: 'bar-applied',
      Interview: 'bar-interview',
      Offer: 'bar-offer',
      Rejected: 'bar-rejected'
    }[status];
  }

  openForm(): void {
    this.formError = '';
    this.isFormOpen = true;
  }

  closeForm(): void {
    this.isFormOpen = false;
    this.formError = '';
  }

  addApplication(): void {
    if (!this.newApplication.company.trim() || !this.newApplication.role.trim()) {
      this.formError = 'Add a company and role to start tracking this application.';
      return;
    }

    this.applicationsService.create(this.newApplication).subscribe({
      next: application => {
        this.upsertApplication(application);
        this.newApplication = this.emptyApplication();
        this.closeForm();
      },
      error: error => this.formError = error?.message || 'Unable to save this application.'
    });
  }

  updateStatus(application: JobApplication, status: ApplicationStatus): void {
    const request = this.toRequest({ ...application, status });
    this.applicationsService.update(application.id, request).subscribe({
      next: updated => this.upsertApplication(updated),
      error: error => this.formError = error?.message || 'Unable to update this application.'
    });
  }

  removeApplication(id: string): void {
    this.applicationsService.delete(id).subscribe({
      next: () => this.applications = this.applications.filter(application => application.id !== id),
      error: error => this.formError = error?.message || 'Unable to remove this application.'
    });
  }

  trackById(_: number, application: JobApplication): string {
    return application.id;
  }

  private emptyApplication(): JobApplicationRequest {
    return {
      company: '',
      role: '',
      source: 'LinkedIn',
      status: 'Applied',
      appliedOn: new Date().toISOString().slice(0, 10),
      url: '',
      notes: '',
      reminderAt: null
    };
  }

  private toRequest(application: JobApplication): JobApplicationRequest {
    const { id, ...request } = application;
    return request;
  }

  private upsertApplication(updated: JobApplication): void {
    const index = this.applications.findIndex(application => application.id === updated.id);
    this.applications = index === -1
      ? [updated, ...this.applications]
      : this.applications.map(application => application.id === updated.id ? updated : application);
  }
}

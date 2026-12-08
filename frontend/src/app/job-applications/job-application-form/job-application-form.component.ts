import { Component, OnInit, OnDestroy, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule, ReactiveFormsModule, FormBuilder, Validators } from '@angular/forms';
import { Router, ActivatedRoute, RouterModule } from '@angular/router';
import { Subject, takeUntil } from 'rxjs';
import { JobApplicationsDataService, JobApplication, JobApplicationRequest } from '../../services/job-applications-data.service';
import { AuthService } from '../../services/auth.service';
import { TextContentDirective } from '../../directives/text-content.directive';

type ApplicationStatus = 'Saved' | 'Applied' | 'Interview' | 'Offer' | 'Rejected';

@Component({
  selector: 'app-job-application-form',
  standalone: true,
  imports: [CommonModule, FormsModule, ReactiveFormsModule, RouterModule, TextContentDirective],
  templateUrl: './job-application-form.component.html',
  styleUrls: ['./job-application-form.component.css']
})
export class JobApplicationFormComponent implements OnInit, OnDestroy {
  private readonly destroy$ = new Subject<void>();
  private readonly fb = inject(FormBuilder);
  private readonly jobApplicationsService = inject(JobApplicationsDataService);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  isEditing = false;
  applicationId: string | null = null;
  isLoading = false;
  isSubmitting = false;
  error: string | null = null;

  statuses: ApplicationStatus[] = ['Saved', 'Applied', 'Interview', 'Offer', 'Rejected'];
  sources = ['LinkedIn', 'Indeed', 'Company Website', 'Referral', 'Glassdoor', 'Other'];

  readonly today = new Date().toISOString().split('T')[0];

  form = this.fb.group({
    company: ['', [Validators.required, Validators.maxLength(100)]],
    role: ['', [Validators.required, Validators.maxLength(100)]],
    source: ['', Validators.required],
    status: ['Saved' as ApplicationStatus, Validators.required],
    appliedOn: ['', Validators.required],
    url: ['', [Validators.maxLength(500)]],
    notes: ['', [Validators.maxLength(2000)]],
    reminderAt: ['']
  });

  ngOnInit(): void {
    this.route.paramMap.pipe(takeUntil(this.destroy$)).subscribe(params => {
      const id = params.get('id');
      if (id) {
        this.isEditing = true;
        this.applicationId = id;
        this.loadApplication(id);
      } else {
        this.setDefaultDate();
      }
    });
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  private setDefaultDate(): void {
    this.form.patchValue({ appliedOn: this.today });
  }

  private loadApplication(id: string): void {
    this.isLoading = true;
    this.jobApplicationsService.getAll({ pageNumber: 1, pageSize: 1 }).pipe(takeUntil(this.destroy$)).subscribe({
      next: (response) => {
        const app = response.items.find(a => a.id === id);
        if (app) {
          this.patchForm(app);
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

  private patchForm(app: JobApplication): void {
    this.form.patchValue({
      company: app.company,
      role: app.role,
      source: app.source,
      status: app.status,
      appliedOn: app.appliedOn ? new Date(app.appliedOn).toISOString().split('T')[0] : '',
      url: app.url || '',
      notes: app.notes || '',
      reminderAt: app.reminderAt ? new Date(app.reminderAt).toISOString().slice(0, 16) : ''
    });
  }

  async onSubmit(): Promise<void> {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.isSubmitting = true;
    this.error = null;

    const formValue = this.form.value;
    const request: JobApplicationRequest = {
      company: formValue.company!,
      role: formValue.role!,
      source: formValue.source!,
      status: formValue.status!,
      appliedOn: formValue.appliedOn!,
      url: formValue.url || '',
      notes: formValue.notes || '',
      reminderAt: formValue.reminderAt || null
    };

    try {
      if (this.isEditing && this.applicationId) {
        await this.jobApplicationsService.update(this.applicationId, request).toPromise();
      } else {
        await this.jobApplicationsService.create(request).toPromise();
      }
      this.router.navigate(['/job-applications']);
    } catch (err) {
      this.error = this.isEditing ? 'Failed to update application' : 'Failed to create application';
    } finally {
      this.isSubmitting = false;
    }
  }

  onCancel(): void {
    this.router.navigate(['/job-applications']);
  }

  getErrorMessage(controlName: string): string {
    const control = this.form.get(controlName);
    if (control?.hasError('required')) return `${this.getFieldLabel(controlName)} is required`;
    if (control?.hasError('maxlength')) return `${this.getFieldLabel(controlName)} is too long`;
    return '';
  }

  private getFieldLabel(controlName: string): string {
    const labels: Record<string, string> = {
      company: 'Company',
      role: 'Role',
      source: 'Source',
      status: 'Status',
      appliedOn: 'Applied date',
      url: 'URL',
      notes: 'Notes',
      reminderAt: 'Reminder'
    };
    return labels[controlName] || controlName;
  }

  getFormTitle(): string {
    return this.isEditing ? 'Edit Application' : 'New Application';
  }

  getFormSubtitle(): string {
    return this.isEditing ? 'Update your job application details' : 'Add a new job application to track';
  }

  getSubmitButtonText(): string {
    return this.isEditing ? 'Update Application' : 'Create Application';
  }
}
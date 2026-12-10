import { Component, OnInit, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { Subject, takeUntil, combineLatest } from 'rxjs';
import { JobApplicationsDataService, JobApplication, JobApplicationStatistics, PagedResponse, JobApplicationFilters } from '../services/job-applications-data.service';
import { AuthService } from '../services/auth.service';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [CommonModule, RouterModule],
  templateUrl: './dashboard.component.html',
  styleUrls: ['./dashboard.component.css']
})
export class DashboardComponent implements OnInit, OnDestroy {
  private readonly destroy$ = new Subject<void>();

  statistics: JobApplicationStatistics | null = null;
  recentApplications: JobApplication[] = [];
  isLoading = true;
  error: string | null = null;

  // Chart data
  statusChartData: { label: string; value: number; color: string }[] = [];
  monthlyChartData: { label: string; value: number }[] = [];
  sourceChartData: { label: string; value: number }[] = [];

  // Status colors
  private readonly statusColors: Record<string, string> = {
    'Saved': '#6b7280',
    'Applied': '#2563eb',
    'Interview': '#f59e0b',
    'Offer': '#10b981',
    'Rejected': '#ef4444'
  };

  // Donut chart calculations
  private readonly donutRadius = 40;
  private readonly donutCircumference = 2 * Math.PI * this.donutRadius;

  constructor(
    private readonly jobApplicationsService: JobApplicationsDataService,
    private readonly authService: AuthService
  ) {}

  ngOnInit(): void {
    this.loadDashboardData();
    this.subscribeToUpdates();
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  loadDashboardData(): void {
    this.isLoading = true;
    this.error = null;

    combineLatest([
      this.jobApplicationsService.getStatistics(),
      this.jobApplicationsService.getAll({ pageNumber: 1, pageSize: 5 })
    ]).pipe(takeUntil(this.destroy$)).subscribe({
      next: ([stats, recent]) => {
        this.statistics = stats;
        this.recentApplications = recent.items;
        this.prepareChartData();
        this.isLoading = false;
      },
      error: (err) => {
        this.error = 'Failed to load dashboard data';
        this.isLoading = false;
        console.error('Dashboard load error:', err);
      }
    });
  }

  private subscribeToUpdates(): void {
    this.jobApplicationsService.changes$.pipe(takeUntil(this.destroy$)).subscribe(() => {
      this.loadDashboardData();
    });
  }

  private prepareChartData(): void {
    if (!this.statistics) return;

    // Status distribution chart
    this.statusChartData = [
      { label: 'Saved', value: this.statistics.savedCount, color: this.statusColors['Saved'] },
      { label: 'Applied', value: this.statistics.appliedCount, color: this.statusColors['Applied'] },
      { label: 'Interview', value: this.statistics.interviewCount, color: this.statusColors['Interview'] },
      { label: 'Offer', value: this.statistics.offerCount, color: this.statusColors['Offer'] },
      { label: 'Rejected', value: this.statistics.rejectedCount, color: this.statusColors['Rejected'] }
    ].filter(item => item.value > 0);

    // Monthly applications chart (last 6 months)
    const monthlyData = Object.entries(this.statistics.applicationsByMonth)
      .sort(([a], [b]) => a.localeCompare(b))
      .slice(-6);
    this.monthlyChartData = monthlyData.map(([month, count]) => ({
      label: this.formatMonth(month),
      value: count
    }));

    // Source distribution chart
    this.sourceChartData = Object.entries(this.statistics.applicationsBySource)
      .sort(([, a], [, b]) => b - a)
      .slice(0, 5)
      .map(([source, count]) => ({ label: source || 'Unknown', value: count }));
  }

  private formatMonth(monthStr: string): string {
    const [year, month] = monthStr.split('-').map(Number);
    const date = new Date(year, month - 1);
    return date.toLocaleDateString('en-US', { month: 'short', year: '2-digit' });
  }

  getStatusColor(status: string): string {
    return this.statusColors[status] || '#6b7280';
  }

  getStatusProgress(status: string): number {
    if (!this.statistics || this.statistics.totalApplications === 0) return 0;
    const count = this.getStatusCount(status);
    return (count / this.statistics.totalApplications) * 100;
  }

  private getStatusCount(status: string): number {
    if (!this.statistics) return 0;
    switch (status) {
      case 'Saved': return this.statistics.savedCount;
      case 'Applied': return this.statistics.appliedCount;
      case 'Interview': return this.statistics.interviewCount;
      case 'Offer': return this.statistics.offerCount;
      case 'Rejected': return this.statistics.rejectedCount;
      default: return 0;
    }
  }

  // Donut chart helpers
  getSegmentDashArray(segment: { value: number }): string {
    if (!this.statistics || this.statistics.totalApplications === 0) return '0 100';
    const percentage = segment.value / this.statistics.totalApplications;
    const dashArray = percentage * this.donutCircumference;
    return `${dashArray} ${this.donutCircumference}`;
  }

  getSegmentDashOffset(index: number): number {
    if (!this.statistics || this.statistics.totalApplications === 0) return 0;
    let offset = 0;
    for (let i = 0; i < index; i++) {
      const percentage = this.statusChartData[i].value / this.statistics.totalApplications;
      offset += percentage * this.donutCircumference;
    }
    return offset;
  }

  // Bar chart helper
  getBarHeight(value: number): number {
    if (!this.monthlyChartData.length) return 0;
    const maxValue = Math.max(...this.monthlyChartData.map(m => m.value));
    if (maxValue === 0) return 0;
    return (value / maxValue) * 100;
  }

  // Date formatting
  formatDate(dateStr: string): string {
    const date = new Date(dateStr);
    return date.toLocaleDateString('en-US', { year: 'numeric', month: 'short', day: 'numeric' });
  }

  trackById(index: number, app: JobApplication): string {
    return app.id;
  }
}
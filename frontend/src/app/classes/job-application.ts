export type ApplicationStatus = 'Saved' | 'Applied' | 'Interview' | 'Offer' | 'Rejected';

export interface JobApplication {
  id: string;
  company: string;
  role: string;
  source: string;
  status: ApplicationStatus;
  appliedOn: string;
  url: string;
  notes: string;
  reminderAt: string | null;
  createdAt: string;
  modifiedAt: string;
}

export type JobApplicationRequest = Omit<JobApplication, 'id' | 'createdAt' | 'modifiedAt'>;

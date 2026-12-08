import { CommonModule } from '@angular/common';
import { Component, OnInit, OnDestroy, ViewChild, ElementRef } from '@angular/core';
import { FormBuilder, FormGroup, FormsModule, ReactiveFormsModule, Validators, FormArray } from '@angular/forms';
import { Subject, takeUntil, finalize } from 'rxjs';
import { MasterProfileService, MasterProfile, MasterProfileStatus, ExtractedProfileData, ApprovedProfileData, ExtractedExperience, ExtractedEducation, ExtractedProject, ExtractedCertification, ExtractedLanguage, ExtractedLink, ApprovedExperience, ApprovedEducation, ApprovedProject, ApprovedCertification, ApprovedLanguage, ApprovedLink } from '../services/master-profile.service';
import { AuthService } from '../services/auth.service';
import { Router } from '@angular/router';
import { environment } from '../../environments/environment';

@Component({
  selector: 'app-master-profile',
  standalone: true,
  imports: [CommonModule, FormsModule, ReactiveFormsModule],
  templateUrl: './master-profile.component.html',
  styleUrl: './master-profile.component.css'
})
export class MasterProfileComponent implements OnInit, OnDestroy {
  private readonly destroy$ = new Subject<void>();

  masterProfile: MasterProfile | null = null;
  isLoading = false;
  error: string | null = null;
  successMessage: string | null = null;

  // Upload state
  selectedFile: File | null = null;
  uploadProgress = 0;
  isUploading = false;

  // Extraction polling
  extractionStatus: { status: string; progress: number; error: string | null } | null = null;
  pollingInterval: ReturnType<typeof setInterval> | null = null;

  // Review state
  reviewForm: FormGroup;
  activeTab = 'personal';
  showDifferences = false;

  tabs = [
    { id: 'personal', label: 'Personal Info', icon: '👤' },
    { id: 'experience', label: 'Experience', icon: '💼' },
    { id: 'education', label: 'Education', icon: '🎓' },
    { id: 'projects', label: 'Projects', icon: '🚀' },
    { id: 'skills', label: 'Skills', icon: '🛠️' },
    { id: 'certifications', label: 'Certifications', icon: '📜' },
    { id: 'languages', label: 'Languages', icon: '🌐' },
    { id: 'links', label: 'Links', icon: '🔗' },
  ];

  @ViewChild('fileInput') fileInput!: ElementRef<HTMLInputElement>;

  constructor(
    private fb: FormBuilder,
    private masterProfileService: MasterProfileService,
    private authService: AuthService,
    private router: Router
  ) {
    this.reviewForm = this.createReviewForm();
  }

  ngOnInit(): void {
    if (!this.authService.isLoggedIn()) {
      this.router.navigate([environment.urlFrontend.login]);
      return;
    }
    this.loadMasterProfile();
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
    this.stopPolling();
  }

  private createReviewForm(): FormGroup {
    return this.fb.group({
      firstName: ['', Validators.required],
      lastName: ['', Validators.required],
      email: ['', [Validators.required, Validators.email]],
      phone: [''],
      location: [''],
      summary: [''],
      skills: this.fb.array([]),
      experiences: this.fb.array([]),
      education: this.fb.array([]),
      projects: this.fb.array([]),
      certifications: this.fb.array([]),
      languages: this.fb.array([]),
      links: this.fb.array([])
    });
  }

  private createExperienceFormGroup(data?: Partial<ApprovedExperience>): FormGroup {
    return this.fb.group({
      company: [data?.company || '', Validators.required],
      position: [data?.position || '', Validators.required],
      startDate: [data?.startDate || '', Validators.required],
      endDate: [data?.endDate || ''],
      isCurrent: [data?.isCurrent || false],
      description: [data?.description || ''],
      location: [data?.location || ''],
      bulletPoints: this.fb.array((data?.bulletPoints || []).map(bp => this.fb.control(bp)))
    });
  }

  private createEducationFormGroup(data?: Partial<ApprovedEducation>): FormGroup {
    return this.fb.group({
      institution: [data?.institution || '', Validators.required],
      degree: [data?.degree || '', Validators.required],
      fieldOfStudy: [data?.fieldOfStudy || ''],
      startDate: [data?.startDate || '', Validators.required],
      endDate: [data?.endDate || ''],
      gpa: [data?.gpa || ''],
      location: [data?.location || '']
    });
  }

  private createProjectFormGroup(data?: Partial<ApprovedProject>): FormGroup {
    return this.fb.group({
      name: [data?.name || '', Validators.required],
      description: [data?.description || ''],
      startDate: [data?.startDate || ''],
      endDate: [data?.endDate || ''],
      url: [data?.url || ''],
      technologies: this.fb.array((data?.technologies || []).map(t => this.fb.control(t)))
    });
  }

  private createCertificationFormGroup(data?: Partial<ApprovedCertification>): FormGroup {
    return this.fb.group({
      name: [data?.name || '', Validators.required],
      issuer: [data?.issuer || '', Validators.required],
      issueDate: [data?.issueDate || '', Validators.required],
      expiryDate: [data?.expiryDate || ''],
      credentialId: [data?.credentialId || ''],
      url: [data?.url || '']
    });
  }

  private createLanguageFormGroup(data?: Partial<ApprovedLanguage>): FormGroup {
    return this.fb.group({
      language: [data?.language || '', Validators.required],
      proficiency: [data?.proficiency || '', Validators.required]
    });
  }

  private createLinkFormGroup(data?: Partial<ApprovedLink>): FormGroup {
    return this.fb.group({
      type: [data?.type || '', Validators.required],
      url: [data?.url || '', [Validators.required, Validators.pattern(/^https?:\/\/.+/)]],
      label: [data?.label || '']
    });
  }

  // FormArray getters
  get skillsArray(): FormArray { return this.reviewForm.get('skills') as FormArray; }
  get experiencesArray(): FormArray { return this.reviewForm.get('experiences') as FormArray; }
  get educationArray(): FormArray { return this.reviewForm.get('education') as FormArray; }
  get projectsArray(): FormArray { return this.reviewForm.get('projects') as FormArray; }
  get certificationsArray(): FormArray { return this.reviewForm.get('certifications') as FormArray; }
  get languagesArray(): FormArray { return this.reviewForm.get('languages') as FormArray; }
  get linksArray(): FormArray { return this.reviewForm.get('links') as FormArray; }

  getExperienceBulletPoints(expIndex: number): FormArray {
    return this.experiencesArray.at(expIndex).get('bulletPoints') as FormArray;
  }

  getProjectTechnologies(projIndex: number): FormArray {
    return this.projectsArray.at(projIndex).get('technologies') as FormArray;
  }

  loadMasterProfile(): void {
    this.isLoading = true;
    this.error = null;
    this.masterProfileService.getMasterProfile().pipe(
      takeUntil(this.destroy$),
      finalize(() => this.isLoading = false)
    ).subscribe({
      next: (profile) => {
        this.masterProfile = profile;
        if (profile.status === 'PendingReview' && profile.extractedData) {
          this.startExtractionPolling(profile.id);
        } else if (profile.extractedData) {
          this.populateReviewForm(profile.extractedData);
        } else if (profile.approvedData) {
          this.populateReviewFormFromApproved(profile.approvedData);
        }
      },
      error: (err) => {
        if (err.status === 404) {
          this.masterProfile = null;
        } else {
          this.error = err?.message || 'Failed to load master profile';
        }
      }
    });
  }

  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    if (input.files && input.files.length > 0) {
      const file = input.files[0];
      this.validateFile(file);
      if (!this.error) {
        this.selectedFile = file;
      }
    }
  }

  private validateFile(file: File): void {
    const allowedTypes = ['application/pdf', 'application/msword', 'application/vnd.openxmlformats-officedocument.wordprocessingml.document'];
    const maxSize = 10 * 1024 * 1024; // 10MB

    if (!allowedTypes.includes(file.type)) {
      this.error = 'Invalid file type. Please upload a PDF, DOC, or DOCX file.';
      return;
    }

    if (file.size > maxSize) {
      this.error = 'File size exceeds 10MB limit.';
      return;
    }

    this.error = null;
  }

  triggerFileInput(): void {
    this.fileInput?.nativeElement?.click();
  }

  removeSelectedFile(): void {
    this.selectedFile = null;
    this.error = null;
    if (this.fileInput) {
      this.fileInput.nativeElement.value = '';
    }
  }

  uploadResume(): void {
    if (!this.selectedFile) return;

    this.isUploading = true;
    this.uploadProgress = 0;
    this.error = null;
    this.successMessage = null;

    // Simulate progress (since we can't easily track upload progress with HttpClient.post)
    const progressInterval = setInterval(() => {
      if (this.uploadProgress < 90) {
        this.uploadProgress += 10;
      }
    }, 200);

    this.masterProfileService.uploadResume(this.selectedFile).pipe(
      takeUntil(this.destroy$),
      finalize(() => {
        clearInterval(progressInterval);
        this.isUploading = false;
        this.uploadProgress = 100;
      })
    ).subscribe({
      next: (response) => {
        const fileName = this.selectedFile?.name || '';
        const fileType = this.selectedFile?.type || '';
        const fileSize = this.selectedFile?.size || 0;

        this.successMessage = 'Resume uploaded successfully! Extraction in progress...';
        this.selectedFile = null;
        if (this.fileInput) {
          this.fileInput.nativeElement.value = '';
        }
        this.masterProfile = {
          ...response,
          id: response.masterProfileId,
          userId: '',
          status: 'PendingReview',
          originalResumeFileName: fileName,
          originalResumeContentType: fileType,
          originalResumeSize: fileSize,
          extractedData: response.extractedData,
          approvedData: null,
          createdAt: new Date().toISOString(),
          updatedAt: new Date().toISOString(),
          approvedAt: null
        } as MasterProfile;
        this.startExtractionPolling(response.masterProfileId);
      },
      error: (err) => {
        this.error = err?.message || 'Failed to upload resume';
        this.uploadProgress = 0;
      }
    });
  }

  private startExtractionPolling(masterProfileId: string): void {
    this.stopPolling();
    this.extractionStatus = { status: 'Processing', progress: 0, error: null };

    this.pollingInterval = setInterval(() => {
      this.masterProfileService.getExtractionStatus(masterProfileId).pipe(
        takeUntil(this.destroy$)
      ).subscribe({
        next: (status) => {
          this.extractionStatus = {
            status: status.status,
            progress: status.progress,
            error: status.error
          };

          if (status.status === 'Completed') {
            this.stopPolling();
            this.loadMasterProfile(); // Reload to get extracted data
          } else if (status.status === 'Failed') {
            this.stopPolling();
            this.error = status.error || 'Extraction failed';
          }
        },
        error: () => {
          this.stopPolling();
          this.error = 'Failed to check extraction status';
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

  populateReviewForm(data: ExtractedProfileData): void {
    this.reviewForm.patchValue({
      firstName: data.firstName,
      lastName: data.lastName,
      email: data.email,
      phone: data.phone,
      location: data.location,
      summary: data.summary
    });

    // Populate skills
    this.skillsArray.clear();
    data.skills.forEach(skill => this.skillsArray.push(this.fb.control(skill)));

    // Populate experiences
    this.experiencesArray.clear();
    data.experiences.forEach(exp => this.experiencesArray.push(this.createExperienceFormGroup(exp)));

    // Populate education
    this.educationArray.clear();
    data.education.forEach(edu => this.educationArray.push(this.createEducationFormGroup(edu)));

    // Populate projects
    this.projectsArray.clear();
    data.projects.forEach(proj => this.projectsArray.push(this.createProjectFormGroup(proj)));

    // Populate certifications
    this.certificationsArray.clear();
    data.certifications.forEach(cert => this.certificationsArray.push(this.createCertificationFormGroup(cert)));

    // Populate languages
    this.languagesArray.clear();
    data.languages.forEach(lang => this.languagesArray.push(this.createLanguageFormGroup(lang)));

    // Populate links
    this.linksArray.clear();
    data.links.forEach(link => this.linksArray.push(this.createLinkFormGroup(link)));

    this.activeTab = 'personal';
  }

  populateReviewFormFromApproved(data: ApprovedProfileData): void {
    this.reviewForm.patchValue({
      firstName: data.firstName,
      lastName: data.lastName,
      email: data.email,
      phone: data.phone,
      location: data.location,
      summary: data.summary
    });

    this.skillsArray.clear();
    data.skills.forEach(skill => this.skillsArray.push(this.fb.control(skill)));

    this.experiencesArray.clear();
    data.experiences.forEach(exp => this.experiencesArray.push(this.createExperienceFormGroup(exp)));

    this.educationArray.clear();
    data.education.forEach(edu => this.educationArray.push(this.createEducationFormGroup(edu)));

    this.projectsArray.clear();
    data.projects.forEach(proj => this.projectsArray.push(this.createProjectFormGroup(proj)));

    this.certificationsArray.clear();
    data.certifications.forEach(cert => this.certificationsArray.push(this.createCertificationFormGroup(cert)));

    this.languagesArray.clear();
    data.languages.forEach(lang => this.languagesArray.push(this.createLanguageFormGroup(lang)));

    this.linksArray.clear();
    data.links.forEach(link => this.linksArray.push(this.createLinkFormGroup(link)));
  }

  // Skill management
  addSkill(): void {
    this.skillsArray.push(this.fb.control(''));
  }

  removeSkill(index: number): void {
    this.skillsArray.removeAt(index);
  }

  // Experience management
  addExperience(): void {
    this.experiencesArray.push(this.createExperienceFormGroup());
  }

  removeExperience(index: number): void {
    this.experiencesArray.removeAt(index);
  }

  addBulletPoint(expIndex: number): void {
    this.getExperienceBulletPoints(expIndex).push(this.fb.control(''));
  }

  removeBulletPoint(expIndex: number, bpIndex: number): void {
    this.getExperienceBulletPoints(expIndex).removeAt(bpIndex);
  }

  // Education management
  addEducation(): void {
    this.educationArray.push(this.createEducationFormGroup());
  }

  removeEducation(index: number): void {
    this.educationArray.removeAt(index);
  }

  // Project management
  addProject(): void {
    this.projectsArray.push(this.createProjectFormGroup());
  }

  removeProject(index: number): void {
    this.projectsArray.removeAt(index);
  }

  addTechnology(projIndex: number): void {
    this.getProjectTechnologies(projIndex).push(this.fb.control(''));
  }

  removeTechnology(projIndex: number, techIndex: number): void {
    this.getProjectTechnologies(projIndex).removeAt(techIndex);
  }

  // Certification management
  addCertification(): void {
    this.certificationsArray.push(this.createCertificationFormGroup());
  }

  removeCertification(index: number): void {
    this.certificationsArray.removeAt(index);
  }

  // Language management
  addLanguage(): void {
    this.languagesArray.push(this.createLanguageFormGroup());
  }

  removeLanguage(index: number): void {
    this.languagesArray.removeAt(index);
  }

  // Link management
  addLink(): void {
    this.linksArray.push(this.createLinkFormGroup());
  }

  removeLink(index: number): void {
    this.linksArray.removeAt(index);
  }

  approveProfile(): void {
    if (this.reviewForm.invalid) {
      this.reviewForm.markAllAsTouched();
      this.error = 'Please fill in all required fields';
      return;
    }

    this.isLoading = true;
    this.error = null;
    this.successMessage = null;

    const approvedData: ApprovedProfileData = {
      firstName: this.reviewForm.value.firstName,
      lastName: this.reviewForm.value.lastName,
      email: this.reviewForm.value.email,
      phone: this.reviewForm.value.phone,
      location: this.reviewForm.value.location,
      summary: this.reviewForm.value.summary,
      skills: this.reviewForm.value.skills.filter((s: string) => s?.trim()),
      experiences: this.reviewForm.value.experiences.map((exp: any) => ({
        ...exp,
        bulletPoints: exp.bulletPoints.filter((bp: string) => bp?.trim())
      })),
      education: this.reviewForm.value.education,
      projects: this.reviewForm.value.projects.map((proj: any) => ({
        ...proj,
        technologies: proj.technologies.filter((t: string) => t?.trim())
      })),
      certifications: this.reviewForm.value.certifications,
      languages: this.reviewForm.value.languages,
      links: this.reviewForm.value.links
    };

    this.masterProfileService.approveProfile({ approvedData }).pipe(
      takeUntil(this.destroy$),
      finalize(() => this.isLoading = false)
    ).subscribe({
      next: (profile) => {
        this.masterProfile = profile;
        this.successMessage = 'Master profile approved successfully!';
        this.populateReviewFormFromApproved(profile.approvedData!);
      },
      error: (err) => {
        this.error = err?.message || 'Failed to approve profile';
      }
    });
  }

  rejectProfile(): void {
    const reason = prompt('Please provide a reason for rejection:');
    if (!reason?.trim()) return;

    this.isLoading = true;
    this.error = null;

    this.masterProfileService.rejectProfile(this.masterProfile!.id, reason).pipe(
      takeUntil(this.destroy$),
      finalize(() => this.isLoading = false)
    ).subscribe({
      next: () => {
        this.successMessage = 'Profile rejected. You can upload a new resume.';
        this.masterProfile = null;
        this.reviewForm.reset();
        this.skillsArray.clear();
        this.experiencesArray.clear();
        this.educationArray.clear();
        this.projectsArray.clear();
        this.certificationsArray.clear();
        this.languagesArray.clear();
        this.linksArray.clear();
      },
      error: (err) => {
        this.error = err?.message || 'Failed to reject profile';
      }
    });
  }

  downloadResume(): void {
    if (!this.masterProfile) return;

    this.masterProfileService.downloadOriginalResume(this.masterProfile.id).pipe(
      takeUntil(this.destroy$)
    ).subscribe({
      next: (blob) => {
        const url = window.URL.createObjectURL(blob);
        const link = document.createElement('a');
        link.href = url;
        link.download = this.masterProfile!.originalResumeFileName;
        link.click();
        window.URL.revokeObjectURL(url);
      },
      error: (err) => {
        this.error = err?.message || 'Failed to download resume';
      }
    });
  }

  deleteProfile(): void {
    if (!confirm('Are you sure you want to delete your master profile? This cannot be undone.')) return;

    this.isLoading = true;
    this.masterProfileService.deleteMasterProfile().pipe(
      takeUntil(this.destroy$),
      finalize(() => this.isLoading = false)
    ).subscribe({
      next: () => {
        this.masterProfile = null;
        this.successMessage = 'Master profile deleted successfully';
        this.reviewForm.reset();
        this.skillsArray.clear();
        this.experiencesArray.clear();
        this.educationArray.clear();
        this.projectsArray.clear();
        this.certificationsArray.clear();
        this.languagesArray.clear();
        this.linksArray.clear();
      },
      error: (err) => {
        this.error = err?.message || 'Failed to delete profile';
      }
    });
  }

  getStatusBadgeClass(status: MasterProfileStatus): string {
    switch (status) {
      case 'Draft': return 'status-draft';
      case 'PendingReview': return 'status-pending';
      case 'Approved': return 'status-approved';
      case 'Rejected': return 'status-rejected';
      default: return '';
    }
  }

  getStatusLabel(status: MasterProfileStatus): string {
    switch (status) {
      case 'Draft': return 'Draft';
      case 'PendingReview': return 'Under Review';
      case 'Approved': return 'Approved';
      case 'Rejected': return 'Rejected';
      default: return status;
    }
  }

  canEdit(): boolean {
    return this.masterProfile?.status === 'Draft' || this.masterProfile?.status === 'PendingReview' || this.masterProfile?.status === 'Rejected';
  }

  canApprove(): boolean {
    return this.masterProfile?.status === 'PendingReview' && this.masterProfile?.extractedData != null;
  }

  hasExtractedData(): boolean {
    return this.masterProfile?.extractedData != null;
  }

  hasApprovedData(): boolean {
    return this.masterProfile?.approvedData != null;
  }
}
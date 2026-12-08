import { Routes } from '@angular/router';
import { HomeComponent } from './home/home.component';
import { ErrorPageComponent } from './error-page/error-page.component';
import { DashboardComponent } from './dashboard/dashboard.component';
import { JobApplicationsComponent } from './job-applications/job-applications.component';
import { MasterProfileComponent } from './master-profile/master-profile.component';
import { JobDiscoveryComponent } from './job-discovery/job-discovery.component';
import { environment } from '../environments/environment';
import { authGuard } from './guards/auth.guard';
import { LoginComponent } from './login/login.component';
import { SignUpComponent } from './sign-up/sign-up.component';
import { ProfileComponent } from './profile/profile.component';
import { ForgotPasswordComponent } from './forgot-password/forgot-password.component';
import { ResetPasswordComponent } from './reset-password/reset-password.component';
import { AboutComponent } from './about/about.component';
import { VerifyEmailComponent } from './verify-email/verify-email.component';


const home = environment.urlFrontend.home;
const about = environment.urlFrontend.about;
const login = environment.urlFrontend.login;
const signUp = environment.urlFrontend.signUp;
const profile = environment.urlFrontend.profile;
const masterProfile = environment.urlFrontend.masterProfile;
const jobDiscovery = environment.urlFrontend.jobDiscovery;
const forgotPassword = environment.urlFrontend.forgotPassword;
const resetPassword = environment.urlFrontend.resetPassword;
const error = environment.urlFrontend.error;
const dashboard = environment.urlFrontend.dashboard;
const jobApplications = 'job-applications';

export const routes: Routes = [
    {
        path: "", redirectTo: dashboard, pathMatch: "full"
    },
    {
        path: dashboard, component: DashboardComponent, canActivate: [authGuard]
    },
    {
        path: home, component: HomeComponent, canActivate: [authGuard]
    },
    {
        path: about, component: AboutComponent
    },
    {
        path: login, component: LoginComponent
    },
    {
        path: signUp, component: SignUpComponent
    },
    {
        path: profile, component: ProfileComponent, canActivate: [authGuard]
    },
    {
        path: masterProfile, component: MasterProfileComponent, canActivate: [authGuard]
    },
    {
        path: jobDiscovery, component: JobDiscoveryComponent, canActivate: [authGuard]
    },
    {
        path: forgotPassword, component : ForgotPasswordComponent
    },
    {
        path: resetPassword, component : ResetPasswordComponent
    },
    {
        path: 'verify-email', component: VerifyEmailComponent
    },
    {
        path: jobApplications, component: JobApplicationsComponent, canActivate: [authGuard]
    },
    {
        path: `${jobApplications}/new`, loadComponent: () => import('./job-applications/job-application-form/job-application-form.component').then(m => m.JobApplicationFormComponent), canActivate: [authGuard]
    },
    {
        path: `${jobApplications}/:id`, loadComponent: () => import('./job-applications/job-application-detail/job-application-detail.component').then(m => m.JobApplicationDetailComponent), canActivate: [authGuard]
    },
    {
        path: `${jobApplications}/:id/edit`, loadComponent: () => import('./job-applications/job-application-form/job-application-form.component').then(m => m.JobApplicationFormComponent), canActivate: [authGuard]
    },
    {
        path: error, component: ErrorPageComponent
    }
];
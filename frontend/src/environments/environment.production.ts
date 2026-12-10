export const environment = {
    urlFrontend: {
        home: 'home',
        about: 'about',
        login: 'login',
        signUp: 'sign-up',
        profile: 'profile',
        masterProfile: 'master-profile',
        jobDiscovery: 'job-discovery',
        forgotPassword: 'forgot-password',
        resetPassword: 'reset-password',
        error: '**',
        dashboard: 'dashboard',
    },
    api: {
        baseUrl: 'https://job-tracker-api.onrender.com/api',  // Update with your Render URL
        auth: {
            base: 'auth',
            forgotPassword: 'forgot-password',
            resetPassword: 'reset-password',
            login: 'login'
        },
        users: {
            base: 'users',
            me: 'me',
            skills: 'skills'
        },
        jobApplications: {
            base: 'job-applications',
            statistics: 'statistics',
            bulkUpdateStatus: 'bulk/update-status',
            bulkDelete: 'bulk/delete'
        },
    },
    constants: {
        PAGE: 1,
        LIMIT: 9,
    },
    keys: {
        tokenKey: 'authToken',
        resetPasswordToken: 'resetPasswordToken',
        pageNumberKey: 'pageNumber'
    },
};
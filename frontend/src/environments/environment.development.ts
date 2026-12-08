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
    },
    api: {
        baseUrl: '/api',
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

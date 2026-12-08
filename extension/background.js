import { createJobApplication, getMasterProfile, getTailoredDocuments } from './api.js';

const API_BASE = 'http://localhost:4200/api';
const STORAGE_KEYS = {
  AUTH_TOKEN: 'authToken',
  MASTER_PROFILE: 'masterProfile',
  SETTINGS: 'settings'
};

const SUPPORTED_SITES = {
  LINKEDIN: 'linkedin',
  INDEED: 'indeed',
  GREENHOUSE: 'greenhouse',
  LEVER: 'lever',
  WORKDAY: 'workday'
};

const SITE_DETECTORS = {
  [SUPPORTED_SITES.LINKEDIN]: (url) => url.includes('linkedin.com/jobs'),
  [SUPPORTED_SITES.INDEED]: (url) => url.includes('indeed.com/viewjob'),
  [SUPPORTED_SITES.GREENHOUSE]: (url) => url.includes('greenhouse.io'),
  [SUPPORTED_SITES.LEVER]: (url) => url.includes('lever.co'),
  [SUPPORTED_SITES.WORKDAY]: (url) => url.includes('myworkdayjobs.com') || url.includes('workday.com')
};

chrome.runtime.onMessage.addListener((message, sender, sendResponse) => {
  const handlers = {
    TRACK_JOB: handleTrackJob,
    GET_AUTH: handleGetAuth,
    GET_MASTER_PROFILE: handleGetMasterProfile,
    GET_TAILORED_DOCUMENTS: handleGetTailoredDocuments,
    AUTO_FILL_FORM: handleAutoFillForm,
    OPEN_REVIEW_MODAL: handleOpenReviewModal,
    SUBMIT_APPLICATION: handleSubmitApplication,
    GET_SITE_INFO: handleGetSiteInfo,
    SYNC_AUTH: handleSyncAuth
  };

  const handler = handlers[message?.type];
  if (handler) {
    handler(message, sender)
      .then(result => sendResponse({ ok: true, data: result }))
      .catch(error => sendResponse({ ok: false, error: error.message }));
    return true;
  }
  return false;
});

async function handleTrackJob(message, sender) {
  const { job, site } = message;
  const authToken = await getAuthToken();
  if (!authToken) {
    throw new Error('Please sign in to JobTracker first.');
  }

  const validatedJob = validateJobData(job, site);
  if (!validatedJob) {
    throw new Error(`Unable to extract job details from ${site}. Please try again.`);
  }

  const application = await createJobApplication(API_BASE, authToken, {
    ...validatedJob,
    source: site.charAt(0).toUpperCase() + site.slice(1),
    status: 'Applied',
    appliedOn: new Date().toISOString().slice(0, 10)
  });

  return { application };
}

async function handleGetAuth() {
  const token = await getAuthToken();
  return { token };
}

async function handleGetMasterProfile() {
  const authToken = await getAuthToken();
  if (!authToken) throw new Error('Not authenticated');

  const cached = await chrome.storage.local.get(STORAGE_KEYS.MASTER_PROFILE);
  if (cached[STORAGE_KEYS.MASTER_PROFILE]) {
    return { profile: cached[STORAGE_KEYS.MASTER_PROFILE] };
  }

  const profile = await getMasterProfile(API_BASE, authToken);
  await chrome.storage.local.set({ [STORAGE_KEYS.MASTER_PROFILE]: profile });
  return { profile };
}

async function handleGetTailoredDocuments(message) {
  const authToken = await getAuthToken();
  if (!authToken) throw new Error('Not authenticated');

  const { jobApplicationId } = message;
  const documents = await getTailoredDocuments(API_BASE, authToken, jobApplicationId);
  return { documents };
}

async function handleAutoFillForm(message) {
  const authToken = await getAuthToken();
  if (!authToken) throw new Error('Not authenticated');

  const { formData, site } = message;
  const masterProfile = await getCachedMasterProfile(authToken);

  const filledData = generateAutofillData(formData, masterProfile, site);
  return { filledData };
}

async function handleOpenReviewModal(message) {
  const { jobData, formData, site } = message;
  const authToken = await getAuthToken();
  if (!authToken) throw new Error('Not authenticated');

  const masterProfile = await getCachedMasterProfile(authToken);
  const reviewData = prepareReviewData(jobData, formData, masterProfile, site);

  const tab = await chrome.tabs.create({
    url: chrome.runtime.getURL('review-modal.html'),
    active: true
  });

  await chrome.storage.session.set({ reviewData });
  return { tabId: tab.id };
}

async function handleSubmitApplication(message) {
  const { applicationData, tailoredDocuments } = message;
  const authToken = await getAuthToken();
  if (!authToken) throw new Error('Not authenticated');

  const application = await createJobApplication(API_BASE, authToken, applicationData);
  return { application };
}

async function handleGetSiteInfo(message) {
  const { url } = message;
  const site = detectSite(url);
  return { site, supported: !!site };
}

async function handleSyncAuth() {
  const tabs = await chrome.tabs.query({ url: 'http://localhost:4200/*' });
  for (const tab of tabs) {
    if (!tab.id) continue;
    try {
      const response = await chrome.tabs.sendMessage(tab.id, { type: 'GET_WEB_APP_AUTH' });
      if (response?.token) {
        await chrome.storage.local.set({ [STORAGE_KEYS.AUTH_TOKEN]: response.token });
        return { token: response.token };
      }
    } catch {
      // Try direct injection
      try {
        const [result] = await chrome.scripting.executeScript({
          target: { tabId: tab.id },
          func: key => window.localStorage.getItem(key),
          args: ['authToken']
        });
        if (result?.result) {
          await chrome.storage.local.set({ [STORAGE_KEYS.AUTH_TOKEN]: result.result });
          return { token: result.result };
        }
      } catch {
        // Continue to next tab
      }
    }
  }
  if (tabs.length) await chrome.storage.local.remove(STORAGE_KEYS.AUTH_TOKEN);
  return { token: null };
}

async function getAuthToken() {
  const { [STORAGE_KEYS.AUTH_TOKEN]: token } = await chrome.storage.local.get(STORAGE_KEYS.AUTH_TOKEN);
  return token;
}

async function getCachedMasterProfile(authToken) {
  const cached = await chrome.storage.local.get(STORAGE_KEYS.MASTER_PROFILE);
  if (cached[STORAGE_KEYS.MASTER_PROFILE]) {
    return cached[STORAGE_KEYS.MASTER_PROFILE];
  }
  const profile = await getMasterProfile(API_BASE, authToken);
  await chrome.storage.local.set({ [STORAGE_KEYS.MASTER_PROFILE]: profile });
  return profile;
}

function detectSite(url) {
  for (const [site, detector] of Object.entries(SITE_DETECTORS)) {
    if (detector(url)) return site;
  }
  return null;
}

function validateJobData(job, site) {
  if (!job?.company || !job?.role || !job?.url) {
    return null;
  }
  return {
    company: job.company.trim(),
    role: job.role.trim(),
    url: job.url,
    location: job.location?.trim() || '',
    description: job.description?.trim() || '',
    salaryMin: job.salaryMin,
    salaryMax: job.salaryMax,
    jobType: job.jobType,
    experienceLevel: job.experienceLevel,
    remote: job.remote
  };
}

function generateAutofillData(formFields, masterProfile, site) {
  if (!masterProfile?.approvedData) return {};

  const profile = masterProfile.approvedData;
  const fieldMappings = getFieldMappings(site);

  const filledData = {};
  for (const [fieldKey, selectors] of Object.entries(fieldMappings)) {
    const value = getProfileValue(profile, fieldKey);
    if (value) {
      filledData[fieldKey] = { value, selectors };
    }
  }

  return filledData;
}

function getFieldMappings(site) {
  const baseMappings = {
    firstName: ['personalInfo.firstName'],
    lastName: ['personalInfo.lastName'],
    email: ['personalInfo.email'],
    phone: ['personalInfo.phone'],
    location: ['personalInfo.location'],
    linkedin: ['personalInfo.linkedin'],
    portfolio: ['personalInfo.portfolio'],
    summary: ['personalInfo.summary'],
    currentCompany: ['experience.0.company'],
    currentRole: ['experience.0.role'],
    startDate: ['experience.0.startDate'],
    endDate: ['experience.0.endDate'],
    skills: ['skills'],
    education: ['education'],
    projects: ['projects'],
    certifications: ['certifications'],
    languages: ['languages']
  };

  const siteSpecific = {
    [SUPPORTED_SITES.GREENHOUSE]: {
      github: ['personalInfo.github'],
      twitter: ['personalInfo.twitter'],
      coverLetter: ['coverLetter']
    },
    [SUPPORTED_SITES.LEVER]: {
      github: ['personalInfo.github'],
      linkedin: ['personalInfo.linkedin'],
      coverLetter: ['coverLetter']
    },
    [SUPPORTED_SITES.WORKDAY]: {
      resume: ['resume'],
      coverLetter: ['coverLetter'],
      gender: ['personalInfo.gender'],
      ethnicity: ['personalInfo.ethnicity'],
      veteranStatus: ['personalInfo.veteranStatus'],
      disabilityStatus: ['personalInfo.disabilityStatus']
    }
  };

  return { ...baseMappings, ...(siteSpecific[site] || {}) };
}

function getProfileValue(profile, path) {
  return path.split('.').reduce((obj, key) => {
    if (obj && typeof obj === 'object') {
      const index = parseInt(key, 10);
      return Number.isInteger(index) ? obj[index] : obj[key];
    }
    return undefined;
  }, profile);
}

function prepareReviewData(jobData, formData, masterProfile, site) {
  const profile = masterProfile?.approvedData || {};

  return {
    job: {
      company: jobData.company,
      role: jobData.role,
      location: jobData.location,
      url: jobData.url,
      description: jobData.description
    },
    form: formData,
    profile: {
      personal: profile.personalInfo || {},
      experience: profile.experience || [],
      education: profile.education || [],
      skills: profile.skills || [],
      projects: profile.projects || [],
      certifications: profile.certifications || [],
      languages: profile.languages || []
    },
    tailoredDocuments: formData.tailoredDocuments || [],
    site,
    timestamp: new Date().toISOString()
  };
}

chrome.runtime.onInstalled.addListener(async (details) => {
  if (details.reason === 'install') {
    await chrome.storage.local.set({
      [STORAGE_KEYS.SETTINGS]: {
        autoFillEnabled: true,
        reviewBeforeSubmit: true,
        syncInterval: 30000
      }
    });
  }
});

chrome.contextMenus.create({
  id: 'track-job',
  title: 'Track this job with JobTracker',
  contexts: ['page', 'link'],
  documentUrlPatterns: [
    '*://www.linkedin.com/jobs/*',
    '*://www.indeed.com/viewjob*',
    '*://*.greenhouse.io/*',
    '*://*.lever.co/*',
    '*://*.myworkdayjobs.com/*'
  ]
});

chrome.contextMenus.onClicked.addListener(async (info, tab) => {
  if (info.menuItemId === 'track-job' && tab?.id) {
    await chrome.tabs.sendMessage(tab.id, { type: 'TRACK_CURRENT_JOB' });
  }
});

setInterval(async () => {
  const settings = await chrome.storage.local.get(STORAGE_KEYS.SETTINGS);
  if (settings[STORAGE_KEYS.SETTINGS]?.autoFillEnabled) {
    // Background sync logic here
  }
}, 30000);
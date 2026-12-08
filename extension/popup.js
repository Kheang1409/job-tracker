import { getProfile } from './api.js';

const API_BASE = 'http://localhost:4200/api';

const STORAGE_KEYS = {
  AUTH_TOKEN: 'authToken',
  SETTINGS: 'jobtrack_settings'
};

const SETTINGS_DEFAULTS = {
  autoFillEnabled: true,
  reviewBeforeSubmit: true,
  syncSession: true
};

const checkingState = document.getElementById('checkingState');
const signedOutState = document.getElementById('signedOutState');
const readyState = document.getElementById('readyState');
const errorState = document.getElementById('errorState');
const openAppBtn = document.getElementById('openApp');
const retryBtn = document.getElementById('retryBtn');
const trackJobBtn = document.getElementById('trackJobBtn');
const viewProfileBtn = document.getElementById('viewProfileBtn');
const settingsBtn = document.getElementById('settingsBtn');
const settingsPanel = document.getElementById('settingsPanel');
const closeSettingsBtn = document.getElementById('closeSettings');
const siteInfo = document.getElementById('siteInfo');
const siteBadge = document.getElementById('siteBadge');
const siteName = document.getElementById('siteName');
const readyMessage = document.getElementById('readyMessage');
const errorMessage = document.getElementById('errorMessage');
const syncStatus = document.getElementById('syncStatus');
const versionEl = document.getElementById('version');

const autoFillEnabled = document.getElementById('autoFillEnabled');
const reviewBeforeSubmit = document.getElementById('reviewBeforeSubmit');
const syncSession = document.getElementById('syncSession');

let currentTab = null;
let currentSite = null;
let settings = { ...SETTINGS_DEFAULTS };

async function init() {
  versionEl.textContent = `v${chrome.runtime.getManifest().version}`;
  await loadSettings();
  applySettingsToUI();
  setupEventListeners();
  await checkSession();
}

async function loadSettings() {
  const { [STORAGE_KEYS.SETTINGS]: stored } = await chrome.storage.local.get(STORAGE_KEYS.SETTINGS);
  if (stored) settings = { ...SETTINGS_DEFAULTS, ...stored };
}

function applySettingsToUI() {
  autoFillEnabled.checked = settings.autoFillEnabled;
  reviewBeforeSubmit.checked = settings.reviewBeforeSubmit;
  syncSession.checked = settings.syncSession;
}

function setupEventListeners() {
  openAppBtn.addEventListener('click', openWebApp);
  retryBtn.addEventListener('click', checkSession);
  trackJobBtn.addEventListener('click', trackCurrentJob);
  viewProfileBtn.addEventListener('click', viewMasterProfile);
  settingsBtn.addEventListener('click', toggleSettings);
  closeSettingsBtn.addEventListener('click', toggleSettings);

  autoFillEnabled.addEventListener('change', saveSettings);
  reviewBeforeSubmit.addEventListener('change', saveSettings);
  syncSession.addEventListener('change', saveSettings);

  chrome.runtime.onMessage.addListener(handleRuntimeMessage);
}

async function saveSettings() {
  settings = {
    autoFillEnabled: autoFillEnabled.checked,
    reviewBeforeSubmit: reviewBeforeSubmit.checked,
    syncSession: syncSession.checked
  };
  await chrome.storage.local.set({ [STORAGE_KEYS.SETTINGS]: settings });
  chrome.runtime.sendMessage({ type: 'TOGGLE_AUTOFILL', enabled: settings.autoFillEnabled });
}

async function handleRuntimeMessage(message) {
  if (message.type === 'SITE_DETECTED') {
    currentSite = message.site;
    updateSiteInfo(message.site);
  }
}

function updateSiteInfo(site) {
  if (!site) {
    siteInfo.hidden = true;
    return;
  }

  siteInfo.hidden = false;
  siteBadge.className = `site-badge ${site}`;
  siteName.textContent = formatSiteName(site);
}

function formatSiteName(site) {
  const names = {
    linkedin: 'LinkedIn',
    indeed: 'Indeed',
    greenhouse: 'Greenhouse',
    lever: 'Lever',
    workday: 'Workday'
  };
  return names[site] || site;
}

function showState(state) {
  [checkingState, signedOutState, readyState, errorState].forEach(el => el.classList.add('hidden'));
  state.classList.remove('hidden');
}

async function checkSession() {
  showState(checkingState);
  syncStatus.textContent = 'Syncing with web app...';

  let authToken = null;

  if (settings.syncSession) {
    const tabs = await chrome.tabs.query({ url: 'http://localhost:4200/*' });
    for (const tab of tabs) {
      if (!tab.id) continue;
      try {
        const response = await chrome.tabs.sendMessage(tab.id, { type: 'GET_WEB_APP_AUTH' });
        if (response?.token) {
          authToken = response.token;
          break;
        }
      } catch {
        try {
          const [result] = await chrome.scripting.executeScript({
            target: { tabId: tab.id },
            func: key => window.localStorage.getItem(key),
            args: ['authToken']
          });
          if (result?.result) {
            authToken = result.result;
            break;
          }
        } catch {}
      }
    }
  }

  if (!authToken) {
    const { [STORAGE_KEYS.AUTH_TOKEN]: stored } = await chrome.storage.local.get(STORAGE_KEYS.AUTH_TOKEN);
    authToken = stored;
  }

  if (!authToken) {
    showState(signedOutState);
    syncStatus.textContent = 'Not signed in';
    return;
  }

  try {
    await getProfile(API_BASE, authToken);
    await chrome.storage.local.set({ [STORAGE_KEYS.AUTH_TOKEN]: authToken });
    showState(readyState);
    readyMessage.textContent = 'Ready to track this job.';
    syncStatus.textContent = 'Signed in and synced';
    await detectCurrentSite();
  } catch {
    await chrome.storage.local.remove(STORAGE_KEYS.AUTH_TOKEN);
    showState(signedOutState);
    syncStatus.textContent = 'Session expired';
  }
}

async function detectCurrentSite() {
  const [tab] = await chrome.tabs.query({ active: true, currentWindow: true });
  currentTab = tab;

  if (!tab?.url) return;

  const response = await chrome.runtime.sendMessage({ type: 'GET_SITE_INFO', url: tab.url });
  if (response?.ok && response.data?.site) {
    currentSite = response.data.site;
    updateSiteInfo(currentSite);
  }

  if (currentSite) {
    trackJobBtn.disabled = false;
    trackJobBtn.innerHTML = `<span class="btn-icon">📋</span> Track This ${formatSiteName(currentSite)} Job`;
  } else {
    trackJobBtn.disabled = true;
    trackJobBtn.innerHTML = `<span class="btn-icon">📋</span> Track This Job (Unsupported site)`;
  }
}

async function openWebApp() {
  const tabs = await chrome.tabs.query({ url: 'http://localhost:4200/*' });
  if (tabs[0]?.id) {
    await chrome.tabs.update(tabs[0].id, { active: true });
    if (tabs[0].windowId) await chrome.windows.update(tabs[0].windowId, { focused: true });
  } else {
    await chrome.tabs.create({ url: 'http://localhost:4200/login' });
  }
  window.close();
}

async function trackCurrentJob() {
  if (!currentTab?.id) return;

  trackJobBtn.disabled = true;
  trackJobBtn.innerHTML = `<span class="spinner" style="width:16px;height:16px;"></span> Tracking...`;

  try {
    const response = await chrome.tabs.sendMessage(currentTab.id, { type: 'TRACK_CURRENT_JOB' });
    if (response?.ok) {
      readyMessage.textContent = 'Job tracked successfully!';
      trackJobBtn.innerHTML = `<span class="btn-icon">✓</span> Tracked`;
      trackJobBtn.disabled = true;
      setTimeout(() => {
        trackJobBtn.disabled = false;
        trackJobBtn.innerHTML = `<span class="btn-icon">📋</span> Track This ${formatSiteName(currentSite)} Job`;
        readyMessage.textContent = 'Ready to track this job.';
      }, 3000);
    } else {
      throw new Error(response?.error || 'Failed to track job');
    }
  } catch (error) {
    trackJobBtn.disabled = false;
    trackJobBtn.innerHTML = `<span class="btn-icon">📋</span> Track This ${formatSiteName(currentSite)} Job`;
    showError(error.message);
  }
}

async function viewMasterProfile() {
  if (!currentTab?.id) return;

  try {
    const response = await chrome.runtime.sendMessage({ type: 'GET_MASTER_PROFILE' });
    if (response?.ok && response.data?.profile) {
      const profile = response.data.profile;
      const approved = profile.approvedData;
      const message = approved
        ? `Master Profile: ${approved.personalInfo?.firstName} ${approved.personalInfo?.lastName}\n${approved.personalInfo?.email}\n\n${approved.experience?.length || 0} experiences, ${approved.skills?.length || 0} skills`
        : 'Master Profile exists but not yet approved.';
      alert(message);
    } else {
      alert('No Master Profile found. Create one in the web app first.');
    }
  } catch (error) {
    showError('Failed to load Master Profile: ' + error.message);
  }
}

function toggleSettings() {
  settingsPanel.hidden = !settingsPanel.hidden;
}

function showError(message) {
  errorMessage.textContent = message;
  showState(errorState);
  setTimeout(() => {
    showState(readyState);
  }, 5000);
}

document.addEventListener('DOMContentLoaded', init);
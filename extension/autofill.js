const AUTO_FILL_ENABLED_KEY = 'jobtrack_autofill_enabled';
const SELECTORS = {
  [getSiteType()]: getSiteSelectors()
};

let autofillEnabled = true;
let masterProfile = null;
let initialized = false;

async function init() {
  if (initialized) return;
  initialized = true;

  const { [AUTO_FILL_ENABLED_KEY]: enabled } = await chrome.storage.local.get(AUTO_FILL_ENABLED_KEY);
  autofillEnabled = enabled ?? true;

  if (!autofillEnabled) return;

  try {
    const response = await chrome.runtime.sendMessage({ type: 'GET_MASTER_PROFILE' });
    if (response?.ok && response.data?.profile) {
      masterProfile = response.data.profile;
      observeForms();
    }
  } catch (error) {
    console.warn('[JobTracker] Failed to load Master Profile for autofill:', error);
  }
}

function getSiteType() {
  const url = window.location.href;
  if (url.includes('greenhouse.io')) return 'greenhouse';
  if (url.includes('lever.co')) return 'lever';
  if (url.includes('myworkdayjobs.com') || url.includes('workday.com')) return 'workday';
  return 'unknown';
}

function getSiteSelectors() {
  const site = getSiteType();

  const baseSelectors = {
    firstName: ['input[name*="first"]', 'input[id*="first"]', 'input[autocomplete="given-name"]'],
    lastName: ['input[name*="last"]', 'input[id*="last"]', 'input[autocomplete="family-name"]'],
    email: ['input[type="email"]', 'input[name*="email"]', 'input[autocomplete="email"]'],
    phone: ['input[type="tel"]', 'input[name*="phone"]', 'input[autocomplete="tel"]'],
    location: ['input[name*="location"]', 'input[id*="location"]', 'input[autocomplete="address-level2"]'],
    linkedin: ['input[name*="linkedin"]', 'input[id*="linkedin"]', 'input[placeholder*="LinkedIn" i]'],
    portfolio: ['input[name*="portfolio"]', 'input[name*="website"]', 'input[id*="portfolio"]', 'input[placeholder*="Portfolio" i]'],
    github: ['input[name*="github"]', 'input[id*="github"]', 'input[placeholder*="GitHub" i]'],
    twitter: ['input[name*="twitter"]', 'input[id*="twitter"]', 'input[placeholder*="Twitter" i]'],
    summary: ['textarea[name*="summary"]', 'textarea[id*="summary"]', 'textarea[placeholder*="Summary" i]'],
    coverLetter: ['textarea[name*="cover"]', 'textarea[id*="cover"]', 'textarea[placeholder*="Cover" i]'],
    resume: ['input[type="file"][accept*="pdf"]', 'input[type="file"][name*="resume"]', 'input[id*="resume"]'],
    gender: ['select[name*="gender"]', 'select[id*="gender"]'],
    ethnicity: ['select[name*="ethnicity"]', 'select[id*="ethnicity"]'],
    veteranStatus: ['select[name*="veteran"]', 'select[id*="veteran"]'],
    disabilityStatus: ['select[name*="disability"]', 'select[id*="disability"]']
  };

  const siteSpecific = {
    greenhouse: {
      firstName: ['input[name="first_name"]', '#first_name'],
      lastName: ['input[name="last_name"]', '#last_name'],
      email: ['input[name="email"]', '#email'],
      phone: ['input[name="phone"]', '#phone'],
      location: ['input[name="location"]', '#location'],
      linkedin: ['input[name="linkedin"]', '#linkedin'],
      github: ['input[name="github"]', '#github'],
      coverLetter: ['textarea[name="cover_letter"]', '#cover_letter'],
      resume: ['input[name="resume"]', '#resume'],
      currentCompany: ['input[name="company"]', '#company'],
      currentRole: ['input[name="title"]', '#title']
    },
    lever: {
      firstName: ['input[name="first_name"]', '#first_name'],
      lastName: ['input[name="last_name"]', '#last_name'],
      email: ['input[name="email"]', '#email'],
      phone: ['input[name="phone"]', '#phone'],
      location: ['input[name="location"]', '#location'],
      linkedin: ['input[name="urls][LinkedIn]"]', 'input[name*="linkedin"]'],
      github: ['input[name="urls][GitHub]"]', 'input[name*="github"]'],
      portfolio: ['input[name="urls][Portfolio]"]', 'input[name*="portfolio"]'],
      coverLetter: ['textarea[name="cover_letter"]', '#cover_letter'],
      resume: ['input[name="resume"]', '#resume']
    },
    workday: {
      firstName: ['input[data-automation-id="firstName"]', 'input[name*="firstName"]'],
      lastName: ['input[data-automation-id="lastName"]', 'input[name*="lastName"]'],
      email: ['input[data-automation-id="email"]', 'input[type="email"]'],
      phone: ['input[data-automation-id="phone"]', 'input[type="tel"]'],
      location: ['input[data-automation-id="location"]', 'input[name*="location"]'],
      resume: ['input[data-automation-id="resume"]', 'input[type="file"][name*="resume"]'],
      coverLetter: ['textarea[data-automation-id="coverLetter"]', 'textarea[name*="coverLetter"]'],
      gender: ['select[data-automation-id="gender"]', 'select[name*="gender"]'],
      ethnicity: ['select[data-automation-id="ethnicity"]', 'select[name*="ethnicity"]'],
      veteranStatus: ['select[data-automation-id="veteranStatus"]', 'select[name*="veteran"]'],
      disabilityStatus: ['select[data-automation-id="disabilityStatus"]', 'select[name*="disability"]']
    }
  };

  return { ...baseSelectors, ...(siteSpecific[site] || {}) };
}

function observeForms() {
  const observer = new MutationObserver((mutations) => {
    for (const mutation of mutations) {
      for (const node of mutation.addedNodes) {
        if (node.nodeType === Node.ELEMENT_NODE) {
          if (node.matches('form') || node.querySelector('form')) {
            handleForm(node.matches('form') ? node : node.querySelector('form'));
          }
          if (node.matches('input, textarea, select')) {
            handleField(node);
          }
        }
      }
    }
  });

  observer.observe(document.body, { childList: true, subtree: true });

  document.querySelectorAll('form').forEach(handleForm);
}

function handleForm(form) {
  if (form.dataset.jobtrackProcessed === 'true') return;
  form.dataset.jobtrackProcessed = 'true';

  form.addEventListener('submit', async (event) => {
    if (!autofillEnabled) return;

    const formData = collectFormData(form);
    const reviewRequired = await shouldReviewBeforeSubmit(formData);

    if (reviewRequired) {
      event.preventDefault();
      event.stopPropagation();
      await openReviewModal(formData);
    }
  }, true);

  const inputs = form.querySelectorAll('input, textarea, select');
  inputs.forEach(input => handleField(input));
}

function handleField(field) {
  if (!masterProfile || field.dataset.jobtrackFilled === 'true') return;

  const fieldKey = identifyField(field);
  if (!fieldKey) return;

  const value = getProfileValue(masterProfile.approvedData, fieldKey);
  if (!value) return;

  fillField(field, value);
  field.dataset.jobtrackFilled = 'true';
  field.style.backgroundColor = '#f0fdf4';
  field.style.borderColor = '#22c55e';
  setTimeout(() => {
    field.style.backgroundColor = '';
    field.style.borderColor = '';
  }, 2000);
}

function identifyField(field) {
  const site = getSiteType();
  const selectors = SELECTORS[site] || {};

  for (const [key, selectorList] of Object.entries(selectors)) {
    for (const selector of selectorList) {
      if (field.matches(selector)) {
        return key;
      }
    }
  }

  const name = field.name?.toLowerCase() || '';
  const id = field.id?.toLowerCase() || '';
  const placeholder = field.placeholder?.toLowerCase() || '';
  const autocomplete = field.autocomplete?.toLowerCase() || '';

  const searchText = `${name} ${id} ${placeholder} ${autocomplete}`;

  const keywordMap = {
    firstName: ['first', 'given'],
    lastName: ['last', 'family', 'surname'],
    email: ['email', 'mail'],
    phone: ['phone', 'tel', 'mobile'],
    location: ['location', 'city', 'address'],
    linkedin: ['linkedin', 'linked'],
    github: ['github', 'git'],
    portfolio: ['portfolio', 'website', 'site'],
    coverLetter: ['cover', 'letter', 'message'],
    resume: ['resume', 'cv', 'upload'],
    gender: ['gender', 'sex'],
    ethnicity: ['ethnicity', 'race'],
    veteranStatus: ['veteran', 'military'],
    disabilityStatus: ['disability', 'disabled']
  };

  for (const [key, keywords] of Object.entries(keywordMap)) {
    if (keywords.some(kw => searchText.includes(kw))) {
      return key;
    }
  }

  return null;
}

function collectFormData(form) {
  const data = {};
  const fields = form.querySelectorAll('input, textarea, select');

  fields.forEach(field => {
    if (!field.name) return;

    const key = field.name;
    let value;

    if (field.type === 'checkbox') {
      value = field.checked;
    } else if (field.type === 'radio') {
      if (field.checked) value = field.value;
    } else if (field.type === 'file') {
      value = field.files ? Array.from(field.files).map(f => f.name).join(', ') : '';
    } else {
      value = field.value;
    }

    if (value !== undefined && value !== '') {
      data[key] = value;
    }
  });

  return data;
}

async function shouldReviewBeforeSubmit(formData) {
  const { reviewBeforeSubmit } = await chrome.storage.local.get('reviewBeforeSubmit');
  return reviewBeforeSubmit !== false;
}

async function openReviewModal(formData) {
  const response = await chrome.runtime.sendMessage({
    type: 'OPEN_REVIEW_MODAL',
    formData,
    site: getSiteType()
  });

  if (response?.ok) {
    // Wait for review modal to complete
    const result = await new Promise(resolve => {
      const listener = (message) => {
        if (message.type === 'REVIEW_COMPLETE') {
          chrome.runtime.onMessage.removeListener(listener);
          resolve(message.data);
        }
      };
      chrome.runtime.onMessage.addListener(listener);
    });

    if (result?.submit) {
      const submitEvent = new Event('submit', { cancelable: true, bubbles: true });
      document.querySelector('form[data-jobtrack-processed="true"]')?.dispatchEvent(submitEvent);
    }
  }
}

function getProfileValue(profile, path) {
  if (!profile) return null;

  return path.split('.').reduce((obj, key) => {
    if (obj && typeof obj === 'object') {
      const index = parseInt(key, 10);
      return Number.isInteger(index) ? obj[index] : obj[key];
    }
    return undefined;
  }, profile);
}

function fillField(field, value) {
  if (field.type === 'checkbox') {
    field.checked = Boolean(value);
  } else if (field.type === 'radio') {
    field.checked = field.value === value;
  } else if (field.type === 'file') {
    // Cannot programmatically set file inputs for security
    return;
  } else if (field.tagName === 'SELECT') {
    const option = Array.from(field.options).find(opt =>
      opt.value.toLowerCase() === String(value).toLowerCase() ||
      opt.text.toLowerCase().includes(String(value).toLowerCase())
    );
    if (option) field.value = option.value;
  } else {
    field.value = value;
  }

  field.dispatchEvent(new Event('input', { bubbles: true }));
  field.dispatchEvent(new Event('change', { bubbles: true }));
  field.dispatchEvent(new Event('blur', { bubbles: true }));
}

chrome.runtime.onMessage.addListener((message, sender, sendResponse) => {
  if (message.type === 'TOGGLE_AUTOFILL') {
    autofillEnabled = message.enabled;
    chrome.storage.local.set({ [AUTO_FILL_ENABLED_KEY]: autofillEnabled });
    if (autofillEnabled && masterProfile) {
      observeForms();
    }
    sendResponse({ ok: true });
    return true;
  }

  if (message.type === 'GET_FORM_DATA') {
    const form = document.querySelector('form');
    if (form) {
      sendResponse({ ok: true, data: collectFormData(form) });
    } else {
      sendResponse({ ok: false, error: 'No form found' });
    }
    return true;
  }

  if (message.type === 'AUTO_FILL_FORM') {
    handleAutoFill(message.fieldData);
    sendResponse({ ok: true });
    return true;
  }
});

function handleAutoFill(fieldData) {
  for (const [fieldKey, data] of Object.entries(fieldData)) {
    const { value, selectors } = data;
    for (const selector of selectors) {
      const field = document.querySelector(selector);
      if (field) {
        fillField(field, value);
        field.dataset.jobtrackFilled = 'true';
      }
    }
  }
}

if (document.readyState === 'loading') {
  document.addEventListener('DOMContentLoaded', init);
} else {
  init();
}
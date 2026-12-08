const buttonId = 'jobtrack-linkedin-action';
const scriptBuild = '2.0.0-linkedin-actions';
let selectedJobKey = '';
let scheduled = false;

const titleSelectors = [
  '.job-details-jobs-unified-top-card__job-title h1',
  '.job-details-jobs-unified-top-card__job-title',
  '.jobs-unified-top-card__job-title',
  '.jobs-details__main-content h1',
  'h1'
];

const companySelectors = [
  '.job-details-jobs-unified-top-card__company-name a',
  '.job-details-jobs-unified-top-card__company-name',
  '.jobs-unified-top-card__company-name a',
  '.jobs-unified-top-card__company-name',
  '.job-details-jobs-unified-top-card__primary-description-container a',
  '[class*="top-card"] a[href*="/company/"]',
  'a[href*="/company/"]'
];

const locationSelectors = [
  '.job-details-jobs-unified-top-card__primary-description-container span',
  '.jobs-unified-top-card__primary-description span',
  '[class*="top-card"] span[class*="location"]'
];

const descriptionSelectors = [
  '.jobs-description__content',
  '.jobs-box__html-content',
  '[class*="job-description"]',
  '.description__text'
];

const activeCardSelectors = [
  '.jobs-search-results__list-item--active',
  '.job-card-container--clickable[aria-current="true"]',
  '[data-job-id].job-card-container--clickable'
];

function cleanText(element) {
  return element?.textContent?.replace(/\s+/g, ' ').trim() ?? '';
}

function firstText(root, selectors) {
  for (const selector of selectors) {
    const text = cleanText(root.querySelector(selector));
    if (text) return text;
  }
  return '';
}

function detailsPanel() {
  const applyButton = findApplyButton(document);
  return applyButton?.closest(
    '.jobs-search__job-details--container, .scaffold-layout__detail, .jobs-details, .job-view-layout, [class*="job-details"]'
  ) ?? document.querySelector(
    '.jobs-search__job-details--container, .scaffold-layout__detail, .jobs-details, .job-view-layout, .jobs-details__main-content'
  );
}

function isVisible(element) {
  return element instanceof HTMLElement
    && element.getClientRects().length > 0
    && getComputedStyle(element).visibility !== 'hidden';
}

function findApplyButton(root) {
  const directMatch = root.querySelector(
    '.jobs-apply-button, .jobs-apply-button--top-card, button[aria-label^="Apply" i], button[aria-label^="Easy Apply" i]'
  );
  if (directMatch && isVisible(directMatch)) return directMatch;

  return [...root.querySelectorAll('button, a')].find(element => {
    if (!isVisible(element)) return false;
    const labels = [element.getAttribute('aria-label') ?? '', cleanText(element)];
    return labels.some(label => /^(easy apply|apply)\b/i.test(label.trim()) || /apply to/i.test(label));
  });
}

function currentJobId(panel) {
  const queryId = new URL(window.location.href).searchParams.get('currentJobId');
  if (queryId) return queryId;

  const dataId = panel.querySelector('[data-job-id]')?.getAttribute('data-job-id');
  if (dataId) return dataId;

  const jobLink = panel.querySelector('a[href*="/jobs/view/"]')?.getAttribute('href') ?? '';
  return jobLink.match(/\/jobs\/view\/(\d+)/)?.[1] ?? '';
}

function readSelectedJob(panel) {
  const id = currentJobId(panel);
  const applyLabel = findApplyButton(panel)?.getAttribute('aria-label') ?? '';
  const labelMatch = applyLabel.match(/^(?:easy )?apply(?: to)?\s+(.+?)\s+at\s+(.+?)(?:\s+on linkedin)?$/i);
  const cardForJob = id ? document.querySelector(`[data-job-id="${CSS.escape(id)}"]`) : null;
  const activeCard = cardForJob ?? activeCardSelectors
    .map(selector => document.querySelector(selector))
    .find(Boolean);
  return {
    id,
    role: firstText(panel, titleSelectors)
      || labelMatch?.[1]?.trim()
      || firstText(activeCard ?? document, ['.job-card-list__title', '.artdeco-entity-lockup__title']),
    company: firstText(panel, companySelectors)
      || labelMatch?.[2]?.trim()
      || firstText(activeCard ?? document, ['.job-card-container__primary-description', '.artdeco-entity-lockup__subtitle']),
    location: firstText(panel, locationSelectors),
    description: firstText(panel, descriptionSelectors),
    url: id ? `https://www.linkedin.com/jobs/view/${id}/` : window.location.href
  };
}

function findActionArea(panel) {
  const applyButton = findApplyButton(panel);
  return applyButton?.closest('.job-details-jobs-unified-top-card__top-buttons')
    ?? applyButton?.closest('.jobs-s-apply')?.parentElement
    ?? applyButton?.closest('[class*="top-card"] [class*="button"]')?.parentElement
    ?? applyButton?.parentElement
    ?? panel.querySelector('.job-details-jobs-unified-top-card__top-buttons')
    ?? panel.querySelector('.jobs-unified-top-card__content--two-pane');
}

async function track(button) {
  button.disabled = true;
  button.dataset.state = 'saving';
  button.replaceChildren(createButtonContent('Saving…', true));

  try {
    const panel = detailsPanel();
    const job = panel ? readSelectedJob(panel) : null;
    if (!job?.role || !job?.company) {
      throw new Error('LinkedIn is still loading the selected job. Select it again and retry.');
    }
    const response = await chrome.runtime.sendMessage({ type: 'TRACK_JOB', job, site: 'linkedin' });
    if (!response?.ok) throw new Error(response?.error || 'Unable to track this job.');
    button.dataset.state = 'tracked';
    button.replaceChildren(createButtonContent('Saved', false, true));
    button.title = `${job.role} at ${job.company} was added to JobTracker.`;
  } catch (error) {
    button.dataset.state = 'error';
    button.replaceChildren(createButtonContent('Try again'));
    button.title = error?.message || 'Unable to track this job.';
    button.disabled = false;
  }
}

function createButtonContent(label, busy = false, saved = false) {
  const content = document.createElement('span');
  content.className = 'jobtrack-linkedin-action__content';
  const mark = document.createElement('span');
  mark.className = busy ? 'jobtrack-linkedin-action__spinner' : 'jobtrack-linkedin-action__mark';
  mark.setAttribute('aria-hidden', 'true');
  mark.textContent = saved ? '✓' : 'JT';
  content.append(mark, document.createTextNode(label));
  return content;
}

function mountButton() {
  scheduled = false;
  const panel = detailsPanel();
  if (!panel) return;

  const job = readSelectedJob(panel);

  let button = document.getElementById(buttonId);
  const jobKey = job.id || new URL(window.location.href).searchParams.get('currentJobId') || window.location.href;
  if (button && selectedJobKey === jobKey) return;
  button?.remove();

  const actionArea = findActionArea(panel);
  if (!actionArea) return;

  button = document.createElement('button');
  button.id = buttonId;
  button.dataset.jobtrackBuild = scriptBuild;
  button.className = 'jobtrack-linkedin-action';
  button.type = 'button';
  button.replaceChildren(createButtonContent('Save to JobTrack'));
  button.setAttribute('aria-label', job.role && job.company
    ? `Save ${job.role} at ${job.company} to JobTrack`
    : 'Save the selected LinkedIn job to JobTrack');
  button.addEventListener('click', () => void track(button));
  actionArea.append(button);
  selectedJobKey = jobKey;
}

function scheduleMount() {
  if (scheduled) return;
  scheduled = true;
  window.setTimeout(mountButton, 250);
}

chrome.runtime.onMessage.addListener((message, sender, sendResponse) => {
  if (message?.type === 'TRACK_CURRENT_JOB') {
    const panel = detailsPanel();
    const job = panel ? readSelectedJob(panel) : null;
    if (job?.role && job?.company) {
      track(document.getElementById(buttonId) || { disabled: false, dataset: {}, replaceChildren: () => {} });
      sendResponse({ ok: true });
    } else {
      sendResponse({ ok: false, error: 'No job selected' });
    }
    return true;
  }
});

new MutationObserver(scheduleMount).observe(document.documentElement, {
  childList: true,
  subtree: true
});

window.addEventListener('popstate', scheduleMount);
document.addEventListener('click', event => {
  if (event.target instanceof Element && event.target.closest('[data-job-id], a[href*="currentJobId="], a[href*="/jobs/view/"]')) {
    window.setTimeout(scheduleMount, 100);
  }
}, true);

scheduleMount();

// Notify background of site
chrome.runtime.sendMessage({ type: 'SITE_DETECTED', site: 'linkedin' });
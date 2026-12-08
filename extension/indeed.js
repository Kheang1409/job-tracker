const buttonId = 'jobtrack-indeed-action';
const scriptBuild = '2.0.0-indeed-actions';
let selectedJobKey = '';
let scheduled = false;

const titleSelectors = [
  '[data-testid="jobsearch-JobInfoHeader-title"]',
  '.jobsearch-JobInfoHeader-title',
  'h1.jobsearch-JobInfoHeader-title',
  'h1[data-testid="job-title"]',
  'h1'
];

const companySelectors = [
  '[data-testid="jobsearch-CompanyName"] a',
  '.jobsearch-CompanyName a',
  '[data-testid="jobsearch-CompanyName"]',
  '.jobsearch-CompanyName',
  'div[data-company-name="true"]'
];

const locationSelectors = [
  '[data-testid="jobsearch-JobInfoHeader-location"]',
  '.jobsearch-JobInfoHeader-location',
  '[data-testid="job-location"]'
];

const descriptionSelectors = [
  '#jobDescriptionText',
  '.jobsearch-jobDescriptionText',
  '[data-testid="job-description"]'
];

const salarySelectors = [
  '[data-testid="job-salary"]',
  '.jobsearch-SalaryContainer',
  '.salary-snippet'
];

const jobTypeSelectors = [
  '[data-testid="job-type"]',
  '.jobsearch-JobMetadataHeader-item'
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

function firstElement(root, selectors) {
  for (const selector of selectors) {
    const element = root.querySelector(selector);
    if (element) return element;
  }
  return null;
}

function isVisible(element) {
  return element instanceof HTMLElement
    && element.getClientRects().length > 0
    && getComputedStyle(element).visibility !== 'hidden';
}

function findApplyButton(root) {
  const directMatch = root.querySelector(
    '#applyButton, button[data-testid="apply-button"], button[aria-label*="Apply" i], a[href*="/apply"]'
  );
  if (directMatch && isVisible(directMatch)) return directMatch;

  return [...root.querySelectorAll('button, a')].find(element => {
    if (!isVisible(element)) return false;
    const labels = [element.getAttribute('aria-label') ?? '', cleanText(element)];
    return labels.some(label =>
      /^(apply|easy apply)\b/i.test(label.trim()) ||
      /apply (now|to this job)/i.test(label)
    );
  });
}

function getJobId() {
  const url = window.location.href;
  const match = url.match(/[?&]jk=([^&]+)/) || url.match(/\/viewjob\?jk=([^&]+)/);
  return match?.[1] ?? '';
}

function readSelectedJob() {
  const jobId = getJobId();
  const panel = document.body;

  const applyButton = findApplyButton(document);
  const applyLabel = applyButton?.getAttribute('aria-label') ?? '';
  const labelMatch = applyLabel.match(/apply to\s+(.+?)\s+at\s+(.+?)(?:\s+on indeed)?$/i);

  return {
    id: jobId,
    role: firstText(panel, titleSelectors)
      || labelMatch?.[1]?.trim(),
    company: firstText(panel, companySelectors)
      || labelMatch?.[2]?.trim(),
    location: firstText(panel, locationSelectors),
    description: firstText(panel, descriptionSelectors),
    salary: firstText(panel, salarySelectors),
    jobType: firstText(panel, jobTypeSelectors),
    url: jobId ? `https://www.indeed.com/viewjob?jk=${jobId}` : window.location.href
  };
}

function findActionArea() {
  const applyButton = findApplyButton(document);
  return applyButton?.closest('[data-testid="jobsearch-JobInfoHeader"]')
    ?? applyButton?.closest('.jobsearch-JobInfoHeader')
    ?? applyButton?.parentElement
    ?? document.querySelector('[data-testid="jobsearch-JobInfoHeader"]')
    ?? document.querySelector('.jobsearch-JobInfoHeader');
}

async function track(button) {
  button.disabled = true;
  button.dataset.state = 'saving';
  button.replaceChildren(createButtonContent('Saving…', true));

  try {
    const job = readSelectedJob();
    if (!job?.role || !job?.company) {
      throw new Error('Indeed is still loading the job details. Please try again.');
    }

    const response = await chrome.runtime.sendMessage({ type: 'TRACK_JOB', job, site: 'indeed' });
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
  content.className = 'jobtrack-indeed-action__content';
  const mark = document.createElement('span');
  mark.className = busy ? 'jobtrack-indeed-action__spinner' : 'jobtrack-indeed-action__mark';
  mark.setAttribute('aria-hidden', 'true');
  mark.textContent = saved ? '✓' : 'JT';
  content.append(mark, document.createTextNode(label));
  return content;
}

function mountButton() {
  scheduled = false;
  const job = readSelectedJob();
  const jobKey = job.id || window.location.href;

  let button = document.getElementById(buttonId);
  if (button && selectedJobKey === jobKey) return;
  button?.remove();

  const actionArea = findActionArea();
  if (!actionArea) return;

  button = document.createElement('button');
  button.id = buttonId;
  button.dataset.jobtrackBuild = scriptBuild;
  button.className = 'jobtrack-indeed-action';
  button.type = 'button';
  button.replaceChildren(createButtonContent('Save to JobTrack'));
  button.setAttribute('aria-label', job.role && job.company
    ? `Save ${job.role} at ${job.company} to JobTrack`
    : 'Save this Indeed job to JobTrack');
  button.addEventListener('click', () => void track(button));
  actionArea.append(button);
  selectedJobKey = jobKey;
}

function scheduleMount() {
  if (scheduled) return;
  scheduled = true;
  window.setTimeout(mountButton, 250);
}

new MutationObserver(scheduleMount).observe(document.documentElement, {
  childList: true,
  subtree: true
});

window.addEventListener('popstate', scheduleMount);
document.addEventListener('click', event => {
  if (event.target instanceof Element &&
    (event.target.closest('[data-jk]') || event.target.closest('a[href*="jk="]'))) {
    window.setTimeout(scheduleMount, 100);
  }
}, true);

scheduleMount();
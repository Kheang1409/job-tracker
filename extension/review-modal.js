const STORAGE_KEY = 'reviewData';

const closeBtn = document.getElementById('closeBtn');
const cancelBtn = document.getElementById('cancelBtn');
const submitBtn = document.getElementById('submitBtn');
const confirmCheckbox = document.getElementById('confirmAccuracy');
const overlay = document.getElementById('overlay');

let reviewData = null;

async function loadReviewData() {
  const { [STORAGE_KEY]: data } = await chrome.storage.session.get(STORAGE_KEY);
  if (!data) {
    showError('No review data found. Please try again.');
    return false;
  }
  reviewData = data;
  await chrome.storage.session.remove(STORAGE_KEY);
  renderReviewData();
  return true;
}

function renderReviewData() {
  if (!reviewData) return;

  renderJobDetails();
  renderFormData();
  renderProfileTabs();
  renderTailoredDocuments();
}

function renderJobDetails() {
  const container = document.getElementById('jobDetails');
  const job = reviewData.job;

  const fields = [
    { label: 'Company', value: job.company },
    { label: 'Role', value: job.role },
    { label: 'Location', value: job.location || 'Not specified' },
    { label: 'URL', value: job.url, isLink: true }
  ];

  container.innerHTML = fields.map(field => `
    <dt>${escapeHtml(field.label)}</dt>
    <dd>${field.isLink ? `<a href="${escapeHtml(field.value)}" target="_blank" rel="noopener">${escapeHtml(field.value)}</a>` : escapeHtml(field.value)}</dd>
  `).join('');
}

function renderFormData() {
  const container = document.getElementById('formData');
  const form = reviewData.form || {};

  const entries = Object.entries(form).filter(([_, value]) => value !== undefined && value !== '');

  if (entries.length === 0) {
    container.innerHTML = '<dd class="empty">No form data captured</dd>';
    return;
  }

  container.innerHTML = entries.map(([key, value]) => `
    <dt>${formatFieldName(key)}</dt>
    <dd>${escapeHtml(String(value))}</dd>
  `).join('');
}

function renderProfileTabs() {
  const profile = reviewData.profile || {};

  renderProfilePanel('personal', profile.personal || {});
  renderProfilePanel('experience', profile.experience || []);
  renderProfilePanel('education', profile.education || []);
  renderProfilePanel('skills', profile.skills || []);
  renderProfilePanel('projects', profile.projects || []);
  renderProfilePanel('certifications', profile.certifications || []);
  renderProfilePanel('languages', profile.languages || []);
}

function renderProfilePanel(tabId, data) {
  const container = document.getElementById(`panel-${tabId}`);
  if (!container) return;

  if (Array.isArray(data)) {
    if (data.length === 0) {
      container.innerHTML = '<p class="empty">No data available</p>';
      return;
    }
    container.innerHTML = data.map((item, index) => renderArrayItem(tabId, item, index)).join('');
  } else if (typeof data === 'object' && data !== null) {
    const entries = Object.entries(data).filter(([_, value]) => value !== undefined && value !== '');
    if (entries.length === 0) {
      container.innerHTML = '<p class="empty">No data available</p>';
      return;
    }
    container.innerHTML = entries.map(([key, value]) => `
      <div class="review-item-detail">
        <span class="review-item-detail-label">${formatFieldName(key)}</span>
        <span class="review-item-detail-value">${escapeHtml(String(value))}</span>
      </div>
    `).join('');
  }
}

function renderArrayItem(tabId, item, index) {
  const templates = {
    experience: () => `
      <div class="review-item">
        <div class="review-item-header">
          <span class="review-item-title">${escapeHtml(item.role || 'Role')} at ${escapeHtml(item.company || 'Company')}</span>
          <span class="review-item-meta">${formatDate(item.startDate)} - ${item.current ? 'Present' : formatDate(item.endDate)}</span>
        </div>
        <div class="review-item-details">
          <div class="review-item-detail">
            <span class="review-item-detail-label">Company</span>
            <span class="review-item-detail-value">${escapeHtml(item.company || '')}</span>
          </div>
          <div class="review-item-detail">
            <span class="review-item-detail-label">Role</span>
            <span class="review-item-detail-value">${escapeHtml(item.role || '')}</span>
          </div>
          <div class="review-item-detail">
            <span class="review-item-detail-label">Location</span>
            <span class="review-item-detail-value">${escapeHtml(item.location || '')}</span>
          </div>
          <div class="review-item-detail">
            <span class="review-item-detail-label">Description</span>
            <span class="review-item-detail-value">${escapeHtml(item.description || '')}</span>
          </div>
        </div>
      </div>
    `,
    education: () => `
      <div class="review-item">
        <div class="review-item-header">
          <span class="review-item-title">${escapeHtml(item.degree || 'Degree')}, ${escapeHtml(item.field || 'Field')}</span>
          <span class="review-item-meta">${escapeHtml(item.institution || 'Institution')}</span>
        </div>
        <div class="review-item-details">
          <div class="review-item-detail">
            <span class="review-item-detail-label">Institution</span>
            <span class="review-item-detail-value">${escapeHtml(item.institution || '')}</span>
          </div>
          <div class="review-item-detail">
            <span class="review-item-detail-label">Degree</span>
            <span class="review-item-detail-value">${escapeHtml(item.degree || '')}</span>
          </div>
          <div class="review-item-detail">
            <span class="review-item-detail-label">Field</span>
            <span class="review-item-detail-value">${escapeHtml(item.field || '')}</span>
          </div>
          <div class="review-item-detail">
            <span class="review-item-detail-label">Graduation</span>
            <span class="review-item-detail-value">${formatDate(item.graduationDate)}</span>
          </div>
        </div>
      </div>
    `,
    skills: () => `
      <div class="review-item">
        <div class="review-item-header">
          <span class="review-item-title">${escapeHtml(item.name || 'Skill')}</span>
          <span class="review-item-meta">${escapeHtml(item.category || 'General')}</span>
        </div>
        <div class="review-item-details">
          <div class="review-item-detail">
            <span class="review-item-detail-label">Proficiency</span>
            <span class="review-item-detail-value">${escapeHtml(item.proficiency || '')}</span>
          </div>
          <div class="review-item-detail">
            <span class="review-item-detail-label">Years</span>
            <span class="review-item-detail-value">${escapeHtml(item.yearsExperience || '')}</span>
          </div>
        </div>
      </div>
    `,
    projects: () => `
      <div class="review-item">
        <div class="review-item-header">
          <span class="review-item-title">${escapeHtml(item.name || 'Project')}</span>
          <span class="review-item-meta">${escapeHtml(item.url || '')}</span>
        </div>
        <div class="review-item-details">
          <div class="review-item-detail">
            <span class="review-item-detail-label">Description</span>
            <span class="review-item-detail-value">${escapeHtml(item.description || '')}</span>
          </div>
          <div class="review-item-detail">
            <span class="review-item-detail-label">Technologies</span>
            <span class="review-item-detail-value">${escapeHtml(Array.isArray(item.technologies) ? item.technologies.join(', ') : item.technologies || '')}</span>
          </div>
        </div>
      </div>
    `,
    certifications: () => `
      <div class="review-item">
        <div class="review-item-header">
          <span class="review-item-title">${escapeHtml(item.name || 'Certification')}</span>
          <span class="review-item-meta">${escapeHtml(item.issuer || 'Issuer')}</span>
        </div>
        <div class="review-item-details">
          <div class="review-item-detail">
            <span class="review-item-detail-label">Date</span>
            <span class="review-item-detail-value">${formatDate(item.date)}</span>
          </div>
          <div class="review-item-detail">
            <span class="review-item-detail-label">Expiry</span>
            <span class="review-item-detail-value">${item.expiryDate ? formatDate(item.expiryDate) : 'Does not expire'}</span>
          </div>
          <div class="review-item-detail">
            <span class="review-item-detail-label">Credential ID</span>
            <span class="review-item-detail-value">${escapeHtml(item.credentialId || '')}</span>
          </div>
        </div>
      </div>
    `,
    languages: () => `
      <div class="review-item">
        <div class="review-item-header">
          <span class="review-item-title">${escapeHtml(item.language || 'Language')}</span>
          <span class="review-item-meta">${escapeHtml(item.proficiency || 'Proficiency')}</span>
        </div>
      </div>
    `
  };

  const template = templates[tabId];
  return template ? template() : '';
}

function renderTailoredDocuments() {
  const container = document.getElementById('tailoredDocuments');
  const documents = reviewData.tailoredDocuments || [];

  if (documents.length === 0) {
    container.innerHTML = '<p class="empty">No tailored documents generated yet</p>';
    return;
  }

  container.innerHTML = documents.map(doc => `
    <div class="review-document">
      <div class="review-document-header">
        <span class="review-document-type ${doc.documentType}">${doc.documentType === 'resume' ? '📄' : '✉️'} ${doc.documentType === 'resume' ? 'Resume' : 'Cover Letter'}</span>
        <span class="review-document-status ${doc.status?.toLowerCase() || 'unknown'}">${doc.status || 'Unknown'}</span>
      </div>
      <div class="review-document-preview">${escapeHtml(doc.content?.slice(0, 500) || '')}${doc.content?.length > 500 ? '...' : ''}</div>
    </div>
  `).join('');
}

function formatFieldName(key) {
  return key
    .replace(/([A-Z])/g, ' $1')
    .replace(/^./, str => str.toUpperCase())
    .replace(/_/g, ' ');
}

function formatDate(dateStr) {
  if (!dateStr) return 'Not specified';
  try {
    return new Date(dateStr).toLocaleDateString('en-US', { year: 'numeric', month: 'short' });
  } catch {
    return dateStr;
  }
}

function escapeHtml(text) {
  const div = document.createElement('div');
  div.textContent = text;
  return div.innerHTML;
}

function setupTabSwitching() {
  const tabs = document.querySelectorAll('.review-tab');
  tabs.forEach(tab => {
    tab.addEventListener('click', () => {
      const tabName = tab.dataset.tab;

      tabs.forEach(t => {
        t.classList.remove('active');
        t.setAttribute('aria-selected', 'false');
      });
      tab.classList.add('active');
      tab.setAttribute('aria-selected', 'true');

      document.querySelectorAll('.review-tab-panel').forEach(p => p.classList.remove('active'));
      document.getElementById(`panel-${tabName}`)?.classList.add('active');
    });
  });
}

function setupEventListeners() {
  closeBtn.addEventListener('click', closeModal);
  cancelBtn.addEventListener('click', closeModal);
  overlay.addEventListener('click', (e) => {
    if (e.target === overlay) closeModal();
  });

  confirmCheckbox.addEventListener('change', () => {
    submitBtn.disabled = !confirmCheckbox.checked;
  });

  submitBtn.addEventListener('click', submitApplication);

  document.addEventListener('keydown', (e) => {
    if (e.key === 'Escape') closeModal();
  });
}

function closeModal() {
  chrome.runtime.sendMessage({ type: 'REVIEW_COMPLETE', data: { submit: false } });
  window.close();
}

async function submitApplication() {
  if (!confirmCheckbox.checked) return;

  submitBtn.disabled = true;
  submitBtn.textContent = 'Submitting...';

  try {
    const response = await chrome.runtime.sendMessage({
      type: 'SUBMIT_APPLICATION',
      applicationData: reviewData.form,
      tailoredDocuments: reviewData.tailoredDocuments
    });

    if (response?.ok) {
      chrome.runtime.sendMessage({ type: 'REVIEW_COMPLETE', data: { submit: true, application: response.data.application } });
      window.close();
    } else {
      throw new Error(response?.error || 'Submission failed');
    }
  } catch (error) {
    submitBtn.disabled = false;
    submitBtn.textContent = 'Submit Application';
    alert('Failed to submit: ' + error.message);
  }
}

function showError(message) {
  document.getElementById('modalBody').innerHTML = `
    <div class="error-state">
      <p>${escapeHtml(message)}</p>
      <button class="review-btn review-btn-primary" onclick="window.close()">Close</button>
    </div>
  `;
}

document.addEventListener('DOMContentLoaded', async () => {
  setupTabSwitching();
  setupEventListeners();
  await loadReviewData();
});
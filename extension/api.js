async function request(url, options = {}, fetchImpl = fetch) {
  const controller = new AbortController();
  const timeoutId = setTimeout(() => controller.abort(), 30000);

  try {
    const response = await fetchImpl(url, {
      ...options,
      signal: controller.signal,
      headers: {
        'Content-Type': 'application/json',
        ...options.headers
      }
    });
    clearTimeout(timeoutId);

    if (response.ok) {
      return response.status === 204 ? null : response.json();
    }

    let detail = `Request failed (${response.status}).`;
    try {
      const problem = await response.json();
      detail = problem.detail ?? problem.message ?? detail;
    } catch {
      // Preserve the status-based fallback for non-JSON failures.
    }
    throw new Error(detail);
  } catch (error) {
    clearTimeout(timeoutId);
    if (error.name === 'AbortError') {
      throw new Error('Request timeout. Please check your connection.');
    }
    throw error;
  }
}

export async function login(apiBase, email, password, fetchImpl = fetch) {
  const result = await request(`${apiBase}/auth/login`, {
    method: 'POST',
    body: JSON.stringify({ email, password })
  }, fetchImpl);
  return result.token;
}

export function getProfile(apiBase, token, fetchImpl = fetch) {
  return request(`${apiBase}/users/me`, {
    headers: { Authorization: `Bearer ${token}` }
  }, fetchImpl);
}

export function createJobApplication(apiBase, token, application, fetchImpl = fetch) {
  return request(`${apiBase}/job-applications`, {
    method: 'POST',
    headers: { Authorization: `Bearer ${token}` },
    body: JSON.stringify(application)
  }, fetchImpl);
}

export function getMasterProfile(apiBase, token, fetchImpl = fetch) {
  return request(`${apiBase}/master-profile`, {
    headers: { Authorization: `Bearer ${token}` }
  }, fetchImpl);
}

export function getTailoredDocuments(apiBase, token, jobApplicationId, fetchImpl = fetch) {
  return request(`${apiBase}/tailored-documents/application/${jobApplicationId}`, {
    headers: { Authorization: `Bearer ${token}` }
  }, fetchImpl);
}

export function downloadDocument(apiBase, token, documentId, format = 'pdf', fetchImpl = fetch) {
  return request(`${apiBase}/tailored-documents/${documentId}/download?format=${format}`, {
    headers: { Authorization: `Bearer ${token}` }
  }, fetchImpl);
}

export async function uploadResume(apiBase, token, file, fetchImpl = fetch) {
  const formData = new FormData();
  formData.append('file', file);

  const response = await fetchImpl(`${apiBase}/master-profile/upload`, {
    method: 'POST',
    headers: { Authorization: `Bearer ${token}` },
    body: formData
  });

  if (!response.ok) {
    let detail = `Upload failed (${response.status}).`;
    try {
      const problem = await response.json();
      detail = problem.detail ?? problem.message ?? detail;
    } catch {}
    throw new Error(detail);
  }

  return response.json();
}

export function approveMasterProfile(apiBase, token, fetchImpl = fetch) {
  return request(`${apiBase}/master-profile/approve`, {
    method: 'POST',
    headers: { Authorization: `Bearer ${token}` }
  }, fetchImpl);
}

export function rejectMasterProfile(apiBase, token, feedback, fetchImpl = fetch) {
  return request(`${apiBase}/master-profile/reject`, {
    method: 'POST',
    headers: { Authorization: `Bearer ${token}` },
    body: JSON.stringify({ feedback })
  }, fetchImpl);
}

export function generateTailoredDocument(apiBase, token, documentRequest, fetchImpl = fetch) {
  return request(`${apiBase}/tailored-documents/generate`, {
    method: 'POST',
    headers: { Authorization: `Bearer ${token}` },
    body: JSON.stringify(documentRequest)
  }, fetchImpl);
}

export function approveDocument(apiBase, token, documentId, feedback, fetchImpl = fetch) {
  return request(`${apiBase}/tailored-documents/${documentId}/approve`, {
    method: 'POST',
    headers: { Authorization: `Bearer ${token}` },
    body: JSON.stringify({ feedback })
  }, fetchImpl);
}

export function rejectDocument(apiBase, token, documentId, feedback, fetchImpl = fetch) {
  return request(`${apiBase}/tailored-documents/${documentId}/reject`, {
    method: 'POST',
    headers: { Authorization: `Bearer ${token}` },
    body: JSON.stringify({ feedback })
  }, fetchImpl);
}
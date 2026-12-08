const tokenKey = 'authToken';
let lastToken;
let syncPromise = null;
let syncTimer;
let stopped = false;

function readWebAppToken() {
  try {
    return { accessible: true, token: window.localStorage.getItem(tokenKey) };
  } catch {
    return { accessible: false, token: null };
  }
}

async function syncAuthentication() {
  if (stopped) return null;
  if (syncPromise) return syncPromise;

  syncPromise = performSync();
  try {
    return await syncPromise;
  } finally {
    syncPromise = null;
  }
}

async function performSync() {
  if (!extensionContextAvailable()) {
    stopSyncing();
    return null;
  }

  const result = readWebAppToken();
  if (!result.accessible) return null;
  const token = result.token;
  if (token === lastToken) return token;

  try {
    if (token) {
      await chrome.storage.local.set({ [tokenKey]: token });
    } else {
      await chrome.storage.local.remove(tokenKey);
    }
    lastToken = token;
    return token;
  } catch {
    if (!extensionContextAvailable()) stopSyncing();
    return null;
  }
}

function extensionContextAvailable() {
  try {
    return Boolean(chrome?.runtime?.id && chrome?.storage?.local);
  } catch {
    return false;
  }
}

function stopSyncing() {
  stopped = true;
  if (syncTimer) window.clearInterval(syncTimer);
}

chrome.runtime.onMessage.addListener((message, _sender, sendResponse) => {
  if (message?.type !== 'GET_WEB_APP_AUTH') return false;

  syncAuthentication()
    .then(token => sendResponse({ token }))
    .catch(() => sendResponse({ token: null }));
  return true;
});

window.addEventListener('storage', event => {
  if (event.key === tokenKey || event.key === null) void syncAuthentication();
});

window.addEventListener('pagehide', stopSyncing, { once: true });

// A same-tab login does not fire a storage event, so keep the extension aligned
// while the JobTracker application is open.
syncTimer = window.setInterval(() => void syncAuthentication(), 1000);
void syncAuthentication();

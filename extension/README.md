# JobTracker Chrome Extension

This Manifest V3 extension signs in against the local JobTracker API and stores
the JWT in Chrome's session storage. Tracked jobs are written to the same backend
collection used by the Angular dashboard. Load this directory as an unpacked
extension in Chrome after starting the Compose application on port 4200.

On LinkedIn Jobs pages, the extension embeds a **Save to JobTrack** button beside
the selected job's Apply and Save actions. It captures the company, role,
canonical LinkedIn URL, and applied date, then saves through the authenticated API.

After changing the content script, reload the unpacked extension at
`chrome://extensions` and refresh or reopen the LinkedIn Jobs tab.

Reloading an extension invalidates content scripts already attached to open
tabs. Refresh existing JobTracker and LinkedIn tabs after every extension reload;
the authentication sync loop safely stops if it detects an invalidated context.

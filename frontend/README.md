# JobTracker frontend

An Angular 21 client for privately tracking job applications. Users can record
opportunities found on external sites, manage their pipeline and profile, and
receive real-time updates from the API. It does not publish job openings or
manage candidates.

## Current experience

- Authenticated dashboard with application search, filtering, status updates, reminders, notes, editing, and deletion
- SignalR synchronization with changes created by the browser extension
- Registration, email verification, login, guarded routes, and session-aware navigation
- Forgot-password and accessible reset-password flows with automatic sign-in redirection after success
- Profile editing for contact details, skills, experience, projects, and address
- Responsive slate/indigo visual system with reusable form and card styles
- Mobile navigation, keyboard focus states, semantic feedback, and reduced-motion support
- Branded JobTrack assets and application-focused About, Stats, and Footer content

Legacy recruiter, candidate, job-posting, and quote-related screens were removed
as part of the migration to a focused personal application tracker.

## Stack

- Angular 21 standalone components and Reactive Forms
- TypeScript 5.9 with strict template and compiler checks
- Tailwind CSS 3, RxJS, SignalR, and JWT decoding
- Nginx production container and `/api` reverse proxy

## Local development

```powershell
npm ci
npm start
```

Open `http://localhost:4200`. Development API values are defined in
`src/environments/environment.development.ts`.

For the full application, run Docker Compose from the parent workspace:

```powershell
Set-Location ..
docker compose up -d --build
docker compose ps -a
```

Nginx serves the compiled SPA, falls back to `index.html` for client routes,
proxies `/api/*` and SignalR traffic to `user-service`, and forwards `/health`.

## Validation

```powershell
npm run test:ci
npm run build
```

The production build currently reports an initial-bundle warning above the
configured 500 kB warning threshold; the 1 MB error limit remains enforced.

## Browser extension integration

The companion Manifest V3 extension lives at `../extension`. It
reuses the signed-in web session and saves applications through the same API.
After changing authentication or API routes, validate both client contracts.

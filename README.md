# Job Tracker

A full-stack job application tracking system with a .NET backend, Angular 21 frontend, and Chrome Manifest V3 extension.

## Project Structure

```
job-tracker/
├── backend/           # .NET 10 microservices (UserService, JobApplicationService, EmailService, ApiGateway)
├── frontend/          # Angular 21 application with Material Design
├── extension/         # Chrome Manifest V3 extension for job capture & autofill
├── certs/             # SSL certificates for local development
├── docker-compose.yml # Container orchestration
└── .env               # Environment configuration (not committed)
```

## Architecture

### Backend (`.NET 10`)
- **UserService** - Authentication, profiles, JWT tokens, password reset
- **JobApplicationService** - Job applications, CRUD, search, statistics
- **EmailService** - Background worker consuming Kafka messages for email delivery
- **ApiGateway** (Ocelot) - Routes requests to microservices
- **SharedKernel** - Common MediatR/CQRS patterns, DTOs, exceptions
- MongoDB for persistence, Kafka for async messaging

### Frontend (Angular 21)
- Standalone components, signals, reactive forms, RxJS
- Angular Material with black-and-white minimalist editorial design
- JWT authentication with HttpInterceptor + AuthGuard
- SignalR for real-time updates
- Features: Authentication, Profile Management, Master Profile (resume upload/extraction/review), Job Discovery (search/filters/matching scores), Job Applications (pipeline/status/bulk/export), Tailored Documents (AI generation/comparison/approval)

### Extension (Chrome Manifest V3)
- Job capture from LinkedIn, Indeed
- Autofill for Greenhouse, Lever, Workday
- Dynamic form detection with MutationObserver
- Master Profile integration for autofill data
- Review-before-submit modal with full data preview
- Secure backend communication with token storage
- Context menu support for quick tracking

## Security Defaults

- Rate-limited auth and account-recovery endpoints
- Password-reset codes and email-verification tokens hashed in MongoDB
- Reset code invalidated after 5 failed attempts
- User profiles only via authenticated `/api/users/me`
- Failed email deliveries: bounded retries → dead-letter topic
- Transactional MongoDB email outbox with encrypted token payloads

## Quick Start

### Prerequisites
- .NET 10 SDK
- Node.js 20+ / npm
- Docker & Docker Compose

### Configuration

```bash
# Copy example environment and fill in required credentials
cp example.env .env
# Edit .env: at minimum set JWT_SECRET_KEY and SMTP credentials
# MongoDB & Kafka are pre-configured for local Docker Compose
```

Required `.env` variables:
- `JWT_SECRET_KEY` (min 32 chars) — **required**
- `OUTBOX_ENCRYPTION_KEY` (min 32 chars, production) — optional, falls back to JWT_SECRET_KEY
- `SMTP_SERVER`, `SMTP_PORT`, `SMTP_SENDER_EMAIL`, `SMTP_SENDER_PASSWORD` — required for email delivery

Optional overrides (defaults work for local Docker):
- `CONNECTION_STRINGS` — MongoDB URI (default: `mongodb://mongodb:27017/?replicaSet=rs0`)
- `KAFKA_BOOTSTRAP_SERVERS` — Kafka broker (default: `kafka:9092`)
- `KAFKA_SECURITY_PROTOCOL` — `Plaintext` (local) or `SaslSsl` (cloud)

### Run with Docker (All-in-One)

```bash
docker compose up --build
```

This starts: MongoDB (replica set), Kafka + Zookeeper, Redis, UserService, JobApplicationService, EmailService, ApiGateway, Frontend.

Frontend: `http://localhost:4200`  
API Gateway: `http://localhost:8000` (internal only; frontend proxies `/api/*`)

### Run Locally (Development)

**Backend (with Docker for infrastructure only):**
```bash
# Start MongoDB, Kafka, Redis only
docker compose up -d mongodb mongodb-init zookeeper kafka redis

cd backend
dotnet restore
dotnet build
# Run each service from its folder (e.g., dotnet run --project UserService)
```

**Frontend:**
```bash
cd frontend
npm install
npm start
# Runs on http://localhost:4200 (proxies /api/* to backend)
```

**Extension:**
```bash
cd extension
npm install
npm run build
# Load dist/ folder in Chrome (Developer mode)
```

### Run Locally (Development)

**Backend:**
```bash
cd backend
dotnet restore
dotnet build
# Run each service or use docker-compose for dependencies
```

**Frontend:**
```bash
cd frontend
npm install
npm start
# Runs on http://localhost:4200
```

**Extension:**
```bash
cd extension
npm install
npm run build
# Load dist/ folder in Chrome (Developer mode)
```

## Development Notes

- MongoDB transactions require a replica set (configured in docker-compose)
- Frontend proxies `/api/*` to backend in development
- Extension communicates with frontend for auth sync, backend for API calls
- Use `example.env` as reference only — never commit real `.env`

## License

Personal project — not for distribution.
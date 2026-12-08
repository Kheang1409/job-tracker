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
- MongoDB (via Docker)
- Kafka (via Docker)

### Configuration

```bash
# Copy example environment and fill in real credentials
cp example.env .env
# Edit .env with MongoDB, JWT, Kafka, SMTP values
```

Required `.env` variables:
- `MONGODB_CONNECTION_STRING`
- `JWT_SECRET_KEY` (min 32 chars)
- `KAFKA_BOOTSTRAP_SERVERS`
- `SMTP_HOST`, `SMTP_PORT`, `SMTP_USER`, `SMTP_PASS`
- `OUTBOX_ENCRYPTION_KEY` (min 32 chars, production)

### Run with Docker

```bash
docker compose up --build
```

Frontend: `http://localhost:4200`  
API Gateway: `http://localhost:8000`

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
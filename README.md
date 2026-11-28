# 🎯 DebateLeague

AI-powered debate league platform with real-time scoring and evaluation.

## 🏗️ Architecture

Clean Architecture with:
- **API Layer**: ASP.NET Core Web API with SignalR
- **Application Layer**: Business logic and services
- **Domain Layer**: Entities and business rules
- **Infrastructure Layer**: Data access and external services

## 🛠️ Tech Stack

- .NET 9.0
- Entity Framework Core
- PostgreSQL (Npgsql)
- SignalR (real-time updates)
- A hosted background worker (evaluation and turn expiry)
- JWT Authentication
- OpenAI API (AI evaluation)

## 🚀 Getting Started
```bash
# Clone repository
git clone https://github.com/YOUR-USERNAME/DebateLeague.git

# Navigate to API project
cd DebateLeague/DebateLeague.API

# Configure secrets (stored in your user profile, never in the repo)
dotnet user-secrets set "JWT:SigningKey" "<random string, at least 64 chars>"
# Optional, only if FeatureFlags:EnableAIEvaluation is true:
dotnet user-secrets set "OpenAI:ApiKey" "<your OpenAI key>"

# Start PostgreSQL (docker compose, host port 5433) and point the app at it
docker compose up -d db
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5433;Database=debateleague;Username=debateleague;Password=debateleague_dev"

# Create the database
dotnet tool restore
dotnet ef database update --project ../DebateLeague.Infrastructure --startup-project .

# Run the application
dotnet run
```

In production, provide secrets as environment variables (`JWT__SigningKey`, `OpenAI__ApiKey`, `ConnectionStrings__Default`). `appsettings.json` holds non-secret settings only. Never commit keys.

## 📦 Project Structure
```
DebateLeague/
├── DebateLeague.API/          # Web API & SignalR
├── DebateLeague.Application/  # Business logic
├── DebateLeague.Domain/       # Entities & rules
├── DebateLeague.Infrastructure/ # Data & external services
└── DebateLeague.Tests/        # Unit & integration tests
```

## 🚢 Deployment

Production runs on one VPS with Docker Compose: images are built by GitHub Actions when a `vX.Y.Z` tag is pushed, deployed to staging, then to production after a manual approval. Setup, releasing, rollback, backups and key rotation are in [`docs/DEPLOYMENT.md`](docs/DEPLOYMENT.md). Security reports: [`SECURITY.md`](SECURITY.md). Release history: [`CHANGELOG.md`](CHANGELOG.md).

## 📄 License

MIT
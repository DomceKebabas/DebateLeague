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
- SQLite
- SignalR (real-time updates)
- Hangfire (background jobs)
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

# Create the database
dotnet tool restore
dotnet ef database update --project ../DebateLeague.Application --startup-project .

# Run the application
dotnet run
```

In production, provide secrets as environment variables (`JWT__SigningKey`, `OpenAI__ApiKey`). `appsettings.json` holds non-secret settings only. Never commit keys.

## 📦 Project Structure
```
DebateLeague/
├── DebateLeague.API/          # Web API & SignalR
├── DebateLeague.Application/  # Business logic
├── DebateLeague.Domain/       # Entities & rules
├── DebateLeague.Infrastructure/ # Data & external services
└── DebateLeague.Tests/        # Unit & integration tests
```

## 📄 License

MIT
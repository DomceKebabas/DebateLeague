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

# Run the application
dotnet run
```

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
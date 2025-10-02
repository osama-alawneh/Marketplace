# Marketplace Platform

A full-stack marketplace web application built with .NET 8 Web API backend and React/Next.js frontend.

## Project Structure

```
MarketplacePlatform/
├── src/
│   ├── Marketplace.Api/          # Web API layer (Controllers, Program.cs)
│   ├── Marketplace.Core/         # Domain entities, interfaces, DTOs
│   ├── Marketplace.Data/         # Data access layer (Repositories, Dapper)
│   ├── Marketplace.Services/     # Business logic layer
│   └── Marketplace.Infrastructure/ # Cross-cutting concerns (Auth, File Storage)
├── tests/
│   └── Marketplace.Tests/        # Unit and integration tests
└── MarketplacePlatform.sln       # Solution file
```

## Architecture

The application follows Clean Architecture principles:

- **API Layer**: HTTP concerns, routing, authentication/authorization
- **Services Layer**: Business logic and domain operations
- **Data Layer**: Database access using Dapper ORM
- **Core Layer**: Domain entities, interfaces, and DTOs
- **Infrastructure Layer**: External services and cross-cutting concerns

## Technology Stack

### Backend
- .NET 8 Web API
- Dapper for data access
- SQL Server database
- JWT authentication
- BCrypt for password hashing

### Frontend (Planned)
- Next.js with TypeScript
- Tailwind CSS
- Zustand for state management

## Getting Started

### Prerequisites
- .NET 8 SDK
- SQL Server (or Docker container)
- Node.js 18+ (for frontend)

### Database Setup
1. Update connection string in `appsettings.json`
2. Run database migrations (to be implemented in next tasks)

### Running the API
```bash
cd src/Marketplace.Api
dotnet run
```

The API will be available at `https://localhost:7000` and `http://localhost:5000`.

### API Documentation
Swagger UI is available at `/swagger` when running in development mode.

## Configuration

### JWT Settings
Configure JWT authentication in `appsettings.json`:
```json
{
  "JwtSettings": {
    "SecretKey": "your-secret-key-here",
    "Issuer": "MarketplaceApi",
    "Audience": "MarketplaceClient",
    "AccessTokenExpirationMinutes": 15,
    "RefreshTokenExpirationDays": 7
  }
}
```

### Database Connection
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost,1433;Database=MarketplaceDB;User Id=sa;Password=YourPassword;TrustServerCertificate=true;"
  }
}
```

## Development Status

✅ **Task 1: Project Structure and Core Infrastructure** - COMPLETED
- Created .NET solution with proper layered architecture
- Configured dependency injection container
- Set up database connection factory
- Implemented JWT authentication configuration
- Added CORS policy for frontend integration

### Next Steps
- Task 2: Database foundation and migrations
- Task 3: Authentication and authorization system
- Task 4: Product catalog system

## Contributing

This project follows the implementation plan defined in `.kiro/specs/marketplace-platform/tasks.md`.
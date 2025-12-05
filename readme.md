# WeatherAPI

A robust, secure weather data API built with .NET 8 that provides real-time weather information with caching, authentication, and comprehensive search capabilities.

## 🌟 Features

- **Real-time Weather Data**: Fetches current weather information from OpenWeatherMap API
- **Smart Caching**: 30-minute cache to optimize performance and reduce API calls
- **Advanced Search & Filtering**: Search weather data across cities with sorting options
- **Azure AD Authentication**: Secure access using JWT Bearer tokens and OAuth2
- **MongoDB Integration**: Persistent data storage with efficient querying
- **Docker Support**: Full containerization with Docker Compose
- **Swagger Documentation**: Interactive API documentation available at `/weathapi`
- **CI/CD Pipeline**: Automated builds and tests via GitHub Actions
- **Health Monitoring**: Built-in health check endpoint

## 🚀 Quick Start

### Prerequisites

- .NET 8 SDK
- Docker & Docker Compose
- MongoDB (or use the included Docker setup)
- OpenWeatherMap API key
- Azure AD application registration

### 1. Clone the Repository

### 2. Configuration	

Update `appsettings.json` with your configurations:

### 3. Run with Docker Compose

The API will be available at:
- API: `http://localhost:8080`
- Swagger UI: `http://localhost:8080/weathapi`
- MongoDB: `localhost:27018`

### 4. Alternative: Run Locally

Restore dependencies
dotnet restore

Build the solution
dotnet build

Run the application
dotnet run --project WeathAPI

## 📚 API Endpoints

### Authentication

All endpoints require Azure AD authentication. Include the JWT token in the Authorization header:

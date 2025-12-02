# Use the official .NET 8 SDK image for building
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build-env
WORKDIR /app

# Copy Directory.Packages.props first (for centralized package management)
COPY Directory.Packages.props ./

# Copy solution file and project files
COPY *.sln ./
COPY WeathAPI/*.csproj ./WeathAPI/
COPY WeathAPI.Core/*.csproj ./WeathAPI.Core/
COPY WeathAPI.Contracts/*.csproj ./WeathAPI.Contracts/
COPY WeathAPI.Infra/*.csproj ./WeathAPI.Infra/

# Restore dependencies
RUN dotnet restore

# Copy everything else and build
COPY . ./
RUN dotnet publish WeathAPI/WeathAPI.csproj -c Release -o out --no-restore

# Build runtime image
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app

# Create a non-root user
RUN groupadd -r appuser && useradd -r -g appuser appuser

# Copy published app
COPY --from=build-env /app/out .

# Change ownership to non-root user
RUN chown -R appuser:appuser /app
USER appuser

# Expose port
EXPOSE 8080

# Set environment variables
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

# Run the application
ENTRYPOINT ["dotnet", "WeathAPI.dll"]
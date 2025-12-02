# Use the official .NET 8 SDK image for building
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build-env
WORKDIR /app

# Set environment variables for NuGet
ENV NUGET_PACKAGES=/root/.nuget/packages
ENV DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1
ENV DOTNET_CLI_TELEMETRY_OPTOUT=1

# Copy Directory.Packages.props and solution file first
COPY Directory.Packages.props ./
COPY *.sln ./

# Copy all project files
COPY WeathAPI/WeathAPI.csproj ./WeathAPI/
COPY WeathAPI.Core/WeathAPI.Core.csproj ./WeathAPI.Core/
COPY WeathAPI.Contracts/WeathAPI.Contracts.csproj ./WeathAPI.Contracts/
COPY WeathAPI.Infra/WeathAPI.Infra.csproj ./WeathAPI.Infra/

# Clear NuGet cache and restore dependencies with detailed output
RUN echo "Clearing NuGet cache..." \
    && dotnet nuget locals all --clear \
    && echo "Starting package restore..." \
    && dotnet restore --verbosity detailed \
    && echo "Package restore completed successfully"

# Verify restore was successful
RUN echo "Verifying package references..." \
    && dotnet list package \
    && echo "Package verification completed"

# Copy source code
COPY WeathAPI/ ./WeathAPI/
COPY WeathAPI.Core/ ./WeathAPI.Core/
COPY WeathAPI.Contracts/ ./WeathAPI.Contracts/
COPY WeathAPI.Infra/ ./WeathAPI.Infra/

# Build the solution
RUN echo "Building solution..." \
    && dotnet build WeathAPI/WeathAPI.csproj -c Release --no-restore --verbosity normal \
    && echo "Build completed successfully"

# Publish the application
RUN echo "Publishing application..." \
    && dotnet publish WeathAPI/WeathAPI.csproj -c Release -o out --no-restore --verbosity normal \
    && echo "Publish completed successfully"

# Build runtime image
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app

# Create a non-root user for security
RUN groupadd -r appuser && useradd -r -g appuser appuser

# Copy published application
COPY --from=build-env /app/out .

# Set ownership and switch to non-root user
RUN chown -R appuser:appuser /app
USER appuser

# Expose port
EXPOSE 8080

# Configure environment
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

# Health check (optional)
HEALTHCHECK --interval=30s --timeout=3s --start-period=5s --retries=3 \
    CMD curl -f http://localhost:8080/health || exit 1

# Run the application
ENTRYPOINT ["dotnet", "WeathAPI.dll"]
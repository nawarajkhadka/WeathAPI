# Use the official .NET 8 SDK image for building
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build-env
WORKDIR /app

# Disable fallback folders completely
ENV NUGET_FALLBACK_PACKAGES=""
ENV DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1

# Copy files
COPY Directory.Packages.props ./
COPY *.sln ./
COPY WeathAPI/*.csproj ./WeathAPI/
COPY WeathAPI.Core/*.csproj ./WeathAPI.Core/
COPY WeathAPI.Contracts/*.csproj ./WeathAPI.Contracts/
COPY WeathAPI.Infra/*.csproj ./WeathAPI.Infra/

# Restore with explicit package folder
RUN dotnet restore --packages /root/.nuget/packages

# Copy source and build
COPY . ./
RUN dotnet publish WeathAPI/WeathAPI.csproj -c Release -o out

# Runtime
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build-env /app/out .
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "WeathAPI.dll"]
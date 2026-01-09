# ===== Build stage =====
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy everything from solution root (WebApplication + Domain/Repository/Service)
COPY . .

# Restore all projects
RUN dotnet restore

# Publish the WebApplication project
RUN dotnet publish WebApplication/WebApplication.csproj -c Release -o /app/out

# ===== Runtime stage =====
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app

COPY --from=build /app/out .

EXPOSE 5185

ENTRYPOINT ["dotnet", "WebApplication.dll"]

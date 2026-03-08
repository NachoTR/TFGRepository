# Base
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

# Build
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy backend individual projects
COPY app/backend/TFG.Domain/TFG.Domain.csproj app/backend/TFG.Domain/
COPY app/backend/TFG.Application/TFG.Application.csproj app/backend/TFG.Application/
COPY app/backend/TFG.Infrastructure/TFG.Infrastructure.csproj app/backend/TFG.Infrastructure/
COPY app/backend/TFG.API/TFG.API.csproj app/backend/TFG.API/

RUN dotnet restore app/backend/TFG.API/TFG.API.csproj

# Copy backend code
COPY app/backend app/backend

WORKDIR /src/app/backend/TFG.API
# Compile
RUN dotnet build TFG.API.csproj -c Release -o /app/build

# Publish
FROM build AS publish
RUN dotnet publish TFG.API.csproj -c Release -o /app/publish

# Final image
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .

# Copy audios folder
COPY ../../app/audios /audios/

ENTRYPOINT ["dotnet", "TFG.API.dll"]
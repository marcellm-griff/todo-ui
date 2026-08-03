# --- Build stage ---
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Restore first, using only the csproj, so this layer is cached
# as long as dependencies don't change.
COPY TodoApp.csproj .
RUN dotnet restore TodoApp.csproj

# Now copy the rest of the source and publish.
COPY . .
RUN dotnet publish TodoApp.csproj -c Release -o /app/publish --no-restore

# --- Runtime stage ---
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080

# Run as a non-root user.
RUN adduser --disabled-password --gecos "" --uid 1654 appuser
USER appuser

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "TodoApp.dll"]

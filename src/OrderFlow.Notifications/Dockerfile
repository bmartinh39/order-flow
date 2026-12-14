# Build from the repository root: docker build -f src/OrderFlow.Notifications/Dockerfile .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /repo

# Restore first, from project files only, so this layer is cached until dependencies change.
COPY src/OrderFlow.Notifications/OrderFlow.Notifications.csproj src/OrderFlow.Notifications/
COPY src/OrderFlow.Contracts/OrderFlow.Contracts.csproj src/OrderFlow.Contracts/
COPY src/OrderFlow.Messaging/OrderFlow.Messaging.csproj src/OrderFlow.Messaging/
RUN dotnet restore src/OrderFlow.Notifications

COPY src/ src/
RUN dotnet publish src/OrderFlow.Notifications -c Release --no-restore -o /app

FROM mcr.microsoft.com/dotnet/runtime:10.0
WORKDIR /app
COPY --from=build /app .
USER app
ENTRYPOINT ["dotnet", "OrderFlow.Notifications.dll"]

# --- Etapa de compilación ---
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Restauramos primero para aprovechar la caché de capas.
COPY QpiqueApi/QpiqueApi.csproj QpiqueApi/
RUN dotnet restore QpiqueApi/QpiqueApi.csproj

COPY . .
RUN dotnet publish QpiqueApi/QpiqueApi.csproj -c Release -o /app/publish /p:UseAppHost=false

# --- Etapa de ejecución ---
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_RUNNING_IN_CONTAINER=true

EXPOSE 8080

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "QpiqueApi.dll"]

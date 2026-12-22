# API image. Build from the repository root: docker build -f src/Api/Dockerfile .
# The SDK stage runs on the build machine's platform and cross-publishes for the target (e.g. linux/arm64 on Oracle A1).
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG TARGETARCH
WORKDIR /src
COPY . .
RUN dotnet publish src/Api/Api.csproj -c Release -a $TARGETARCH -o /app /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
# Photos, chat photos and Data Protection keys live under /app/data (a volume in deploy/docker-compose.prod.yml).
RUN mkdir -p /app/data && chown -R app:app /app/data
USER app
ENV ASPNETCORE_URLS=http://+:8080 \
    DataProtection__KeysPath=/app/data/keys
EXPOSE 8080
ENTRYPOINT ["dotnet", "RentalPlatform.Api.dll"]

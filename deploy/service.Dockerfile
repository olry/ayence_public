FROM mcr.microsoft.com/dotnet/sdk:8.0-alpine AS build
ARG PROJECT
WORKDIR /src
COPY Ayence.sln .
COPY shared/ shared/
COPY services/ services/
RUN dotnet restore "$PROJECT"
RUN dotnet publish "$PROJECT" -c Release -o /app --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0-alpine
RUN apk add --no-cache curl \
    && addgroup -S ayence && adduser -S -G ayence -H ayence
WORKDIR /app
COPY --from=build /app .
COPY deploy/healthcheck.sh /app/healthcheck.sh
ARG PROJECT
RUN echo "$PROJECT" | sed 's#.*/##; s#\.csproj$#.dll#' > /app/.entry && chmod +x /app/healthcheck.sh
RUN mkdir -p /keys /app/.mail /data/material && chown ayence:ayence /keys /app/.mail /data/material
ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1 \
    DOTNET_gcServer=0 \
    DOTNET_GCConserveMemory=5 \
    DOTNET_GCgen0size=0x400000 \
    DOTNET_TieredPGO=0 \
    DOTNET_CLI_TELEMETRY_OPTOUT=1 \
    DOTNET_NOLOGO=1
EXPOSE 8080 8443
USER ayence
HEALTHCHECK --interval=30s --timeout=3s --start-period=60s --start-interval=2s --retries=3 CMD /app/healthcheck.sh
CMD ["sh", "-c", "exec dotnet \"$(cat /app/.entry)\""]

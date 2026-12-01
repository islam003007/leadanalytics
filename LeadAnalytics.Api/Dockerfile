FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["LeadAnalytics.Api/LeadAnalytics.Api.csproj", "LeadAnalytics.Api/"]
COPY ["LeadAnalytics.Infrastructure/LeadAnalytics.Infrastructure.csproj", "LeadAnalytics.Infrastructure/"]
COPY ["LeadAnalytics.Application/LeadAnalytics.Application.csproj", "LeadAnalytics.Application/"]
COPY ["LeadAnalytics.Domain/LeadAnalytics.Domain.csproj", "LeadAnalytics.Domain/"]
COPY ["LeadAnalytics.SharedKernel/LeadAnalytics.SharedKernel.csproj", "LeadAnalytics.SharedKernel/"]
RUN --mount=type=cache,target=/root/.nuget/packages dotnet restore "./LeadAnalytics.Api/LeadAnalytics.Api.csproj"
COPY . .
WORKDIR "/src/LeadAnalytics.Api"
RUN dotnet build "./LeadAnalytics.Api.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./LeadAnalytics.Api.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
USER root
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*
USER $APP_UID
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "LeadAnalytics.Api.dll"]

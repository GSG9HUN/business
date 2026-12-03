FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 8080

FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:9.0 AS build
ARG configuration=Release
WORKDIR /src
COPY ["Directory.Build.props", "./"]

COPY ["src/MelodiasMario.Api/MelodiasMario.Api.csproj", "src/MelodiasMario.Api/"]
COPY ["src/MelodiasMario.Domain/MelodiasMario.Domain.csproj", "src/MelodiasMario.Domain/"]
COPY ["src/MelodiasMario.Application/MelodiasMario.Application.csproj", "src/MelodiasMario.Application/"]
COPY ["src/MelodiasMario.Infrastructure/MelodiasMario.Infrastructure.csproj", "src/MelodiasMario.Infrastructure/"]
COPY ["src/MelodiasMario.Contracts/MelodiasMario.Contracts.csproj", "src/MelodiasMario.Contracts/"]
COPY ["src/MelodiasMario.Persistence/MelodiasMario.Persistence.csproj", "src/MelodiasMario.Persistence/"]
RUN dotnet restore "src/MelodiasMario.Api/MelodiasMario.Api.csproj"

COPY . .
WORKDIR "/src/src/MelodiasMario.Api"
RUN dotnet publish "MelodiasMario.Api.csproj" -c $configuration -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
USER app
ENTRYPOINT ["dotnet", "API.dll"]

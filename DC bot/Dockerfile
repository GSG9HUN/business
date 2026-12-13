FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app

FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:9.0 AS build
ARG configuration=Release
WORKDIR /src
COPY ["DC bot/DC bot.csproj", "DC bot/"]
COPY ["DC bot.Contracts/DC bot.Contracts.csproj", "DC bot.Contracts/"]
COPY ["DC bot.Persistence/DC bot.Persistence.csproj", "DC bot.Persistence/"]
COPY ["src/Services/Identity/MelodiasMario.Identity.Core/MelodiasMario.Identity.Core.csproj", "src/Services/Identity/MelodiasMario.Identity.Core/"]
COPY ["src/Services/Playback/MelodiasMario.Playback.Core/MelodiasMario.Playback.Core.csproj", "src/Services/Playback/MelodiasMario.Playback.Core/"]
COPY ["src/Services/Playlists/MelodiasMario.Playlists.Core/MelodiasMario.Playlists.Core.csproj", "src/Services/Playlists/MelodiasMario.Playlists.Core/"]
COPY ["src/Services/Identity/MelodiasMario.Identity.Contracts/MelodiasMario.Identity.Contracts.csproj", "src/Services/Identity/MelodiasMario.Identity.Contracts/"]
COPY ["src/BuildingBlocks/MelodiasMario.InternalHttp/MelodiasMario.InternalHttp.csproj", "src/BuildingBlocks/MelodiasMario.InternalHttp/"]
COPY ["src/Services/Playback/MelodiasMario.Playback.Infrastructure/MelodiasMario.Playback.Infrastructure.csproj", "src/Services/Playback/MelodiasMario.Playback.Infrastructure/"]
COPY ["src/Services/Playlists/MelodiasMario.Playlists.Contracts/MelodiasMario.Playlists.Contracts.csproj", "src/Services/Playlists/MelodiasMario.Playlists.Contracts/"]
COPY ["src/Services/Discovery/MelodiasMario.Discovery.Contracts/MelodiasMario.Discovery.Contracts.csproj", "src/Services/Discovery/MelodiasMario.Discovery.Contracts/"]
COPY ["src/Services/Discovery/MelodiasMario.Discovery.Core/MelodiasMario.Discovery.Core.csproj", "src/Services/Discovery/MelodiasMario.Discovery.Core/"]
COPY ["src/Services/Discovery/MelodiasMario.Discovery.Infrastructure/MelodiasMario.Discovery.Infrastructure.csproj", "src/Services/Discovery/MelodiasMario.Discovery.Infrastructure/"]
COPY ["src/Services/Playback/MelodiasMario.Playback.Contracts/MelodiasMario.Playback.Contracts.csproj", "src/Services/Playback/MelodiasMario.Playback.Contracts/"]
COPY ["src/Services/Playback/MelodiasMario.Playback.Persistence/MelodiasMario.Playback.Persistence.csproj", "src/Services/Playback/MelodiasMario.Playback.Persistence/"]
COPY ["src/Services/Playback/MelodiasMario.Playback.Host/MelodiasMario.Playback.Host.csproj", "src/Services/Playback/MelodiasMario.Playback.Host/"]
RUN dotnet restore "DC bot/DC bot.csproj"
COPY . .
WORKDIR "/src/DC bot"
RUN dotnet build "DC bot.csproj" -c $configuration -o /app/build

FROM build AS publish
ARG configuration=Release
RUN dotnet publish "DC bot.csproj" -c $configuration -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
USER app
ENTRYPOINT ["dotnet", "MelodiasMario.dll"]
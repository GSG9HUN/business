FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY global.json ./
COPY ["src/Services/Playback/MelodiasMario.Playback.Core/MelodiasMario.Playback.Core.csproj", "src/Services/Playback/MelodiasMario.Playback.Core/"]
COPY ["src/Services/Playback/MelodiasMario.Playback.Contracts/MelodiasMario.Playback.Contracts.csproj", "src/Services/Playback/MelodiasMario.Playback.Contracts/"]
COPY ["src/Services/Playback/MelodiasMario.Playback.Persistence/MelodiasMario.Playback.Persistence.csproj", "src/Services/Playback/MelodiasMario.Playback.Persistence/"]
COPY ["src/Services/Playback/MelodiasMario.Playback.Infrastructure/MelodiasMario.Playback.Infrastructure.csproj", "src/Services/Playback/MelodiasMario.Playback.Infrastructure/"]
COPY ["src/Services/Playback/MelodiasMario.Playback.Host/MelodiasMario.Playback.Host.csproj", "src/Services/Playback/MelodiasMario.Playback.Host/"]
COPY ["src/BuildingBlocks/MelodiasMario.InternalHttp/MelodiasMario.InternalHttp.csproj", "src/BuildingBlocks/MelodiasMario.InternalHttp/"]
COPY ["src/Services/Playlists/MelodiasMario.Playlists.Contracts/MelodiasMario.Playlists.Contracts.csproj", "src/Services/Playlists/MelodiasMario.Playlists.Contracts/"]
COPY ["src/Services/Discovery/MelodiasMario.Discovery.Contracts/MelodiasMario.Discovery.Contracts.csproj", "src/Services/Discovery/MelodiasMario.Discovery.Contracts/"]
COPY ["src/Services/Identity/MelodiasMario.Identity.Contracts/MelodiasMario.Identity.Contracts.csproj", "src/Services/Identity/MelodiasMario.Identity.Contracts/"]
RUN dotnet restore "src/Services/Playback/MelodiasMario.Playback.Host/MelodiasMario.Playback.Host.csproj"
COPY ["src/Services/Playback/MelodiasMario.Playback.Core/", "src/Services/Playback/MelodiasMario.Playback.Core/"]
COPY ["src/Services/Playback/MelodiasMario.Playback.Contracts/", "src/Services/Playback/MelodiasMario.Playback.Contracts/"]
COPY ["src/BuildingBlocks/PostgreSql/", "src/BuildingBlocks/PostgreSql/"]
COPY ["src/Services/Playback/MelodiasMario.Playback.Persistence/", "src/Services/Playback/MelodiasMario.Playback.Persistence/"]
COPY ["src/Services/Playback/MelodiasMario.Playback.Infrastructure/", "src/Services/Playback/MelodiasMario.Playback.Infrastructure/"]
COPY ["src/Services/Playback/MelodiasMario.Playback.Host/", "src/Services/Playback/MelodiasMario.Playback.Host/"]
COPY ["src/BuildingBlocks/MelodiasMario.InternalHttp/", "src/BuildingBlocks/MelodiasMario.InternalHttp/"]
COPY ["src/Services/Playlists/MelodiasMario.Playlists.Contracts/", "src/Services/Playlists/MelodiasMario.Playlists.Contracts/"]
COPY ["src/Services/Discovery/MelodiasMario.Discovery.Contracts/", "src/Services/Discovery/MelodiasMario.Discovery.Contracts/"]
COPY ["src/Services/Identity/MelodiasMario.Identity.Contracts/", "src/Services/Identity/MelodiasMario.Identity.Contracts/"]
RUN dotnet publish "src/Services/Playback/MelodiasMario.Playback.Host/MelodiasMario.Playback.Host.csproj" --configuration Release --no-restore --output /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
COPY --from=build /app/publish .
# Either image may populate a new local volume first. Only the guard and Playback mount it.
RUN mkdir -p /mm-fence/primary/state /mm-fence/backup/state && chmod 1777 /mm-fence/primary/state /mm-fence/backup/state
USER app
ENTRYPOINT ["dotnet", "MelodiasMario.Playback.Host.dll"]

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY global.json ./
COPY ["src/Gateways/MelodiasMario.MobileGateway/MelodiasMario.MobileGateway.csproj", "src/Gateways/MelodiasMario.MobileGateway/"]
COPY ["src/BuildingBlocks/MelodiasMario.InternalHttp/MelodiasMario.InternalHttp.csproj", "src/BuildingBlocks/MelodiasMario.InternalHttp/"]
COPY ["src/Services/Playback/MelodiasMario.Playback.Contracts/MelodiasMario.Playback.Contracts.csproj", "src/Services/Playback/MelodiasMario.Playback.Contracts/"]
COPY ["src/Services/Identity/MelodiasMario.Identity.Contracts/MelodiasMario.Identity.Contracts.csproj", "src/Services/Identity/MelodiasMario.Identity.Contracts/"]
COPY ["src/Services/Discovery/MelodiasMario.Discovery.Contracts/MelodiasMario.Discovery.Contracts.csproj", "src/Services/Discovery/MelodiasMario.Discovery.Contracts/"]
COPY ["src/Services/Playlists/MelodiasMario.Playlists.Contracts/MelodiasMario.Playlists.Contracts.csproj", "src/Services/Playlists/MelodiasMario.Playlists.Contracts/"]
RUN dotnet restore "src/Gateways/MelodiasMario.MobileGateway/MelodiasMario.MobileGateway.csproj"
COPY ["src/Gateways/MelodiasMario.MobileGateway/", "src/Gateways/MelodiasMario.MobileGateway/"]
COPY ["src/BuildingBlocks/MelodiasMario.InternalHttp/", "src/BuildingBlocks/MelodiasMario.InternalHttp/"]
COPY ["src/Services/Playback/MelodiasMario.Playback.Contracts/", "src/Services/Playback/MelodiasMario.Playback.Contracts/"]
COPY ["src/Services/Identity/MelodiasMario.Identity.Contracts/", "src/Services/Identity/MelodiasMario.Identity.Contracts/"]
COPY ["src/Services/Discovery/MelodiasMario.Discovery.Contracts/", "src/Services/Discovery/MelodiasMario.Discovery.Contracts/"]
COPY ["src/Services/Playlists/MelodiasMario.Playlists.Contracts/", "src/Services/Playlists/MelodiasMario.Playlists.Contracts/"]
RUN dotnet publish "src/Gateways/MelodiasMario.MobileGateway/MelodiasMario.MobileGateway.csproj" --configuration Release --no-restore --output /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
COPY --from=build /app/publish .
USER app
ENTRYPOINT ["dotnet", "MelodiasMario.MobileGateway.dll"]

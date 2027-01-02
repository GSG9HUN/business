FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY global.json ./
COPY ["src/Services/Playlists/MelodiasMario.Playlists.Core/MelodiasMario.Playlists.Core.csproj", "src/Services/Playlists/MelodiasMario.Playlists.Core/"]
COPY ["src/Services/Playlists/MelodiasMario.Playlists.Contracts/MelodiasMario.Playlists.Contracts.csproj", "src/Services/Playlists/MelodiasMario.Playlists.Contracts/"]
COPY ["src/Services/Playlists/MelodiasMario.Playlists.Persistence/MelodiasMario.Playlists.Persistence.csproj", "src/Services/Playlists/MelodiasMario.Playlists.Persistence/"]
COPY ["src/Services/Playlists/MelodiasMario.Playlists.Infrastructure/MelodiasMario.Playlists.Infrastructure.csproj", "src/Services/Playlists/MelodiasMario.Playlists.Infrastructure/"]
COPY ["src/Services/Playlists/MelodiasMario.Playlists.Api/MelodiasMario.Playlists.Api.csproj", "src/Services/Playlists/MelodiasMario.Playlists.Api/"]
COPY ["src/BuildingBlocks/MelodiasMario.InternalHttp/MelodiasMario.InternalHttp.csproj", "src/BuildingBlocks/MelodiasMario.InternalHttp/"]
COPY ["src/Services/Identity/MelodiasMario.Identity.Contracts/MelodiasMario.Identity.Contracts.csproj", "src/Services/Identity/MelodiasMario.Identity.Contracts/"]
RUN dotnet restore "src/Services/Playlists/MelodiasMario.Playlists.Api/MelodiasMario.Playlists.Api.csproj"
COPY ["src/Services/Playlists/MelodiasMario.Playlists.Core/", "src/Services/Playlists/MelodiasMario.Playlists.Core/"]
COPY ["src/Services/Playlists/MelodiasMario.Playlists.Contracts/", "src/Services/Playlists/MelodiasMario.Playlists.Contracts/"]
COPY ["src/BuildingBlocks/PostgreSql/", "src/BuildingBlocks/PostgreSql/"]
COPY ["src/Services/Playlists/MelodiasMario.Playlists.Persistence/", "src/Services/Playlists/MelodiasMario.Playlists.Persistence/"]
COPY ["src/Services/Playlists/MelodiasMario.Playlists.Infrastructure/", "src/Services/Playlists/MelodiasMario.Playlists.Infrastructure/"]
COPY ["src/Services/Playlists/MelodiasMario.Playlists.Api/", "src/Services/Playlists/MelodiasMario.Playlists.Api/"]
COPY ["src/BuildingBlocks/MelodiasMario.InternalHttp/", "src/BuildingBlocks/MelodiasMario.InternalHttp/"]
COPY ["src/Services/Identity/MelodiasMario.Identity.Contracts/", "src/Services/Identity/MelodiasMario.Identity.Contracts/"]
RUN dotnet publish "src/Services/Playlists/MelodiasMario.Playlists.Api/MelodiasMario.Playlists.Api.csproj" --configuration Release --no-restore --output /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
COPY --from=build /app/publish .
USER app
ENTRYPOINT ["dotnet", "MelodiasMario.Playlists.Api.dll"]

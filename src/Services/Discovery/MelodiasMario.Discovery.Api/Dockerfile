FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY global.json ./
COPY ["src/Services/Discovery/MelodiasMario.Discovery.Core/MelodiasMario.Discovery.Core.csproj", "src/Services/Discovery/MelodiasMario.Discovery.Core/"]
COPY ["src/Services/Discovery/MelodiasMario.Discovery.Contracts/MelodiasMario.Discovery.Contracts.csproj", "src/Services/Discovery/MelodiasMario.Discovery.Contracts/"]
COPY ["src/Services/Discovery/MelodiasMario.Discovery.Persistence/MelodiasMario.Discovery.Persistence.csproj", "src/Services/Discovery/MelodiasMario.Discovery.Persistence/"]
COPY ["src/Services/Discovery/MelodiasMario.Discovery.Infrastructure/MelodiasMario.Discovery.Infrastructure.csproj", "src/Services/Discovery/MelodiasMario.Discovery.Infrastructure/"]
COPY ["src/Services/Discovery/MelodiasMario.Discovery.Api/MelodiasMario.Discovery.Api.csproj", "src/Services/Discovery/MelodiasMario.Discovery.Api/"]
COPY ["src/BuildingBlocks/MelodiasMario.InternalHttp/MelodiasMario.InternalHttp.csproj", "src/BuildingBlocks/MelodiasMario.InternalHttp/"]
RUN dotnet restore "src/Services/Discovery/MelodiasMario.Discovery.Api/MelodiasMario.Discovery.Api.csproj"
COPY ["src/Services/Discovery/MelodiasMario.Discovery.Core/", "src/Services/Discovery/MelodiasMario.Discovery.Core/"]
COPY ["src/Services/Discovery/MelodiasMario.Discovery.Contracts/", "src/Services/Discovery/MelodiasMario.Discovery.Contracts/"]
COPY ["src/BuildingBlocks/PostgreSql/", "src/BuildingBlocks/PostgreSql/"]
COPY ["src/Services/Discovery/MelodiasMario.Discovery.Persistence/", "src/Services/Discovery/MelodiasMario.Discovery.Persistence/"]
COPY ["src/Services/Discovery/MelodiasMario.Discovery.Infrastructure/", "src/Services/Discovery/MelodiasMario.Discovery.Infrastructure/"]
COPY ["src/Services/Discovery/MelodiasMario.Discovery.Api/", "src/Services/Discovery/MelodiasMario.Discovery.Api/"]
COPY ["src/BuildingBlocks/MelodiasMario.InternalHttp/", "src/BuildingBlocks/MelodiasMario.InternalHttp/"]
RUN dotnet publish "src/Services/Discovery/MelodiasMario.Discovery.Api/MelodiasMario.Discovery.Api.csproj" --configuration Release --no-restore --output /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
COPY --from=build /app/publish .
USER app
ENTRYPOINT ["dotnet", "MelodiasMario.Discovery.Api.dll"]

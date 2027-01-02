FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY global.json ./
COPY ["src/Services/Identity/MelodiasMario.Identity.Core/MelodiasMario.Identity.Core.csproj", "src/Services/Identity/MelodiasMario.Identity.Core/"]
COPY ["src/Services/Identity/MelodiasMario.Identity.Contracts/MelodiasMario.Identity.Contracts.csproj", "src/Services/Identity/MelodiasMario.Identity.Contracts/"]
COPY ["src/Services/Identity/MelodiasMario.Identity.Persistence/MelodiasMario.Identity.Persistence.csproj", "src/Services/Identity/MelodiasMario.Identity.Persistence/"]
COPY ["src/Services/Identity/MelodiasMario.Identity.Infrastructure/MelodiasMario.Identity.Infrastructure.csproj", "src/Services/Identity/MelodiasMario.Identity.Infrastructure/"]
COPY ["src/Services/Identity/MelodiasMario.Identity.Api/MelodiasMario.Identity.Api.csproj", "src/Services/Identity/MelodiasMario.Identity.Api/"]
COPY ["src/BuildingBlocks/MelodiasMario.InternalHttp/MelodiasMario.InternalHttp.csproj", "src/BuildingBlocks/MelodiasMario.InternalHttp/"]
RUN dotnet restore "src/Services/Identity/MelodiasMario.Identity.Api/MelodiasMario.Identity.Api.csproj"
COPY ["src/Services/Identity/MelodiasMario.Identity.Core/", "src/Services/Identity/MelodiasMario.Identity.Core/"]
COPY ["src/Services/Identity/MelodiasMario.Identity.Contracts/", "src/Services/Identity/MelodiasMario.Identity.Contracts/"]
COPY ["src/BuildingBlocks/PostgreSql/", "src/BuildingBlocks/PostgreSql/"]
COPY ["src/Services/Identity/MelodiasMario.Identity.Persistence/", "src/Services/Identity/MelodiasMario.Identity.Persistence/"]
COPY ["src/Services/Identity/MelodiasMario.Identity.Infrastructure/", "src/Services/Identity/MelodiasMario.Identity.Infrastructure/"]
COPY ["src/Services/Identity/MelodiasMario.Identity.Api/", "src/Services/Identity/MelodiasMario.Identity.Api/"]
COPY ["src/BuildingBlocks/MelodiasMario.InternalHttp/", "src/BuildingBlocks/MelodiasMario.InternalHttp/"]
RUN dotnet publish "src/Services/Identity/MelodiasMario.Identity.Api/MelodiasMario.Identity.Api.csproj" --configuration Release --no-restore --output /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
COPY --from=build /app/publish .
USER app
ENTRYPOINT ["dotnet", "MelodiasMario.Identity.Api.dll"]

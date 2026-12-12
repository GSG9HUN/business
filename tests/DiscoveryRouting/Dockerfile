FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY global.json ./
COPY ["DC bot.Contracts/", "DC bot.Contracts/"]
COPY ["DC bot.Persistence/", "DC bot.Persistence/"]
COPY ["DC bot/", "DC bot/"]
COPY API/ API/
COPY src/BuildingBlocks/ src/BuildingBlocks/
COPY src/Services/ src/Services/
COPY src/Gateways/ src/Gateways/
COPY tests/DiscoveryRouting/ tests/DiscoveryRouting/
RUN dotnet build tests/DiscoveryRouting/DiscoveryRouting.csproj -c Release

FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /probe
COPY --from=build /src/tests/DiscoveryRouting/bin/Release/net9.0/ .
USER app
ENTRYPOINT ["dotnet", "DiscoveryRouting.dll"]

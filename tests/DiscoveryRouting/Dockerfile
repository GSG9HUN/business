FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY global.json ./
COPY src/BuildingBlocks/ src/BuildingBlocks/
COPY src/Services/ src/Services/
COPY src/Gateways/ src/Gateways/
COPY tests/DiscoveryRouting/ tests/DiscoveryRouting/
RUN dotnet build tests/DiscoveryRouting/DiscoveryRouting.csproj -c Release

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /probe
COPY --from=build /src/tests/DiscoveryRouting/bin/Release/net10.0/ .
USER app
ENTRYPOINT ["dotnet", "DiscoveryRouting.dll"]

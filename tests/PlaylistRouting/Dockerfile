FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY global.json ./
COPY src/Gateways/ src/Gateways/
COPY src/BuildingBlocks/ src/BuildingBlocks/
COPY src/Services/ src/Services/
COPY tests/PlaylistRouting/ tests/PlaylistRouting/
RUN dotnet publish tests/PlaylistRouting -c Release -o /probe

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /probe
COPY --from=build /probe .
USER app
ENTRYPOINT ["dotnet", "PlaylistRouting.dll"]

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY global.json ./
COPY ["DC bot.Contracts/", "DC bot.Contracts/"]
COPY ["DC bot.Persistence/", "DC bot.Persistence/"]
COPY src/BuildingBlocks/ src/BuildingBlocks/
COPY src/Services/ src/Services/
COPY tests/PlaylistRouting/ tests/PlaylistRouting/
RUN dotnet publish tests/PlaylistRouting -c Release -o /probe

FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /probe
COPY --from=build /probe .
USER app
ENTRYPOINT ["dotnet", "PlaylistRouting.dll"]

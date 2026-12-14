FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY global.json ./
COPY ["DC bot.Persistence/", "DC bot.Persistence/"]
COPY ["DC bot/", "DC bot/"]
COPY src/ src/
COPY tests/LocalStack/ tests/LocalStack/
RUN dotnet publish tests/LocalStack/PlaybackProbe.csproj -c Release -o /output /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
COPY --from=build /output/ .
USER app
ENTRYPOINT ["dotnet", "MelodiasMario.LocalStack.Tests.dll"]

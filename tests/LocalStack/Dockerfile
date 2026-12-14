FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY global.json ./
COPY src/ src/
COPY tests/LocalStack/ tests/LocalStack/
RUN dotnet publish tests/LocalStack/PlaybackProbe.csproj -c Release -o /output /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /output/ .
USER app
ENTRYPOINT ["dotnet", "MelodiasMario.LocalStack.Tests.dll"]

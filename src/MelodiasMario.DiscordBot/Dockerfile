FROM mcr.microsoft.com/dotnet/runtime:9.0 AS base
WORKDIR /app

FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:9.0 AS build
ARG configuration=Release
WORKDIR /src
COPY ["Directory.Build.props", "./"]
COPY ["src/MelodiasMario.DiscordBot/MelodiasMario.DiscordBot.csproj", "src/MelodiasMario.DiscordBot/"]
COPY ["src/MelodiasMario.Domain/MelodiasMario.Domain.csproj", "src/MelodiasMario.Domain/"]
COPY ["src/MelodiasMario.Application/MelodiasMario.Application.csproj", "src/MelodiasMario.Application/"]
COPY ["src/MelodiasMario.Infrastructure/MelodiasMario.Infrastructure.csproj", "src/MelodiasMario.Infrastructure/"]
COPY ["src/MelodiasMario.Contracts/MelodiasMario.Contracts.csproj", "src/MelodiasMario.Contracts/"]
COPY ["src/MelodiasMario.Persistence/MelodiasMario.Persistence.csproj", "src/MelodiasMario.Persistence/"]
RUN dotnet restore "src/MelodiasMario.DiscordBot/MelodiasMario.DiscordBot.csproj"
COPY . .
WORKDIR "/src/src/MelodiasMario.DiscordBot"
RUN dotnet build "MelodiasMario.DiscordBot.csproj" -c $configuration -o /app/build

FROM build AS publish
ARG configuration=Release
RUN dotnet publish "MelodiasMario.DiscordBot.csproj" -c $configuration -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
USER app
ENTRYPOINT ["dotnet", "MelodiasMario.dll"]

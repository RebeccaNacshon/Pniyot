FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/Pniyot.Domain/Pniyot.Domain.csproj src/Pniyot.Domain/
COPY src/Pniyot.Application/Pniyot.Application.csproj src/Pniyot.Application/
COPY src/Pniyot.Infrastructure/Pniyot.Infrastructure.csproj src/Pniyot.Infrastructure/
COPY tools/Pniyot.Seeder/Pniyot.Seeder.csproj tools/Pniyot.Seeder/
RUN dotnet restore tools/Pniyot.Seeder/Pniyot.Seeder.csproj

COPY src/ src/
COPY tools/Pniyot.Seeder/ tools/Pniyot.Seeder/
RUN dotnet publish tools/Pniyot.Seeder/Pniyot.Seeder.csproj -c Release --no-restore -o /app

FROM mcr.microsoft.com/dotnet/runtime:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
ENTRYPOINT ["dotnet", "Pniyot.Seeder.dll"]

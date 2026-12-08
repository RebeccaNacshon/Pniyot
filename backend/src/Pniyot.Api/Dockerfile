FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/Pniyot.Domain/Pniyot.Domain.csproj src/Pniyot.Domain/
COPY src/Pniyot.Application/Pniyot.Application.csproj src/Pniyot.Application/
COPY src/Pniyot.Infrastructure/Pniyot.Infrastructure.csproj src/Pniyot.Infrastructure/
COPY src/Pniyot.Api/Pniyot.Api.csproj src/Pniyot.Api/
RUN dotnet restore src/Pniyot.Api/Pniyot.Api.csproj

COPY src/ src/
RUN dotnet publish src/Pniyot.Api/Pniyot.Api.csproj -c Release --no-restore -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Pniyot.Api.dll"]

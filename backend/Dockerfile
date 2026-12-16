FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY Directory.Build.props Directory.Packages.props ./
COPY src/Agora.Api/Agora.Api.csproj src/Agora.Api/
RUN dotnet restore src/Agora.Api/Agora.Api.csproj

COPY src/Agora.Api/ src/Agora.Api/
RUN dotnet publish src/Agora.Api/Agora.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

COPY --from=build /app/publish ./
USER $APP_UID

ENTRYPOINT ["dotnet", "Agora.Api.dll"]

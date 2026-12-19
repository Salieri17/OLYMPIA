FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY Directory.Build.props Directory.Packages.props ./
COPY src/Agora.Api/Agora.Api.csproj src/Agora.Api/
COPY src/Modules/Ai/Agora.Modules.Ai/Agora.Modules.Ai.csproj src/Modules/Ai/Agora.Modules.Ai/
COPY src/Modules/Avatar/Agora.Modules.Avatar/Agora.Modules.Avatar.csproj src/Modules/Avatar/Agora.Modules.Avatar/
COPY src/Modules/Identity/Agora.Modules.Identity/Agora.Modules.Identity.csproj src/Modules/Identity/Agora.Modules.Identity/
COPY src/Modules/Knowledge/Agora.Modules.Knowledge/Agora.Modules.Knowledge.csproj src/Modules/Knowledge/Agora.Modules.Knowledge/
COPY src/Modules/Profiles/Agora.Modules.Profiles/Agora.Modules.Profiles.csproj src/Modules/Profiles/Agora.Modules.Profiles/
COPY src/Modules/Social/Agora.Modules.Social/Agora.Modules.Social.csproj src/Modules/Social/Agora.Modules.Social/
RUN dotnet restore src/Agora.Api/Agora.Api.csproj

COPY src/ src/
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

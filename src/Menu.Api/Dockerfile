FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY global.json Directory.Build.props ./
COPY src/Menu.Core/Menu.Core.csproj src/Menu.Core/
COPY src/Menu.Api/Menu.Api.csproj src/Menu.Api/
RUN dotnet restore src/Menu.Api/Menu.Api.csproj
COPY src/Menu.Core/ src/Menu.Core/
COPY src/Menu.Api/ src/Menu.Api/
RUN dotnet publish src/Menu.Api/Menu.Api.csproj -c Release -o /out --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled-extra
WORKDIR /app
COPY --from=build /out .
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "Menu.Api.dll"]

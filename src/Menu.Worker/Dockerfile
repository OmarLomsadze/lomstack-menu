FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY global.json Directory.Build.props ./
COPY src/Menu.Core/Menu.Core.csproj src/Menu.Core/
COPY src/Menu.Worker/Menu.Worker.csproj src/Menu.Worker/
RUN dotnet restore src/Menu.Worker/Menu.Worker.csproj -r linux-x64
COPY src/Menu.Core/ src/Menu.Core/
COPY src/Menu.Worker/ src/Menu.Worker/
RUN dotnet publish src/Menu.Worker/Menu.Worker.csproj -c Release -r linux-x64 --self-contained false -o /out --no-restore

FROM mcr.microsoft.com/dotnet/runtime:10.0-noble
RUN apt-get update \
    && apt-get install -y --no-install-recommends tesseract-ocr tesseract-ocr-eng tesseract-ocr-kat tesseract-ocr-rus libfontconfig1 \
    && rm -rf /var/lib/apt/lists/*
ENV HOME=/tmp OMP_THREAD_LIMIT=1
WORKDIR /app
COPY --from=build /out .
USER app
ENTRYPOINT ["dotnet", "Menu.Worker.dll"]

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY inventoryweb.csproj ./
RUN dotnet restore
COPY . .
RUN dotnet publish -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
RUN apt-get update
RUN apt-get install -y --no-install-recommends curl
RUN rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app/publish ./
RUN mkdir -p /app/runtime
ENV ASPNETCORE_URLS=http://+:8084
ENV RUNTIME_CONFIG_DIR=/app/runtime
EXPOSE 8084
ENTRYPOINT ["dotnet", "inventoryweb.dll"]

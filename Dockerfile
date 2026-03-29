FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["src/ServerPool.API/ServerPool.API.csproj", "src/ServerPool.API/"]
COPY ["src/ServerPool.Application/ServerPool.Application.csproj", "src/ServerPool.Application/"]
COPY ["src/ServerPool.Infrastructure/ServerPool.Infrastructure.csproj", "src/ServerPool.Infrastructure/"]
RUN dotnet restore "src/ServerPool.API/ServerPool.API.csproj"
COPY . .
RUN dotnet publish "src/ServerPool.API/ServerPool.API.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
COPY servers.json .
ENTRYPOINT ["dotnet", "ServerPool.API.dll"]

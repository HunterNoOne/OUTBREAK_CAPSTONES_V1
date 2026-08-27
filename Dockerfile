FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY . .

RUN dotnet restore "Outbreak.Api/Outbreak.Api.csproj"
RUN dotnet publish "Outbreak.Api/Outbreak.Api.csproj" \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

COPY --from=build /app/publish .
COPY --from=build /src/Outbreak.Api/firebase-service-account.json /app/firebase-service-account.json
ENV ASPNETCORE_URLS=http://0.0.0.0:10000
ENV DOTNET_USE_POLLING_FILE_WATCHER=1


ENTRYPOINT ["dotnet", "Outbreak.Api.dll"]
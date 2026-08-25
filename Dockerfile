# =========================
# Build stage
# =========================
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build

WORKDIR /src

COPY ["Outbreak.Api/Outbreak.Api.csproj", "Outbreak.Api/"]

RUN dotnet restore "Outbreak.Api/Outbreak.Api.csproj"

COPY . .

WORKDIR "/src/Outbreak.Api"

RUN dotnet publish "Outbreak.Api.csproj" \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false


# =========================
# Runtime stage
# =========================
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final

WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:10000

EXPOSE 10000

ENTRYPOINT ["dotnet", "Outbreak.Api.dll"]
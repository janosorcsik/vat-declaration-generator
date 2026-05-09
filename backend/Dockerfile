# Build stage
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY VatDeclaration.Api/VatDeclaration.Api.csproj VatDeclaration.Api/
RUN dotnet restore VatDeclaration.Api/VatDeclaration.Api.csproj

COPY VatDeclaration.Api/ VatDeclaration.Api/
RUN dotnet publish VatDeclaration.Api/VatDeclaration.Api.csproj \
    -c Release \
    -o /app/publish

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app

# Run as non-root user for security
RUN addgroup --system appgroup && adduser --system --ingroup appgroup appuser
USER appuser

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "VatDeclaration.Api.dll"]

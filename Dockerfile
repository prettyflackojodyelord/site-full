FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY Znanie/Znanie.csproj Znanie/
RUN dotnet restore Znanie/Znanie.csproj

COPY Znanie/ Znanie/
RUN dotnet publish Znanie/Znanie.csproj -c Release --no-restore -o /publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app

COPY --from=build /publish/ ./
RUN mkdir -p /app/storage && chown app:app /app/storage

ENV ASPNETCORE_HTTP_PORTS=8080 \
    HttpsRedirection__Enabled=false \
    Store__DatabasePath=/app/storage/znanie.db

USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "Znanie.dll"]

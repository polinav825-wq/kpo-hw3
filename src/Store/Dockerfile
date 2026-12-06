FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /source
COPY Directory.Build.props ./
COPY src/Shared/Shared.csproj src/Shared/
COPY src/Store/Store.csproj src/Store/
RUN dotnet restore src/Store/Store.csproj
COPY src/Shared/ src/Shared/
COPY src/Store/ src/Store/
RUN dotnet publish src/Store/Store.csproj -c Release --no-restore -o /app

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app ./
RUN mkdir /data && chown app:app /data
ENV DataRoot=/data
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "Store.dll"]

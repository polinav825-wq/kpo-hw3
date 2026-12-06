FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /source
COPY Directory.Build.props ./
COPY src/Shared/Shared.csproj src/Shared/
COPY src/Analyze/Analyze.csproj src/Analyze/
RUN dotnet restore src/Analyze/Analyze.csproj
COPY src/Shared/ src/Shared/
COPY src/Analyze/ src/Analyze/
RUN dotnet publish src/Analyze/Analyze.csproj -c Release --no-restore -o /app

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app ./
RUN mkdir /data && chown app:app /data
ENV DataRoot=/data
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "Analyze.dll"]

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY SquareBlog.Api/SquareBlog.Api.csproj SquareBlog.Api/
RUN dotnet restore SquareBlog.Api/SquareBlog.Api.csproj

COPY SquareBlog.Api/ SquareBlog.Api/
WORKDIR /src/SquareBlog.Api
RUN dotnet publish SquareBlog.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://0.0.0.0:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "SquareBlog.Api.dll"]

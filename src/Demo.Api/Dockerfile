FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Demo.Core/Demo.Core.csproj Demo.Core/
COPY Demo.Infrastructure/Demo.Infrastructure.csproj Demo.Infrastructure/
COPY Demo.Api/Demo.Api.csproj Demo.Api/
RUN dotnet restore Demo.Api/Demo.Api.csproj
COPY . .
RUN dotnet publish Demo.Api/Demo.Api.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --chown=1000:1000 --from=build /app ./
USER 1000
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "Demo.Api.dll"]
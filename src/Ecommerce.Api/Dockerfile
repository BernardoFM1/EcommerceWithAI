FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/Ecommerce.Api/Ecommerce.Api.csproj src/Ecommerce.Api/
RUN dotnet restore src/Ecommerce.Api/Ecommerce.Api.csproj
COPY src/Ecommerce.Api/ src/Ecommerce.Api/
RUN dotnet publish src/Ecommerce.Api/Ecommerce.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "Ecommerce.Api.dll"]

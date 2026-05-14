FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/backend/OpenVerify.Api/OpenVerify.Api.csproj", "src/backend/OpenVerify.Api/"]
RUN dotnet restore "src/backend/OpenVerify.Api/OpenVerify.Api.csproj"

COPY . .
RUN dotnet publish "src/backend/OpenVerify.Api/OpenVerify.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
COPY --from=build /app/publish .

EXPOSE 8080

ENTRYPOINT ["dotnet", "OpenVerify.Api.dll"]

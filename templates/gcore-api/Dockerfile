# 构建
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY Directory.Packages.props nuget.config ./
COPY src/DemoService.Domain/DemoService.Domain.csproj src/DemoService.Domain/
COPY src/DemoService.Application/DemoService.Application.csproj src/DemoService.Application/
COPY src/DemoService.WebApi/DemoService.WebApi.csproj src/DemoService.WebApi/
RUN dotnet restore src/DemoService.WebApi/DemoService.WebApi.csproj

COPY . .
RUN dotnet publish src/DemoService.WebApi/DemoService.WebApi.csproj -c Release -o /app/publish --no-restore

# 运行
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:19101
EXPOSE 19101
ENTRYPOINT ["dotnet", "DemoService.WebApi.dll"]
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["OrdersService.Models/OrdersService.Models.csproj", "OrdersService.Models/"]
COPY ["OrdersService.UseCases/OrdersService.UseCases.csproj", "OrdersService.UseCases/"]
COPY ["OrdersService.Infrastructure/OrdersService.Infrastructure.csproj", "OrdersService.Infrastructure/"]
COPY ["OrdersService.Presentation/OrdersService.Presentation.csproj", "OrdersService.Presentation/"]
COPY ["OrdersService.Host/OrdersService.Host.csproj", "OrdersService.Host/"]

RUN dotnet restore "OrdersService.Host/OrdersService.Host.csproj"

COPY . .

WORKDIR "/src/OrdersService.Host"

RUN dotnet publish -c Release -o /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS publish
WORKDIR /app
COPY --from=build /out .
ENTRYPOINT ["dotnet", "OrdersService.Host.dll"]
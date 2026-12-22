FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["PaymentsService.Models/PaymentsService.Models.csproj", "PaymentsService.Models/"]
COPY ["PaymentsService.UseCases/PaymentsService.UseCases.csproj", "PaymentsService.UseCases/"]
COPY ["PaymentsService.Infrastructure/PaymentsService.Infrastructure.csproj", "PaymentsService.Infrastructure/"]
COPY ["PaymentsService.Presentation/PaymentsService.Presentation.csproj", "PaymentsService.Presentation/"]
COPY ["PaymentsService.Host/PaymentsService.Host.csproj", "PaymentsService.Host/"]

RUN dotnet restore "PaymentsService.Host/PaymentsService.Host.csproj"

COPY . .

WORKDIR "/src/PaymentsService.Host"

RUN dotnet publish -c Release -o /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS publish
WORKDIR /app
COPY --from=build /out .
ENTRYPOINT ["dotnet", "PaymentsService.Host.dll"]
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY GozonSolution.sln ./
COPY shared/Shared.Contracts/Shared.Contracts.csproj shared/Shared.Contracts/
COPY orders/OrdersService/OrdersService.csproj orders/OrdersService/

RUN dotnet restore orders/OrdersService/OrdersService.csproj

COPY shared/ shared/
COPY orders/OrdersService/ orders/OrdersService/

RUN dotnet publish orders/OrdersService/OrdersService.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .
ENTRYPOINT ["dotnet", "OrdersService.dll"]

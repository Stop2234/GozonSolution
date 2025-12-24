FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY GozonSolution.sln ./
COPY shared/Shared.Contracts/Shared.Contracts.csproj shared/Shared.Contracts/
COPY payments/PaymentsService/PaymentsService.csproj payments/PaymentsService/

RUN dotnet restore payments/PaymentsService/PaymentsService.csproj

COPY shared/ shared/
COPY payments/PaymentsService/ payments/PaymentsService/

RUN dotnet publish payments/PaymentsService/PaymentsService.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .
ENTRYPOINT ["dotnet", "PaymentsService.dll"]

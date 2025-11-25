# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0-preview AS build
WORKDIR /src

# Copy project files
COPY ["DistributedEventDrivenSample.PaymentService.API/DistributedEventDrivenSample.PaymentService.API.csproj", "DistributedEventDrivenSample.PaymentService.API/"]
COPY ["DistributedEventDrivenSample.PaymentService.Application/DistributedEventDrivenSample.PaymentService.Application.csproj", "DistributedEventDrivenSample.PaymentService.Application/"]
COPY ["DistributedEventDrivenSample.PaymentService.Domain/DistributedEventDrivenSample.PaymentService.Domain.csproj", "DistributedEventDrivenSample.PaymentService.Domain/"]
COPY ["DistributedEventDrivenSample.PaymentService.Infrastructure/DistributedEventDrivenSample.PaymentService.Infrastructure.csproj", "DistributedEventDrivenSample.PaymentService.Infrastructure/"]
COPY ["DistributedEventDrivenSample.SharedKernel/DistributedEventDrivenSample.SharedKernel.csproj", "DistributedEventDrivenSample.SharedKernel/"]
COPY ["DistributedEventDrivenSample.Messaging/DistributedEventDrivenSample.Messaging.csproj", "DistributedEventDrivenSample.Messaging/"]
COPY ["DistributedEventDrivenSample.ServiceDefaults/DistributedEventDrivenSample.ServiceDefaults.csproj", "DistributedEventDrivenSample.ServiceDefaults/"]

# Restore dependencies
RUN dotnet restore "DistributedEventDrivenSample.PaymentService.API/DistributedEventDrivenSample.PaymentService.API.csproj"

# Copy all source code
COPY . .

# Build
WORKDIR "/src/DistributedEventDrivenSample.PaymentService.API"
RUN dotnet build "DistributedEventDrivenSample.PaymentService.API.csproj" -c Release -o /app/build

# Publish stage
FROM build AS publish
RUN dotnet publish "DistributedEventDrivenSample.PaymentService.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0-preview AS final
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "DistributedEventDrivenSample.PaymentService.API.dll"]

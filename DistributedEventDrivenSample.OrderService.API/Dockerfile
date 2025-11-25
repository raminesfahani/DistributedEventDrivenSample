# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0-preview AS build
WORKDIR /src

# Copy project files
COPY ["DistributedEventDrivenSample.OrderService.API/DistributedEventDrivenSample.OrderService.API.csproj", "DistributedEventDrivenSample.OrderService.API/"]
COPY ["DistributedEventDrivenSample.OrderService.Application/DistributedEventDrivenSample.OrderService.Application.csproj", "DistributedEventDrivenSample.OrderService.Application/"]
COPY ["DistributedEventDrivenSample.OrderService.Domain/DistributedEventDrivenSample.OrderService.Domain.csproj", "DistributedEventDrivenSample.OrderService.Domain/"]
COPY ["DistributedEventDrivenSample.OrderService.Infrastructure/DistributedEventDrivenSample.OrderService.Infrastructure.csproj", "DistributedEventDrivenSample.OrderService.Infrastructure/"]
COPY ["DistributedEventDrivenSample.SharedKernel/DistributedEventDrivenSample.SharedKernel.csproj", "DistributedEventDrivenSample.SharedKernel/"]
COPY ["DistributedEventDrivenSample.Messaging/DistributedEventDrivenSample.Messaging.csproj", "DistributedEventDrivenSample.Messaging/"]
COPY ["DistributedEventDrivenSample.ServiceDefaults/DistributedEventDrivenSample.ServiceDefaults.csproj", "DistributedEventDrivenSample.ServiceDefaults/"]

# Restore dependencies
RUN dotnet restore "DistributedEventDrivenSample.OrderService.API/DistributedEventDrivenSample.OrderService.API.csproj"

# Copy all source code
COPY . .

# Build
WORKDIR "/src/DistributedEventDrivenSample.OrderService.API"
RUN dotnet build "DistributedEventDrivenSample.OrderService.API.csproj" -c Release -o /app/build

# Publish stage
FROM build AS publish
RUN dotnet publish "DistributedEventDrivenSample.OrderService.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0-preview AS final
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "DistributedEventDrivenSample.OrderService.API.dll"]

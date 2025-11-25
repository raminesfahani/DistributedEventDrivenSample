# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0-preview AS build
WORKDIR /src

# Copy project files
COPY ["DistributedEventDrivenSample.Web/DistributedEventDrivenSample.Web.csproj", "DistributedEventDrivenSample.Web/"]
COPY ["DistributedEventDrivenSample.ServiceDefaults/DistributedEventDrivenSample.ServiceDefaults.csproj", "DistributedEventDrivenSample.ServiceDefaults/"]

# Restore dependencies
RUN dotnet restore "DistributedEventDrivenSample.Web/DistributedEventDrivenSample.Web.csproj"

# Copy all source code
COPY . .

# Build
WORKDIR "/src/DistributedEventDrivenSample.Web"
RUN dotnet build "DistributedEventDrivenSample.Web.csproj" -c Release -o /app/build

# Publish stage
FROM build AS publish
RUN dotnet publish "DistributedEventDrivenSample.Web.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0-preview AS final
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "DistributedEventDrivenSample.Web.dll"]

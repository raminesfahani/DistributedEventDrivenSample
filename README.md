# 🚀 Distributed Event-Driven Sample

[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?style=flat&logo=dotnet)](https://dotnet.microsoft.com/)
[![Blazor](https://img.shields.io/badge/Blazor-Server-512BD4?style=flat&logo=blazor)](https://dotnet.microsoft.com/apps/aspnet/web-apps/blazor)
[![Apache Kafka](https://img.shields.io/badge/Apache-Kafka-231F20?style=flat&logo=apache-kafka)](https://kafka.apache.org/)
[![.NET Aspire](https://img.shields.io/badge/.NET-Aspire-512BD4?style=flat)](https://learn.microsoft.com/dotnet/aspire/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)

A modern, production-ready **event-driven microservices** architecture built with **.NET 10**, **Apache Kafka**, **.NET Aspire**, and **Blazor**. This project demonstrates real-time order processing with distributed patterns, CQRS, domain-driven design, and live UI updates via SignalR.

## 📋 Table of Contents

- [Features](#-features)
- [Architecture](#-architecture)
- [Technology Stack](#-technology-stack)
- [Getting Started](#-getting-started)
- [Project Structure](#-project-structure)
- [API Documentation](#-api-documentation)
- [Configuration](#-configuration)
- [Development](#-development)
- [Testing](#-testing)
- [Deployment](#-deployment)
- [Contributing](#-contributing)
- [License](#-license)

## ✨ Features

### 🎯 Core Features
- **Event-Driven Architecture**: Fully decoupled microservices communicating via Apache Kafka
- **Real-Time Updates**: Live order status updates using SignalR WebSockets
- **CQRS Pattern**: Command Query Responsibility Segregation for optimal performance
- **Domain-Driven Design**: Clean architecture with rich domain models
- **Distributed Transactions**: Event sourcing for reliable cross-service operations
- **Caching Strategy**: Redis-based distributed caching with output caching

### 🎨 Modern UI
- **Blazor Server**: Interactive web UI with real-time updates
- **Responsive Design**: Mobile-first Bootstrap 5 design
- **Modern Styling**: Beautiful gradients, animations, and icons
- **Real-Time Dashboard**: Live order tracking and statistics

### 🔧 Developer Experience
- **.NET Aspire**: Simplified orchestration and service discovery
- **OpenAPI/Swagger**: Interactive API documentation
- **Health Checks**: Comprehensive service health monitoring
- **Structured Logging**: Detailed logging with correlation IDs
- **Hot Reload**: Fast development iteration

## 🏗️ Architecture

This project implements a **microservices architecture** with the following components:

```
┌─────────────────────────────────────────────────────────────┐
│                     Blazor Web UI                           │
│              (Real-time SignalR Updates)                    │
└──────────────────┬──────────────────────────────────────────┘
                   │
    ┌──────────────┼──────────────┐
    │              │              │
    ▼              ▼              ▼
┌─────────┐  ┌─────────┐  ┌─────────────┐
│ Order   │  │ Payment │  │   Aspire    │
│ Service │  │ Service │  │  AppHost    │
└────┬────┘  └────┬────┘  └─────────────┘
     │            │
     └────────┬───┘
              │
         ┌────▼─────┐
         │  Apache  │
         │  Kafka   │
         └──────────┘
              │
         ┌────▼─────┐
         │  Redis   │
         │  Cache   │
         └──────────┘
```

### Service Responsibilities

#### **Order Service**
- Order creation and lifecycle management
- Order status tracking (Pending → Processing → Completed/Cancelled)
- Event publishing for order state changes
- RESTful API for order operations

#### **Payment Service**
- Payment processing simulation
- Payment status tracking (Pending → Processing → Completed/Failed)
- Event publishing for payment state changes
- Automatic refund handling for cancelled orders

#### **Web UI (Blazor)**
- User interface for order management
- Real-time order tracking via SignalR
- Modern, responsive design
- Statistics dashboard

#### **Aspire AppHost**
- Service orchestration
- Service discovery
- Development environment setup
- Resource management (Kafka, Redis)

### Event Flow

```
1. User creates order → Order Service
2. Order Service publishes OrderCreated event → Kafka
3. Payment Service consumes event → Processes payment
4. Payment Service publishes PaymentCompleted event → Kafka
5. Order Service consumes event → Updates order status
6. SignalR notifies Web UI → Real-time update displayed
```

## 🛠️ Technology Stack

### Backend
- **.NET 10**: Latest .NET framework
- **C# 13**: Modern language features
- **ASP.NET Core**: Web API framework
- **Entity Framework Core**: ORM (In-memory for demo)
- **Apache Kafka**: Message broker
- **Redis**: Distributed caching

### Frontend
- **Blazor Server**: Interactive web framework
- **SignalR**: Real-time communication
- **Bootstrap 5**: UI framework
- **Bootstrap Icons**: Icon library

### Infrastructure
- **.NET Aspire**: Cloud-native orchestration
- **Docker**: Containerization (for Kafka & Redis)
- **OpenAPI**: API documentation

### Patterns & Practices
- **Clean Architecture**: Separation of concerns
- **Domain-Driven Design**: Rich domain models
- **CQRS**: Command Query Responsibility Segregation
- **Event Sourcing**: Event-driven state management
- **Repository Pattern**: Data access abstraction
- **Dependency Injection**: IoC container

## 🚀 Getting Started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) or later
- [Docker Desktop](https://www.docker.com/products/docker-desktop) (for Kafka and Redis)
- [Visual Studio 2025](https://visualstudio.microsoft.com/) or [Visual Studio Code](https://code.visualstudio.com/)
- [Git](https://git-scm.com/)

### Installation

1. **Clone the repository**
   ```bash
   git clone https://github.com/yourusername/DistributedEventDrivenSample.git
   cd DistributedEventDrivenSample
   ```

2. **Restore dependencies**
   ```bash
   dotnet restore
   ```

3. **Run with .NET Aspire**
   ```bash
   cd DistributedEventDrivenSample.AppHost
   dotnet run
   ```

   This will automatically:
   - Start Kafka and Redis via Docker
   - Launch Order Service
   - Launch Payment Service
   - Launch Web UI
   - Open the Aspire Dashboard

4. **Access the applications**
   - **Web UI**: https://localhost:7001
   - **Aspire Dashboard**: https://localhost:17001
   - **Order Service API**: https://localhost:5001/swagger
   - **Payment Service API**: https://localhost:5002/swagger

### Quick Start (Alternative - Manual)

If you prefer to run services individually:

```bash
# Terminal 1: Start Order Service
cd DistributedEventDrivenSample.OrderService.API
dotnet run

# Terminal 2: Start Payment Service
cd DistributedEventDrivenSample.PaymentService.API
dotnet run

# Terminal 3: Start Web UI
cd DistributedEventDrivenSample.Web
dotnet run
```

**Note**: Ensure Kafka and Redis are running locally or update connection strings in `appsettings.json`.

## 📁 Project Structure

```
DistributedEventDrivenSample/
├── 📂 DistributedEventDrivenSample.AppHost/          # Aspire orchestration
├── 📂 DistributedEventDrivenSample.ServiceDefaults/  # Shared service configuration
├── 📂 DistributedEventDrivenSample.SharedKernel/     # Shared domain primitives
├── 📂 DistributedEventDrivenSample.Messaging/        # Kafka messaging abstractions
│
├── 📂 DistributedEventDrivenSample.OrderService.Domain/        # Order domain models
├── 📂 DistributedEventDrivenSample.OrderService.Application/   # Order business logic
├── 📂 DistributedEventDrivenSample.OrderService.Infrastructure/# Order data & messaging
├── 📂 DistributedEventDrivenSample.OrderService.API/           # Order REST API
│
├── 📂 DistributedEventDrivenSample.PaymentService.Domain/      # Payment domain models
├── 📂 DistributedEventDrivenSample.PaymentService.Application/ # Payment business logic
├── 📂 DistributedEventDrivenSample.PaymentService.Infrastructure/ # Payment data & messaging
├── 📂 DistributedEventDrivenSample.PaymentService.API/         # Payment REST API
│
├── 📂 DistributedEventDrivenSample.Web/              # Blazor web UI
│
├── 📂 docs/                                          # Documentation
├── 📄 README.md                                      # This file
├── 📄 LICENSE                                        # MIT License
└── 📄 .gitignore                                     # Git ignore rules
```

### Layer Responsibilities

- **Domain**: Core business logic, entities, and domain events
- **Application**: Use cases, command/query handlers, application services
- **Infrastructure**: Data access, external service integration, messaging
- **API**: REST endpoints, controllers, API models
- **Web**: Blazor components, pages, and UI services

## 📚 API Documentation

### Order Service API

#### Create Order
```http
POST /api/orders
Content-Type: application/json

{
  "customerId": "customer-123",
  "items": [
    {
      "productId": "prod-001",
      "productName": "MacBook Pro",
      "quantity": 1,
      "unitPrice": 2499.00
    }
  ]
}
```

#### Get All Orders
```http
GET /api/orders
```

#### Get Order by ID
```http
GET /api/orders/{orderId}
```

#### Cancel Order
```http
POST /api/orders/{orderId}/cancel
```

### Payment Service API

#### Get Payment by Order ID
```http
GET /api/payments/order/{orderId}
```

#### Get Payment by ID
```http
GET /api/payments/{paymentId}
```

For interactive API documentation, visit:
- Order Service: `https://localhost:5001/swagger`
- Payment Service: `https://localhost:5002/swagger`

## ⚙️ Configuration

### appsettings.json

```json
{
  "Kafka": {
    "BootstrapServers": "localhost:9092",
    "GroupId": "order-service-group"
  },
  "Redis": {
    "ConnectionString": "localhost:6379"
  },
  "ServiceUrls": {
    "OrderService": "https://localhost:5001",
    "PaymentService": "https://localhost:5002"
  }
}
```

### Environment Variables

```bash
# Kafka Configuration
KAFKA_BOOTSTRAP_SERVERS=localhost:9092

# Redis Configuration
REDIS_CONNECTION_STRING=localhost:6379

# Service URLs
ORDER_SERVICE_URL=https://localhost:5001
PAYMENT_SERVICE_URL=https://localhost:5002
```

## 👨‍💻 Development

### Running Tests

```bash
# Run all tests
dotnet test

# Run with coverage
dotnet test /p:CollectCoverage=true /p:CoverageReportFormat=opencover
```

### Code Style

This project follows standard .NET coding conventions:
- Use C# 13 features where appropriate
- Follow SOLID principles
- Write clean, self-documenting code
- Add XML comments for public APIs

### Building for Production

```bash
# Build all projects
dotnet build -c Release

# Publish Order Service
dotnet publish DistributedEventDrivenSample.OrderService.API -c Release -o ./publish/order-service

# Publish Payment Service
dotnet publish DistributedEventDrivenSample.PaymentService.API -c Release -o ./publish/payment-service

# Publish Web UI
dotnet publish DistributedEventDrivenSample.Web -c Release -o ./publish/web
```

## 🧪 Testing

### Unit Tests
```bash
dotnet test --filter Category=Unit
```

### Integration Tests
```bash
dotnet test --filter Category=Integration
```

### Load Testing
Use tools like [k6](https://k6.io/) or [Apache JMeter](https://jmeter.apache.org/) for load testing.

## 🚢 Deployment

### Docker Deployment

Build Docker images:

```bash
docker build -t order-service -f DistributedEventDrivenSample.OrderService.API/Dockerfile .
docker build -t payment-service -f DistributedEventDrivenSample.PaymentService.API/Dockerfile .
docker build -t web-ui -f DistributedEventDrivenSample.Web/Dockerfile .
```

### Kubernetes Deployment

See [docs/kubernetes.md](./docs/kubernetes.md) for Kubernetes deployment instructions.

### Azure Deployment

See [docs/azure-deployment.md](./docs/azure-deployment.md) for Azure deployment guide.

## 🤝 Contributing

Contributions are welcome! Please follow these steps:

1. Fork the repository
2. Create a feature branch (`git checkout -b feature/amazing-feature`)
3. Commit your changes (`git commit -m 'Add some amazing feature'`)
4. Push to the branch (`git push origin feature/amazing-feature`)
5. Open a Pull Request

Please read [CONTRIBUTING.md](./CONTRIBUTING.md) for details on our code of conduct and development process.

## 📝 License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

## 🙏 Acknowledgments

- [.NET Team](https://github.com/dotnet) for the amazing framework
- [Apache Kafka](https://kafka.apache.org/) for the robust messaging platform
- [Bootstrap](https://getbootstrap.com/) for the UI framework
- [Bootstrap Icons](https://icons.getbootstrap.com/) for the beautiful icons

## 📧 Contact

- **Project Link**: [https://github.com/yourusername/DistributedEventDrivenSample](https://github.com/yourusername/DistributedEventDrivenSample)
- **Issues**: [https://github.com/yourusername/DistributedEventDrivenSample/issues](https://github.com/yourusername/DistributedEventDrivenSample/issues)

## 🗺️ Roadmap

- [ ] Add authentication and authorization
- [ ] Implement distributed tracing (OpenTelemetry)
- [ ] Add database persistence (PostgreSQL/SQL Server)
- [ ] Implement saga pattern for complex workflows
- [ ] Add API Gateway (Ocelot/YARP)
- [ ] Implement rate limiting and throttling
- [ ] Add comprehensive logging with Serilog
- [ ] Implement circuit breaker pattern (Polly)
- [ ] Add monitoring dashboard (Grafana)
- [ ] Implement blue-green deployment

---

**Made by Ramin Esfahani using .NET 10, Apache Kafka, and .NET Aspire**

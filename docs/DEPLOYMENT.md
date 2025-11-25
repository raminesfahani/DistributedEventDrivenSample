# Deployment Guide

This guide provides instructions for deploying the Distributed Event-Driven Sample to various environments.

## Table of Contents

- [Prerequisites](#prerequisites)
- [Local Deployment](#local-deployment)
- [Docker Deployment](#docker-deployment)
- [Kubernetes Deployment](#kubernetes-deployment)
- [Azure Deployment](#azure-deployment)
- [AWS Deployment](#aws-deployment)
- [Production Checklist](#production-checklist)

## Prerequisites

### Required Tools
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Docker Desktop](https://www.docker.com/products/docker-desktop)
- [kubectl](https://kubernetes.io/docs/tasks/tools/) (for Kubernetes)
- [Azure CLI](https://docs.microsoft.com/cli/azure/install-azure-cli) (for Azure)
- [AWS CLI](https://aws.amazon.com/cli/) (for AWS)

### Infrastructure Requirements
- **Kafka**: Message broker (v3.0+)
- **Redis**: Cache server (v7.0+)
- **Database**: SQL Server, PostgreSQL, or similar (for production)

## Local Deployment

### Using .NET Aspire (Recommended)

1. **Start the Aspire AppHost**
   ```bash
   cd DistributedEventDrivenSample.AppHost
   dotnet run
   ```

   This automatically:
   - Starts Kafka and Redis containers
   - Launches all microservices
   - Opens the Aspire Dashboard
   - Sets up service discovery

2. **Access the applications**
   - Web UI: https://localhost:7001
   - Aspire Dashboard: https://localhost:17001
   - Order Service: https://localhost:5001
   - Payment Service: https://localhost:5002

### Manual Local Deployment

1. **Start Infrastructure**
   ```bash
   # Start Kafka
   docker run -d --name kafka \
     -p 9092:9092 \
     -e KAFKA_ADVERTISED_LISTENERS=PLAINTEXT://localhost:9092 \
     confluentinc/cp-kafka:latest

   # Start Redis
   docker run -d --name redis \
     -p 6379:6379 \
     redis:alpine
   ```

2. **Configure Services**
   
   Update `appsettings.json` in each service:
   ```json
   {
     "Kafka": {
       "BootstrapServers": "localhost:9092"
     },
     "Redis": {
       "ConnectionString": "localhost:6379"
     }
   }
   ```

3. **Run Services**
   ```bash
   # Terminal 1: Order Service
   cd DistributedEventDrivenSample.OrderService.API
   dotnet run --urls "https://localhost:5001"

   # Terminal 2: Payment Service
   cd DistributedEventDrivenSample.PaymentService.API
   dotnet run --urls "https://localhost:5002"

   # Terminal 3: Web UI
   cd DistributedEventDrivenSample.Web
   dotnet run --urls "https://localhost:7001"
   ```

## Docker Deployment

### Build Docker Images

1. **Create Dockerfiles** (if not exists)

   **OrderService.API/Dockerfile:**
   ```dockerfile
   FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
   WORKDIR /app
   EXPOSE 80
   EXPOSE 443

   FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
   WORKDIR /src
   COPY ["DistributedEventDrivenSample.OrderService.API/", "DistributedEventDrivenSample.OrderService.API/"]
   COPY ["DistributedEventDrivenSample.OrderService.Application/", "DistributedEventDrivenSample.OrderService.Application/"]
   COPY ["DistributedEventDrivenSample.OrderService.Domain/", "DistributedEventDrivenSample.OrderService.Domain/"]
   COPY ["DistributedEventDrivenSample.OrderService.Infrastructure/", "DistributedEventDrivenSample.OrderService.Infrastructure/"]
   COPY ["DistributedEventDrivenSample.ServiceDefaults/", "DistributedEventDrivenSample.ServiceDefaults/"]
   COPY ["DistributedEventDrivenSample.SharedKernel/", "DistributedEventDrivenSample.SharedKernel/"]
   COPY ["DistributedEventDrivenSample.Messaging/", "DistributedEventDrivenSample.Messaging/"]
   
   RUN dotnet restore "DistributedEventDrivenSample.OrderService.API/DistributedEventDrivenSample.OrderService.API.csproj"
   COPY . .
   WORKDIR "/src/DistributedEventDrivenSample.OrderService.API"
   RUN dotnet build "DistributedEventDrivenSample.OrderService.API.csproj" -c Release -o /app/build

   FROM build AS publish
   RUN dotnet publish "DistributedEventDrivenSample.OrderService.API.csproj" -c Release -o /app/publish

   FROM base AS final
   WORKDIR /app
   COPY --from=publish /app/publish .
   ENTRYPOINT ["dotnet", "DistributedEventDrivenSample.OrderService.API.dll"]
   ```

2. **Build Images**
   ```bash
   # Build Order Service
   docker build -t order-service:latest \
     -f DistributedEventDrivenSample.OrderService.API/Dockerfile .

   # Build Payment Service
   docker build -t payment-service:latest \
     -f DistributedEventDrivenSample.PaymentService.API/Dockerfile .

   # Build Web UI
   docker build -t web-ui:latest \
     -f DistributedEventDrivenSample.Web/Dockerfile .
   ```

### Docker Compose

**docker-compose.yml:**
```yaml
version: '3.8'

services:
  # Infrastructure
  zookeeper:
    image: confluentinc/cp-zookeeper:latest
    environment:
      ZOOKEEPER_CLIENT_PORT: 2181
      ZOOKEEPER_TICK_TIME: 2000
    ports:
      - "2181:2181"

  kafka:
    image: confluentinc/cp-kafka:latest
    depends_on:
      - zookeeper
    ports:
      - "9092:9092"
    environment:
      KAFKA_BROKER_ID: 1
      KAFKA_ZOOKEEPER_CONNECT: zookeeper:2181
      KAFKA_ADVERTISED_LISTENERS: PLAINTEXT://kafka:9092
      KAFKA_OFFSETS_TOPIC_REPLICATION_FACTOR: 1

  redis:
    image: redis:alpine
    ports:
      - "6379:6379"

  # Application Services
  order-service:
    image: order-service:latest
    depends_on:
      - kafka
      - redis
    ports:
      - "5001:80"
    environment:
      - ASPNETCORE_ENVIRONMENT=Production
      - Kafka__BootstrapServers=kafka:9092
      - Redis__ConnectionString=redis:6379
      - ServiceUrls__PaymentService=http://payment-service:80

  payment-service:
    image: payment-service:latest
    depends_on:
      - kafka
      - redis
    ports:
      - "5002:80"
    environment:
      - ASPNETCORE_ENVIRONMENT=Production
      - Kafka__BootstrapServers=kafka:9092
      - Redis__ConnectionString=redis:6379
      - ServiceUrls__OrderService=http://order-service:80

  web:
    image: web-ui:latest
    depends_on:
      - order-service
      - payment-service
    ports:
      - "7001:80"
    environment:
      - ASPNETCORE_ENVIRONMENT=Production
      - ServiceUrls__OrderService=http://order-service:80
      - ServiceUrls__PaymentService=http://payment-service:80
      - Redis__ConnectionString=redis:6379
```

**Run with Docker Compose:**
```bash
docker-compose up -d
```

## Kubernetes Deployment

### Prerequisites
- Kubernetes cluster (minikube, AKS, EKS, GKE)
- kubectl configured
- Container registry (Docker Hub, ACR, ECR)

### Push Images to Registry

```bash
# Tag images
docker tag order-service:latest your-registry/order-service:v1.0.0
docker tag payment-service:latest your-registry/payment-service:v1.0.0
docker tag web-ui:latest your-registry/web-ui:v1.0.0

# Push images
docker push your-registry/order-service:v1.0.0
docker push your-registry/payment-service:v1.0.0
docker push your-registry/web-ui:v1.0.0
```

### Kubernetes Manifests

**k8s/namespace.yaml:**
```yaml
apiVersion: v1
kind: Namespace
metadata:
  name: event-driven-sample
```

**k8s/kafka-deployment.yaml:**
```yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: kafka
  namespace: event-driven-sample
spec:
  replicas: 1
  selector:
    matchLabels:
      app: kafka
  template:
    metadata:
      labels:
        app: kafka
    spec:
      containers:
      - name: kafka
        image: confluentinc/cp-kafka:latest
        ports:
        - containerPort: 9092
        env:
        - name: KAFKA_BROKER_ID
          value: "1"
        - name: KAFKA_ZOOKEEPER_CONNECT
          value: "zookeeper:2181"
        - name: KAFKA_ADVERTISED_LISTENERS
          value: "PLAINTEXT://kafka:9092"
---
apiVersion: v1
kind: Service
metadata:
  name: kafka
  namespace: event-driven-sample
spec:
  ports:
  - port: 9092
  selector:
    app: kafka
```

**k8s/redis-deployment.yaml:**
```yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: redis
  namespace: event-driven-sample
spec:
  replicas: 1
  selector:
    matchLabels:
      app: redis
  template:
    metadata:
      labels:
        app: redis
    spec:
      containers:
      - name: redis
        image: redis:alpine
        ports:
        - containerPort: 6379
---
apiVersion: v1
kind: Service
metadata:
  name: redis
  namespace: event-driven-sample
spec:
  ports:
  - port: 6379
  selector:
    app: redis
```

**k8s/order-service-deployment.yaml:**
```yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: order-service
  namespace: event-driven-sample
spec:
  replicas: 3
  selector:
    matchLabels:
      app: order-service
  template:
    metadata:
      labels:
        app: order-service
    spec:
      containers:
      - name: order-service
        image: your-registry/order-service:v1.0.0
        ports:
        - containerPort: 80
        env:
        - name: ASPNETCORE_ENVIRONMENT
          value: "Production"
        - name: Kafka__BootstrapServers
          value: "kafka:9092"
        - name: Redis__ConnectionString
          value: "redis:6379"
        resources:
          requests:
            memory: "256Mi"
            cpu: "250m"
          limits:
            memory: "512Mi"
            cpu: "500m"
        livenessProbe:
          httpGet:
            path: /health
            port: 80
          initialDelaySeconds: 30
          periodSeconds: 10
        readinessProbe:
          httpGet:
            path: /health
            port: 80
          initialDelaySeconds: 10
          periodSeconds: 5
---
apiVersion: v1
kind: Service
metadata:
  name: order-service
  namespace: event-driven-sample
spec:
  type: ClusterIP
  ports:
  - port: 80
    targetPort: 80
  selector:
    app: order-service
```

**k8s/web-ingress.yaml:**
```yaml
apiVersion: networking.k8s.io/v1
kind: Ingress
metadata:
  name: web-ingress
  namespace: event-driven-sample
  annotations:
    nginx.ingress.kubernetes.io/rewrite-target: /
spec:
  rules:
  - host: event-driven.example.com
    http:
      paths:
      - path: /
        pathType: Prefix
        backend:
          service:
            name: web
            port:
              number: 80
```

### Deploy to Kubernetes

```bash
# Create namespace
kubectl apply -f k8s/namespace.yaml

# Deploy infrastructure
kubectl apply -f k8s/kafka-deployment.yaml
kubectl apply -f k8s/redis-deployment.yaml

# Deploy application services
kubectl apply -f k8s/order-service-deployment.yaml
kubectl apply -f k8s/payment-service-deployment.yaml
kubectl apply -f k8s/web-deployment.yaml

# Configure ingress
kubectl apply -f k8s/web-ingress.yaml

# Check status
kubectl get pods -n event-driven-sample
kubectl get services -n event-driven-sample
```

## Azure Deployment

### Azure Container Apps

1. **Create Resource Group**
   ```bash
   az group create \
     --name event-driven-rg \
     --location eastus
   ```

2. **Create Container Apps Environment**
   ```bash
   az containerapp env create \
     --name event-driven-env \
     --resource-group event-driven-rg \
     --location eastus
   ```

3. **Deploy Order Service**
   ```bash
   az containerapp create \
     --name order-service \
     --resource-group event-driven-rg \
     --environment event-driven-env \
     --image your-acr.azurecr.io/order-service:v1.0.0 \
     --target-port 80 \
     --ingress external \
     --min-replicas 1 \
     --max-replicas 5 \
     --cpu 0.5 \
     --memory 1.0Gi
   ```

4. **Configure Scaling Rules**
   ```bash
   az containerapp update \
     --name order-service \
     --resource-group event-driven-rg \
     --scale-rule-name http-scaling \
     --scale-rule-type http \
     --scale-rule-http-concurrency 100
   ```

### Azure Kubernetes Service (AKS)

1. **Create AKS Cluster**
   ```bash
   az aks create \
     --resource-group event-driven-rg \
     --name event-driven-aks \
     --node-count 3 \
     --enable-managed-identity \
     --generate-ssh-keys
   ```

2. **Get Credentials**
   ```bash
   az aks get-credentials \
     --resource-group event-driven-rg \
     --name event-driven-aks
   ```

3. **Deploy using kubectl**
   ```bash
   kubectl apply -f k8s/
   ```

## AWS Deployment

### Amazon ECS (Fargate)

1. **Create ECS Cluster**
   ```bash
   aws ecs create-cluster --cluster-name event-driven-cluster
   ```

2. **Create Task Definition**
   ```json
   {
     "family": "order-service",
     "networkMode": "awsvpc",
     "requiresCompatibilities": ["FARGATE"],
     "cpu": "512",
     "memory": "1024",
     "containerDefinitions": [
       {
         "name": "order-service",
         "image": "your-ecr-repo/order-service:v1.0.0",
         "portMappings": [
           {
             "containerPort": 80,
             "protocol": "tcp"
           }
         ],
         "environment": [
           {
             "name": "ASPNETCORE_ENVIRONMENT",
             "value": "Production"
           }
         ]
       }
     ]
   }
   ```

3. **Create Service**
   ```bash
   aws ecs create-service \
     --cluster event-driven-cluster \
     --service-name order-service \
     --task-definition order-service:1 \
     --desired-count 3 \
     --launch-type FARGATE \
     --network-configuration "awsvpcConfiguration={subnets=[subnet-xxx],securityGroups=[sg-xxx]}"
   ```

### Amazon EKS

1. **Create EKS Cluster**
   ```bash
   eksctl create cluster \
     --name event-driven-cluster \
     --region us-east-1 \
     --nodegroup-name standard-workers \
     --node-type t3.medium \
     --nodes 3
   ```

2. **Deploy using kubectl**
   ```bash
   kubectl apply -f k8s/
   ```

## Production Checklist

### Security
- [ ] Enable HTTPS/TLS
- [ ] Configure authentication and authorization
- [ ] Secure secrets management (Azure Key Vault, AWS Secrets Manager)
- [ ] Enable CORS policies
- [ ] Implement rate limiting
- [ ] Set up API Gateway
- [ ] Enable security headers

### Reliability
- [ ] Configure health checks
- [ ] Set up circuit breakers (Polly)
- [ ] Implement retry policies
- [ ] Configure timeouts
- [ ] Set up dead letter queues
- [ ] Enable request/response logging

### Performance
- [ ] Configure connection pooling
- [ ] Enable distributed caching
- [ ] Optimize database queries
- [ ] Enable compression
- [ ] Configure CDN for static assets
- [ ] Set up auto-scaling rules

### Monitoring
- [ ] Configure Application Insights / CloudWatch
- [ ] Set up distributed tracing (OpenTelemetry)
- [ ] Create dashboards
- [ ] Configure alerts
- [ ] Enable structured logging
- [ ] Set up log aggregation

### High Availability
- [ ] Deploy across multiple availability zones
- [ ] Configure load balancers
- [ ] Set up database replication
- [ ] Enable automatic failover
- [ ] Configure backup and restore

### Disaster Recovery
- [ ] Define RPO and RTO
- [ ] Set up backup strategy
- [ ] Test restore procedures
- [ ] Document runbooks
- [ ] Configure geo-replication

---

For more information, see:
- [Architecture Documentation](./ARCHITECTURE.md)
- [API Documentation](./API.md)
- [Monitoring Guide](./MONITORING.md)

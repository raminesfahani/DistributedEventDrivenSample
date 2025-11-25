# Distributed Event-Driven Sample - Docker Deployment Script
# This script builds and deploys all services using Docker Compose

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "  Distributed Event-Driven Sample" -ForegroundColor Cyan
Write-Host "  Docker Compose Deployment" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# Check if Docker is running
Write-Host "Checking Docker status..." -ForegroundColor Yellow
try {
    docker version | Out-Null
    Write-Host "? Docker is running" -ForegroundColor Green
} catch {
    Write-Host "? Docker is not running. Please start Docker Desktop." -ForegroundColor Red
    exit 1
}

# Build and start services
Write-Host ""
Write-Host "Building and starting all services..." -ForegroundColor Yellow
Write-Host "This may take several minutes on first run..." -ForegroundColor Gray
Write-Host ""

docker-compose up --build -d

if ($LASTEXITCODE -eq 0) {
    Write-Host ""
    Write-Host "========================================" -ForegroundColor Green
    Write-Host "  ? Deployment Successful!" -ForegroundColor Green
    Write-Host "========================================" -ForegroundColor Green
    Write-Host ""
    Write-Host "Services are now running:" -ForegroundColor Cyan
    Write-Host ""
    Write-Host "  • Web Frontend:     http://localhost:5000" -ForegroundColor White
    Write-Host "  • Order Service:    http://localhost:5001" -ForegroundColor White
    Write-Host "  • Payment Service:  http://localhost:5002" -ForegroundColor White
    Write-Host "  • PostgreSQL:       localhost:5432" -ForegroundColor White
    Write-Host "  • Kafka:            localhost:9092" -ForegroundColor White
    Write-Host "  • Redis:            localhost:6379" -ForegroundColor White
    Write-Host ""
    Write-Host "Useful commands:" -ForegroundColor Cyan
    Write-Host "  View logs:          docker-compose logs -f" -ForegroundColor Gray
    Write-Host "  View status:        docker-compose ps" -ForegroundColor Gray
    Write-Host "  Stop services:      docker-compose down" -ForegroundColor Gray
    Write-Host "  Clean reset:        docker-compose down -v" -ForegroundColor Gray
    Write-Host ""
    
    # Wait a bit for services to start
    Write-Host "Waiting for services to be ready..." -ForegroundColor Yellow
    Start-Sleep -Seconds 10
    
    # Check service health
    Write-Host ""
    Write-Host "Checking service health..." -ForegroundColor Yellow
    docker-compose ps
    
} else {
    Write-Host ""
    Write-Host "========================================" -ForegroundColor Red
    Write-Host "  ? Deployment Failed" -ForegroundColor Red
    Write-Host "========================================" -ForegroundColor Red
    Write-Host ""
    Write-Host "Check the logs above for errors." -ForegroundColor Yellow
    Write-Host "Common issues:" -ForegroundColor Yellow
    Write-Host "  • Docker Desktop not running" -ForegroundColor Gray
    Write-Host "  • Ports 5000-5002, 5432, 6379, 9092 already in use" -ForegroundColor Gray
    Write-Host "  • Insufficient Docker resources" -ForegroundColor Gray
    Write-Host ""
    exit 1
}

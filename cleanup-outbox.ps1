# Cleanup corrupted outbox messages from databases
# Run this script if you're seeing "EventType is null" errors

Write-Host "?? Cleaning up corrupted outbox messages..." -ForegroundColor Cyan
Write-Host ""

# Get the postgres container ID
$containerName = "postgres-rcsmgjrg"

Write-Host "?? Checking Order Service database..." -ForegroundColor Yellow
$orderDbCheck = docker exec $containerName psql -U postgres -d orderdb -t -c "SELECT COUNT(*) FROM outbox_messages WHERE event_type IS NULL OR event_type = ''" 2>&1

if ($orderDbCheck -match '\d+') {
    $orderCount = [int]($orderDbCheck -replace '\D','')
    Write-Host "   Found $orderCount corrupted messages in Order Service" -ForegroundColor $(if ($orderCount -gt 0) { "Red" } else { "Green" })
    
    if ($orderCount -gt 0) {
        Write-Host "   Deleting corrupted messages..." -ForegroundColor Yellow
        docker exec $containerName psql -U postgres -d orderdb -c "DELETE FROM outbox_messages WHERE event_type IS NULL OR event_type = ''" | Out-Null
        Write-Host "   ? Deleted $orderCount messages" -ForegroundColor Green
    }
}

Write-Host ""
Write-Host "?? Checking Payment Service database..." -ForegroundColor Yellow
$paymentDbCheck = docker exec $containerName psql -U postgres -d paymentdb -t -c "SELECT COUNT(*) FROM outbox_messages WHERE event_type IS NULL OR event_type = ''" 2>&1

if ($paymentDbCheck -match '\d+') {
    $paymentCount = [int]($paymentDbCheck -replace '\D','')
    Write-Host "   Found $paymentCount corrupted messages in Payment Service" -ForegroundColor $(if ($paymentCount -gt 0) { "Red" } else { "Green" })
    
    if ($paymentCount -gt 0) {
        Write-Host "   Deleting corrupted messages..." -ForegroundColor Yellow
        docker exec $containerName psql -U postgres -d paymentdb -c "DELETE FROM outbox_messages WHERE event_type IS NULL OR event_type = ''" | Out-Null
        Write-Host "   ? Deleted $paymentCount messages" -ForegroundColor Green
    }
}

Write-Host ""
Write-Host "?? Cleanup complete!" -ForegroundColor Green
Write-Host ""
Write-Host "?? Remaining messages:" -ForegroundColor Cyan

Write-Host "   Order Service:" -ForegroundColor White
docker exec $containerName psql -U postgres -d orderdb -c "SELECT COUNT(*) as total FROM outbox_messages"

Write-Host "   Payment Service:" -ForegroundColor White
docker exec $containerName psql -U postgres -d paymentdb -c "SELECT COUNT(*) as total FROM outbox_messages"

Write-Host ""
Write-Host "?? You can now restart Aspire:" -ForegroundColor Yellow
Write-Host "   cd DistributedEventDrivenSample.AppHost" -ForegroundColor Cyan
Write-Host "   dotnet run" -ForegroundColor Cyan

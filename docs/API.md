# API Documentation

Complete API reference for the Distributed Event-Driven Sample microservices.

## Table of Contents

- [Order Service API](#order-service-api)
- [Payment Service API](#payment-service-api)
- [Authentication](#authentication)
- [Error Handling](#error-handling)
- [Rate Limiting](#rate-limiting)
- [Versioning](#versioning)

## Base URLs

- **Development**: 
  - Order Service: `https://localhost:5001`
  - Payment Service: `https://localhost:5002`
- **Production**: Configure based on your deployment

## Order Service API

### Create Order

Creates a new order with the specified items.

**Endpoint:** `POST /api/orders`

**Request Body:**
```json
{
  "customerId": "customer-abc123",
  "items": [
    {
      "productId": "prod-001",
      "productName": "MacBook Pro 16\"",
      "quantity": 1,
      "unitPrice": 2499.00
    },
    {
      "productId": "prod-002",
      "productName": "Magic Mouse",
      "quantity": 1,
      "unitPrice": 79.00
    }
  ]
}
```

**Response:** `201 Created`
```json
{
  "orderId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "customerId": "customer-abc123",
  "totalAmount": 2578.00,
  "status": "Pending",
  "paymentStatus": "Pending",
  "createdAt": "2025-01-15T10:30:00Z",
  "items": [
    {
      "productId": "prod-001",
      "productName": "MacBook Pro 16\"",
      "quantity": 1,
      "unitPrice": 2499.00
    },
    {
      "productId": "prod-002",
      "productName": "Magic Mouse",
      "quantity": 1,
      "unitPrice": 79.00
    }
  ]
}
```

**Error Responses:**

- `400 Bad Request` - Invalid request data
  ```json
  {
    "type": "https://tools.ietf.org/html/rfc7231#section-6.5.1",
    "title": "One or more validation errors occurred.",
    "status": 400,
    "errors": {
      "CustomerId": ["The CustomerId field is required."],
      "Items": ["At least one item is required."]
    }
  }
  ```

- `500 Internal Server Error` - Server error
  ```json
  {
    "type": "https://tools.ietf.org/html/rfc7231#section-6.6.1",
    "title": "An error occurred while processing your request.",
    "status": 500
  }
  ```

---

### Get All Orders

Retrieves all orders.

**Endpoint:** `GET /api/orders`

**Query Parameters:**
- `pageNumber` (optional): Page number for pagination (default: 1)
- `pageSize` (optional): Number of items per page (default: 10)
- `status` (optional): Filter by order status (Pending, Completed, Cancelled)

**Example Request:**
```http
GET /api/orders?pageNumber=1&pageSize=20&status=Pending
```

**Response:** `200 OK`
```json
[
  {
    "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "customerId": "customer-abc123",
    "totalAmount": 2578.00,
    "status": "Pending",
    "paymentStatus": "Processing",
    "createdAt": "2025-01-15T10:30:00Z",
    "updatedAt": "2025-01-15T10:30:05Z",
    "items": [
      {
        "productId": "prod-001",
        "productName": "MacBook Pro 16\"",
        "quantity": 1,
        "unitPrice": 2499.00
      }
    ]
  }
]
```

---

### Get Order by ID

Retrieves a specific order by its ID.

**Endpoint:** `GET /api/orders/{id}`

**Path Parameters:**
- `id` (required): Order ID (GUID)

**Example Request:**
```http
GET /api/orders/3fa85f64-5717-4562-b3fc-2c963f66afa6
```

**Response:** `200 OK`
```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "customerId": "customer-abc123",
  "totalAmount": 2578.00,
  "status": "Completed",
  "paymentStatus": "Completed",
  "createdAt": "2025-01-15T10:30:00Z",
  "updatedAt": "2025-01-15T10:30:15Z",
  "completedAt": "2025-01-15T10:30:15Z",
  "items": [
    {
      "productId": "prod-001",
      "productName": "MacBook Pro 16\"",
      "quantity": 1,
      "unitPrice": 2499.00
    },
    {
      "productId": "prod-002",
      "productName": "Magic Mouse",
      "quantity": 1,
      "unitPrice": 79.00
    }
  ]
}
```

**Error Responses:**

- `404 Not Found` - Order not found
  ```json
  {
    "type": "https://tools.ietf.org/html/rfc7231#section-6.5.4",
    "title": "Order not found.",
    "status": 404
  }
  ```

---

### Cancel Order

Cancels a pending order.

**Endpoint:** `POST /api/orders/{id}/cancel`

**Path Parameters:**
- `id` (required): Order ID (GUID)

**Example Request:**
```http
POST /api/orders/3fa85f64-5717-4562-b3fc-2c963f66afa6/cancel
```

**Response:** `200 OK`
```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "customerId": "customer-abc123",
  "totalAmount": 2578.00,
  "status": "Cancelled",
  "paymentStatus": "Refunded",
  "createdAt": "2025-01-15T10:30:00Z",
  "updatedAt": "2025-01-15T10:35:00Z",
  "cancelledAt": "2025-01-15T10:35:00Z",
  "items": [...]
}
```

**Error Responses:**

- `400 Bad Request` - Cannot cancel order
  ```json
  {
    "type": "https://tools.ietf.org/html/rfc7231#section-6.5.1",
    "title": "Cannot cancel order that is not in Pending status.",
    "status": 400
  }
  ```

- `404 Not Found` - Order not found

---

### Health Check

Checks the health status of the Order Service.

**Endpoint:** `GET /health`

**Response:** `200 OK`
```json
{
  "status": "Healthy",
  "checks": [
    {
      "name": "Database",
      "status": "Healthy",
      "description": "Database connection successful"
    },
    {
      "name": "Kafka",
      "status": "Healthy",
      "description": "Kafka connection successful"
    },
    {
      "name": "Redis",
      "status": "Healthy",
      "description": "Redis connection successful"
    }
  ],
  "totalDuration": "00:00:00.0234567"
}
```

---

## Payment Service API

### Get Payment by ID

Retrieves a specific payment by its ID.

**Endpoint:** `GET /api/payments/{id}`

**Path Parameters:**
- `id` (required): Payment ID (GUID)

**Example Request:**
```http
GET /api/payments/7c9e6679-7425-40de-944b-e07fc1f90ae7
```

**Response:** `200 OK`
```json
{
  "id": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
  "orderId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "amount": 2578.00,
  "method": "CreditCard",
  "status": "Completed",
  "transactionId": "txn_abc123xyz",
  "createdAt": "2025-01-15T10:30:05Z",
  "completedAt": "2025-01-15T10:30:10Z"
}
```

**Error Responses:**

- `404 Not Found` - Payment not found

---

### Get Payment by Order ID

Retrieves payment information for a specific order.

**Endpoint:** `GET /api/payments/order/{orderId}`

**Path Parameters:**
- `orderId` (required): Order ID (GUID)

**Example Request:**
```http
GET /api/payments/order/3fa85f64-5717-4562-b3fc-2c963f66afa6
```

**Response:** `200 OK`
```json
{
  "id": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
  "orderId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "amount": 2578.00,
  "method": "CreditCard",
  "status": "Completed",
  "transactionId": "txn_abc123xyz",
  "createdAt": "2025-01-15T10:30:05Z",
  "completedAt": "2025-01-15T10:30:10Z"
}
```

**Payment Statuses:**
- `Pending` - Payment initiated but not processed
- `Processing` - Payment is being processed
- `Completed` - Payment successfully completed
- `Failed` - Payment failed
- `Refunded` - Payment was refunded

**Error Responses:**

- `404 Not Found` - Payment not found for this order

---

### Health Check

Checks the health status of the Payment Service.

**Endpoint:** `GET /health`

**Response:** `200 OK`
```json
{
  "status": "Healthy",
  "checks": [
    {
      "name": "Database",
      "status": "Healthy"
    },
    {
      "name": "Kafka",
      "status": "Healthy"
    },
    {
      "name": "PaymentGateway",
      "status": "Healthy"
    }
  ],
  "totalDuration": "00:00:00.0156789"
}
```

---

## Authentication

**Current Status:** Not implemented in this demo version.

**Planned Implementation:**
- JWT Bearer Token authentication
- OAuth 2.0 / OpenID Connect
- API Key authentication

**Example (Future):**
```http
GET /api/orders
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

---

## Error Handling

### Standard Error Response

All API endpoints return errors in the following format:

```json
{
  "type": "https://tools.ietf.org/html/rfc7231#section-6.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "traceId": "00-abc123def456-789ghi-00",
  "errors": {
    "FieldName": ["Error message"]
  }
}
```

### HTTP Status Codes

| Code | Description |
|------|-------------|
| 200  | OK - Request succeeded |
| 201  | Created - Resource created successfully |
| 400  | Bad Request - Invalid request data |
| 401  | Unauthorized - Authentication required |
| 403  | Forbidden - Insufficient permissions |
| 404  | Not Found - Resource not found |
| 409  | Conflict - Resource conflict |
| 429  | Too Many Requests - Rate limit exceeded |
| 500  | Internal Server Error - Server error |
| 503  | Service Unavailable - Service temporarily unavailable |

### Common Error Scenarios

**Validation Error (400):**
```json
{
  "type": "https://tools.ietf.org/html/rfc7231#section-6.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "Items[0].Quantity": ["The field Quantity must be greater than 0."],
    "CustomerId": ["The CustomerId field is required."]
  }
}
```

**Not Found (404):**
```json
{
  "type": "https://tools.ietf.org/html/rfc7231#section-6.5.4",
  "title": "Order not found.",
  "status": 404,
  "detail": "No order found with ID: 3fa85f64-5717-4562-b3fc-2c963f66afa6"
}
```

**Server Error (500):**
```json
{
  "type": "https://tools.ietf.org/html/rfc7231#section-6.6.1",
  "title": "An error occurred while processing your request.",
  "status": 500,
  "traceId": "00-abc123def456-789ghi-00"
}
```

---

## Rate Limiting

**Current Status:** Not implemented in this demo version.

**Planned Implementation:**
- Rate limiting based on IP address or API key
- Rate limit headers in responses:
  - `X-RateLimit-Limit`: Maximum requests allowed
  - `X-RateLimit-Remaining`: Remaining requests
  - `X-RateLimit-Reset`: Time when limit resets

**Example (Future):**
```http
HTTP/1.1 200 OK
X-RateLimit-Limit: 100
X-RateLimit-Remaining: 95
X-RateLimit-Reset: 1642258800
```

---

## Versioning

**Current Version:** v1

**URL Structure:**
- Current: `/api/orders`
- Future: `/api/v1/orders`, `/api/v2/orders`

**Version Header (Future):**
```http
GET /api/orders
Accept: application/json; version=1.0
```

---

## Interactive API Documentation

For interactive API testing, access the Swagger UI at:
- Order Service: `https://localhost:5001/swagger`
- Payment Service: `https://localhost:5002/swagger`

---

## Code Examples

### C# (.NET)

```csharp
using System.Net.Http.Json;

var httpClient = new HttpClient { BaseAddress = new Uri("https://localhost:5001") };

// Create order
var createRequest = new
{
    CustomerId = "customer-123",
    Items = new[]
    {
        new { ProductId = "prod-001", ProductName = "MacBook Pro", Quantity = 1, UnitPrice = 2499.00m }
    }
};

var response = await httpClient.PostAsJsonAsync("/api/orders", createRequest);
var order = await response.Content.ReadFromJsonAsync<OrderDto>();

Console.WriteLine($"Order created: {order.Id}");
```

### JavaScript/TypeScript

```javascript
const baseUrl = 'https://localhost:5001';

// Create order
const createOrder = async () => {
  const response = await fetch(`${baseUrl}/api/orders`, {
    method: 'POST',
    headers: {
      'Content-Type': 'application/json',
    },
    body: JSON.stringify({
      customerId: 'customer-123',
      items: [
        {
          productId: 'prod-001',
          productName: 'MacBook Pro',
          quantity: 1,
          unitPrice: 2499.00
        }
      ]
    })
  });
  
  const order = await response.json();
  console.log('Order created:', order.id);
};
```

### Python

```python
import requests
import json

base_url = 'https://localhost:5001'

# Create order
def create_order():
    payload = {
        'customerId': 'customer-123',
        'items': [
            {
                'productId': 'prod-001',
                'productName': 'MacBook Pro',
                'quantity': 1,
                'unitPrice': 2499.00
            }
        ]
    }
    
    response = requests.post(
        f'{base_url}/api/orders',
        json=payload,
        headers={'Content-Type': 'application/json'},
        verify=False  # Only for development
    )
    
    order = response.json()
    print(f"Order created: {order['id']}")

create_order()
```

### cURL

```bash
# Create order
curl -X POST https://localhost:5001/api/orders \
  -H "Content-Type: application/json" \
  -d '{
    "customerId": "customer-123",
    "items": [
      {
        "productId": "prod-001",
        "productName": "MacBook Pro",
        "quantity": 1,
        "unitPrice": 2499.00
      }
    ]
  }'

# Get all orders
curl https://localhost:5001/api/orders

# Get order by ID
curl https://localhost:5001/api/orders/3fa85f64-5717-4562-b3fc-2c963f66afa6

# Cancel order
curl -X POST https://localhost:5001/api/orders/3fa85f64-5717-4562-b3fc-2c963f66afa6/cancel
```

---

For more information, see:
- [Architecture Documentation](./ARCHITECTURE.md)
- [Deployment Guide](./DEPLOYMENT.md)
- [Development Guide](../CONTRIBUTING.md)

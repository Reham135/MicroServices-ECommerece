# MicroE-Commerce

A microservices-based e-commerce application built with .NET 8 for learning purposes. This project demonstrates modern software architecture patterns including **Microservices**, **CQRS**, **DDD**, **Event-Driven Architecture**, and **API Gateway**.

---

## Architecture Overview

```
┌─────────────────────────────────────────────────────────────────────────┐
│                              Client                                      │
└─────────────────────────────────────────────────────────────────────────┘
                                    │
                                    ▼
┌─────────────────────────────────────────────────────────────────────────┐
│                     API Gateway (Ocelot) :5000                          │
│              Routes requests to appropriate services                     │
└─────────────────────────────────────────────────────────────────────────┘
          │                │                │                │
          ▼                ▼                ▼                ▼
┌──────────────┐  ┌──────────────┐  ┌──────────────┐  ┌──────────────┐
│ UserService  │  │ProductService│  │ OrderService │  │PaymentService│
│    :5001     │  │    :5002     │  │    :5003     │  │    :5004     │
│              │  │              │  │   (CQRS+DDD) │  │              │
│  SQL Server  │  │  SQL Server  │  │  SQL Server  │  │  SQL Server  │
└──────────────┘  └──────────────┘  └──────────────┘  └──────────────┘
                                           │                │
                                           ▼                ▼
                              ┌─────────────────────────────────┐
                              │      RabbitMQ Message Broker    │
                              │         :5672 / :15672          │
                              └─────────────────────────────────┘
```

---

## Technologies Used

| Technology | Purpose |
|------------|---------|
| **.NET 8** | Backend framework |
| **ASP.NET Core Web API** | REST APIs |
| **Entity Framework Core** | ORM for database access |
| **SQL Server** | Database (per service) |
| **Ocelot** | API Gateway |
| **MMLib.SwaggerForOcelot** | Unified Swagger UI for API Gateway |
| **RabbitMQ** | Message broker for async communication |
| **MediatR** | CQRS pattern implementation |
| **JWT** | Authentication & Authorization |
| **Serilog** | Structured logging |
| **Docker & Docker Compose** | Containerization |
| **Swagger/OpenAPI** | API documentation |

---

## Services

### 1. API Gateway (Port 5000)
- Routes all external requests to internal services
- Uses Ocelot for routing configuration
- Handles JWT token validation
- Single entry point for all APIs
- **Unified Swagger UI** - aggregates all service APIs in one interface using `MMLib.SwaggerForOcelot`

### 2. UserService (Port 5001)
- User registration and authentication
- JWT token generation
- User profile management

**Endpoints:**
| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/api/users/register` | Register new user |
| POST | `/api/users/login` | Login and get JWT token |
| GET | `/api/users/profile` | Get current user profile |

### 3. ProductService (Port 5002)
- Product catalog management
- CRUD operations for products
- Category-based filtering

**Endpoints:**
| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/products` | Get all products |
| GET | `/api/products/{id}` | Get product by ID |
| GET | `/api/products/category/{category}` | Get products by category |
| POST | `/api/products` | Create product (Admin) |
| PUT | `/api/products/{id}` | Update product (Admin) |
| DELETE | `/api/products/{id}` | Delete product (Admin) |

### 4. OrderService (Port 5003) - CQRS + DDD
- Order management with CQRS pattern
- Domain-Driven Design implementation
- Publishes events to RabbitMQ

**Endpoints:**
| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/orders` | Get all orders (Admin) |
| GET | `/api/orders/{id}` | Get order by ID |
| GET | `/api/orders/user/{userId}` | Get user's orders |
| POST | `/api/orders` | Create new order |
| DELETE | `/api/orders/{id}` | Cancel order |

### 5. PaymentService (Port 5004)
- Payment processing (simulated)
- Subscribes to order events from RabbitMQ
- Publishes payment results back

**Endpoints:**
| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/payments/{id}` | Get payment by ID |
| GET | `/api/payments/order/{orderId}` | Get payments for order |
| GET | `/api/payments/user/{userId}` | Get user's payments |
| POST | `/api/payments/process` | Process payment |

---

## CQRS + DDD Implementation (OrderService)

The OrderService demonstrates CQRS and DDD patterns:

### Project Structure
```
OrderService/
├── Domain/                      # DDD Domain Layer
│   ├── Aggregates/
│   │   └── Order.cs            # Aggregate Root with business logic
│   ├── Events/
│   │   └── OrderDomainEvents.cs # Domain Events
│   └── Exceptions/
│       └── OrderDomainException.cs
│
├── Application/                 # CQRS Application Layer
│   ├── Commands/
│   │   ├── CreateOrderCommand.cs
│   │   ├── CancelOrderCommand.cs
│   │   └── UpdateOrderStatusCommand.cs
│   ├── Queries/
│   │   ├── GetOrderByIdQuery.cs
│   │   ├── GetUserOrdersQuery.cs
│   │   └── GetAllOrdersQuery.cs
│   ├── DTOs/
│   │   └── OrderDto.cs
│   └── EventHandlers/
│       └── OrderDomainEventHandlers.cs
│
├── Infrastructure/
│   └── OrderDbContext.cs
│
├── IntegrationEventHandlers/    # Handles events from other services
│   └── PaymentProcessedEventHandler.cs
│
└── Controllers/
    └── OrdersController.cs      # Uses MediatR
```

### Key Patterns

**1. Aggregate Root (Order.cs)**
```csharp
public class Order : AggregateRoot
{
    // Private setters - encapsulation
    public OrderStatus Status { get; private set; }

    // Factory method - controlled creation
    public static Order Create(Guid userId, List<OrderItemDto> items)
    {
        var order = new Order { ... };
        order.AddDomainEvent(new OrderCreatedDomainEvent(...));
        return order;
    }

    // Business methods - behavior in domain
    public void MarkAsPaid()
    {
        if (Status != OrderStatus.PaymentProcessing)
            throw new OrderDomainException("Invalid status transition");
        Status = OrderStatus.Paid;
        AddDomainEvent(new OrderStatusChangedDomainEvent(...));
    }
}
```

**2. Commands (Write Operations)**
```csharp
public record CreateOrderCommand(
    Guid UserId,
    List<OrderItemDto> Items
) : IRequest<OrderDto>;

public class CreateOrderCommandHandler : IRequestHandler<CreateOrderCommand, OrderDto>
{
    public async Task<OrderDto> Handle(CreateOrderCommand request, ...)
    {
        var order = Order.Create(request.UserId, request.Items);
        _context.Orders.Add(order);
        await _context.SaveChangesAsync();
        // Dispatch domain events, publish integration events
        return OrderDto.FromOrder(order);
    }
}
```

**3. Queries (Read Operations)**
```csharp
public record GetOrderByIdQuery(Guid OrderId) : IRequest<OrderDto?>;

public class GetOrderByIdQueryHandler : IRequestHandler<GetOrderByIdQuery, OrderDto?>
{
    public async Task<OrderDto?> Handle(GetOrderByIdQuery request, ...)
    {
        var order = await _context.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == request.OrderId);
        return order == null ? null : OrderDto.FromOrder(order);
    }
}
```

**4. Controller Using MediatR**
```csharp
[ApiController]
public class OrdersController : ControllerBase
{
    private readonly IMediator _mediator;

    [HttpPost]
    public async Task<IActionResult> CreateOrder(CreateOrderRequest request)
    {
        var command = new CreateOrderCommand(userId, request.Items);
        var result = await _mediator.Send(command);
        return CreatedAtAction(...);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetOrder(Guid id)
    {
        var query = new GetOrderByIdQuery(id);
        var result = await _mediator.Send(query);
        return result == null ? NotFound() : Ok(result);
    }
}
```

---

## Event-Driven Flow

```
1. User creates order
        │
        ▼
2. OrderService creates order (Status: Pending)
        │
        ▼
3. OrderService publishes OrderCreatedEvent to RabbitMQ
        │
        ▼
4. PaymentService receives event, processes payment
        │
        ▼
5. PaymentService publishes PaymentProcessedEvent
        │
        ▼
6. OrderService receives event, updates order status to "Paid"
```

---

## Getting Started

### Prerequisites
- .NET 8 SDK
- Docker Desktop (required for SQL Server and RabbitMQ)
- Visual Studio 2022 or VS Code

### Run with Docker (Recommended)

```bash
# Clone the repository
git clone <repository-url>
cd MicroE-Commerce

# Start all services
docker-compose up -d

# Rebuild and start (after code changes)
docker-compose up -d --build

# Stop all services
docker-compose down

# Stop and remove volumes (clean start)
docker-compose down -v

# View logs
docker-compose logs -f              # All services
docker-compose logs -f apigateway   # Specific service
```

**Access the application:**
| URL | Description |
|-----|-------------|
| http://localhost:5000/swagger | **Unified Swagger UI** (all APIs) |
| http://localhost:15672 | RabbitMQ Management (guest/guest) |
| localhost,1434 | SQL Server (sa / MicroEcommerce123!) |

### Run Locally (Visual Studio)

1. Start Docker SQL Server and RabbitMQ first:
```bash
docker-compose up -d sqlserver rabbitmq
```
2. Open `MicroE-Commerce.sln` in Visual Studio
3. Right-click solution → "Set Startup Projects"
4. Select "Multiple startup projects"
5. Set Action to "Start" for:
   - ApiGateway
   - UserService
   - ProductService
   - OrderService
   - PaymentService
6. Press F5 to run

**Note:** Both Docker and Visual Studio use the same SQL Server (Docker container on port 1434).

### Service URLs

**Unified Swagger UI:** http://localhost:5000/swagger

All APIs are accessible through a single Swagger interface with a dropdown to switch between services.

| Service | Port | API Gateway Route |
|---------|------|-------------------|
| API Gateway | 5000 | - |
| UserService | 5001 | `/api/auth/*`, `/api/users/*` |
| ProductService | 5002 | `/api/products/*` |
| OrderService | 5003 | `/api/orders/*` |
| PaymentService | 5004 | `/api/payments/*` |
| SQL Server | 1434 | - |
| RabbitMQ | 5672 (AMQP), 15672 (UI) | - |

### Database Connection (SQL Server Management Studio)

| Setting | Value |
|---------|-------|
| Server | `localhost,1434` |
| Authentication | SQL Server Authentication |
| Login | `sa` |
| Password | `MicroEcommerce123!` |

**Databases:**
- `UserServiceDb`
- `ProductServiceDb`
- `OrderServiceDb`
- `PaymentServiceDb`

**Health Check Endpoints (via Gateway):**
| Endpoint | Description |
|----------|-------------|
| `/api/health/users` | UserService health |
| `/api/health/products` | ProductService health |
| `/api/health/orders` | OrderService health |
| `/api/health/payments` | PaymentService health |

---

## Testing the Flow

### 1. Register a User
```bash
curl -X POST http://localhost:5000/api/users/register \
  -H "Content-Type: application/json" \
  -d '{"email": "test@example.com", "password": "Test123!", "firstName": "John", "lastName": "Doe"}'
```

### 2. Login
```bash
curl -X POST http://localhost:5000/api/users/login \
  -H "Content-Type: application/json" \
  -d '{"email": "test@example.com", "password": "Test123!"}'
```
Save the returned JWT token.

### 3. Create a Product (use token)
```bash
curl -X POST http://localhost:5000/api/products \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer <your-token>" \
  -d '{"name": "Laptop", "description": "Gaming Laptop", "price": 999.99, "stock": 10, "category": "Electronics"}'
```

### 4. Create an Order
```bash
curl -X POST http://localhost:5000/api/orders \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer <your-token>" \
  -d '{"items": [{"productId": "<product-id>", "productName": "Laptop", "quantity": 1, "unitPrice": 999.99}]}'
```

### 5. Check Order Status
```bash
curl http://localhost:5000/api/orders/<order-id> \
  -H "Authorization: Bearer <your-token>"
```
The order status should change from "Pending" → "PaymentProcessing" → "Paid"

---

## Configuration Files

| File | Purpose |
|------|---------|
| `docker-compose.yml` | Docker services configuration |
| `src/ApiGateway/ocelot.json` | API Gateway routes (local development) |
| `src/ApiGateway/ocelot.docker.json` | API Gateway routes (Docker) + Swagger endpoints |
| `src/ApiGateway/Properties/launchSettings.json` | API Gateway launch settings |
| `src/Services/*/appsettings.json` | Service-specific configuration |
| `src/Services/*/Properties/launchSettings.json` | Service launch settings |

### Ocelot Configuration

Routes are configured in `ocelot.docker.json` (Docker) or `ocelot.json` (local):

```json
{
  "Routes": [
    {
      "DownstreamPathTemplate": "/api/products/{everything}",
      "DownstreamScheme": "http",
      "DownstreamHostAndPorts": [{ "Host": "productservice", "Port": 80 }],
      "UpstreamPathTemplate": "/api/products/{everything}",
      "UpstreamHttpMethod": [ "GET", "POST", "PUT", "DELETE" ],
      "SwaggerKey": "products"
    }
  ],
  "SwaggerEndPoints": [
    {
      "Key": "products",
      "Config": [{ "Name": "Product Service", "Version": "v1", "Url": "http://productservice:80/swagger/v1/swagger.json" }]
    }
  ]
}
```

---

## BuildingBlocks (Shared Libraries)

### Common
- `DDD/AggregateRoot.cs` - Base class for domain aggregates
- `DDD/IDomainEvent.cs` - Domain event interface
- `DDD/ValueObject.cs` - Base class for value objects

### EventBus
- `Abstractions/IEventBus.cs` - Event bus interface
- `Events/IntegrationEvent.cs` - Base integration event
- `RabbitMQ/RabbitMQEventBus.cs` - RabbitMQ implementation

---

## Key Concepts Demonstrated

| Concept | Where |
|---------|-------|
| **Microservices** | 4 independent services with own databases |
| **API Gateway** | Ocelot routing all requests |
| **Unified Swagger** | SwaggerForOcelot aggregating all service APIs |
| **CQRS** | Separate Command/Query handlers in OrderService |
| **DDD** | Aggregate roots, domain events in OrderService |
| **Event-Driven** | RabbitMQ for async communication |
| **Database per Service** | Each service has its own SQL Server DB |
| **JWT Authentication** | Shared across all services |
| **Docker** | Containerized deployment |

---

## Learning Resources

- [Microservices Architecture](https://microservices.io/)
- [CQRS Pattern](https://docs.microsoft.com/en-us/azure/architecture/patterns/cqrs)
- [Domain-Driven Design](https://docs.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/)
- [MediatR Documentation](https://github.com/jbogard/MediatR)
- [Ocelot API Gateway](https://ocelot.readthedocs.io/)
- [RabbitMQ Tutorials](https://www.rabbitmq.com/getstarted.html)

---

## License

This project is for educational purposes only.

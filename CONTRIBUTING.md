# Contributing to Distributed Event-Driven Sample

First off, thank you for considering contributing to this project! ??

## Table of Contents

- [Code of Conduct](#code-of-conduct)
- [How Can I Contribute?](#how-can-i-contribute)
- [Development Setup](#development-setup)
- [Coding Guidelines](#coding-guidelines)
- [Commit Messages](#commit-messages)
- [Pull Request Process](#pull-request-process)
- [Issue Guidelines](#issue-guidelines)

## Code of Conduct

This project adheres to a code of conduct. By participating, you are expected to uphold this code. Please be respectful and constructive in all interactions.

### Our Standards

- **Be respectful**: Treat everyone with respect and kindness
- **Be collaborative**: Work together towards common goals
- **Be patient**: Remember that everyone has different skill levels
- **Be constructive**: Provide helpful feedback
- **Be inclusive**: Welcome newcomers and diverse perspectives

## How Can I Contribute?

### Reporting Bugs

Before creating bug reports, please check the existing issues to avoid duplicates.

**When reporting a bug, include:**
- Clear and descriptive title
- Steps to reproduce the issue
- Expected behavior
- Actual behavior
- Screenshots (if applicable)
- Environment details (.NET version, OS, etc.)
- Any relevant logs or error messages

**Example Bug Report:**
```markdown
## Bug Description
Order cancellation fails silently when payment is in processing state

## Steps to Reproduce
1. Create a new order
2. Wait for payment to enter "Processing" state
3. Attempt to cancel the order
4. No error is shown, but order remains in Pending state

## Expected Behavior
Order should be cancelled and payment should be refunded

## Actual Behavior
Order remains in Pending state with no error message

## Environment
- .NET: 10.0
- OS: Windows 11
- Browser: Chrome 120
```

### Suggesting Enhancements

Enhancement suggestions are tracked as GitHub issues. When creating an enhancement suggestion, include:

- Clear and descriptive title
- Detailed description of the proposed feature
- Explain why this enhancement would be useful
- Provide examples or mockups if possible

### Your First Code Contribution

Unsure where to start? Look for issues labeled:
- `good first issue` - Simple issues for newcomers
- `help wanted` - Issues where we need community help
- `documentation` - Documentation improvements

## Development Setup

### Prerequisites

1. Install [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
2. Install [Docker Desktop](https://www.docker.com/products/docker-desktop)
3. Install [Git](https://git-scm.com/)
4. Recommended: [Visual Studio 2025](https://visualstudio.microsoft.com/) or [VS Code](https://code.visualstudio.com/)

### Setup Instructions

1. **Fork the repository**
   ```bash
   # Click the "Fork" button on GitHub
   ```

2. **Clone your fork**
   ```bash
   git clone https://github.com/YOUR-USERNAME/DistributedEventDrivenSample.git
   cd DistributedEventDrivenSample
   ```

3. **Add upstream remote**
   ```bash
   git remote add upstream https://github.com/ORIGINAL-OWNER/DistributedEventDrivenSample.git
   ```

4. **Install dependencies**
   ```bash
   dotnet restore
   ```

5. **Run the application**
   ```bash
   cd DistributedEventDrivenSample.AppHost
   dotnet run
   ```

6. **Verify everything works**
   - Open https://localhost:7001 (Web UI)
   - Create a test order
   - Verify order completion

## Coding Guidelines

### C# Style Guide

Follow the [.NET Runtime Coding Style](https://github.com/dotnet/runtime/blob/main/docs/coding-guidelines/coding-style.md).

**Key Points:**

#### Naming Conventions
```csharp
// Classes, methods, properties: PascalCase
public class OrderService { }
public void ProcessOrder() { }
public string CustomerId { get; set; }

// Private fields: _camelCase with underscore prefix
private readonly IOrderRepository _orderRepository;

// Parameters, local variables: camelCase
public void ProcessOrder(string orderId) 
{
    var order = _orderRepository.Get(orderId);
}

// Constants: PascalCase
public const int MaxRetryAttempts = 3;
```

#### Code Organization
```csharp
// Order: using statements, namespace, class, fields, constructors, properties, methods
using System;
using DistributedEventDrivenSample.OrderService.Domain;

namespace DistributedEventDrivenSample.OrderService.Application;

public class OrderService
{
    // Fields
    private readonly IOrderRepository _repository;
    
    // Constructor
    public OrderService(IOrderRepository repository)
    {
        _repository = repository;
    }
    
    // Properties
    public string ServiceName { get; init; }
    
    // Methods
    public async Task<Order> CreateOrderAsync(CreateOrderCommand command)
    {
        // Implementation
    }
}
```

#### Use Modern C# Features
```csharp
// Use nullable reference types
public string? OptionalValue { get; set; }

// Use records for DTOs
public record OrderDto(Guid Id, string CustomerId, decimal TotalAmount);

// Use pattern matching
var message = order.Status switch
{
    OrderStatus.Pending => "Order is pending",
    OrderStatus.Completed => "Order is completed",
    _ => "Unknown status"
};

// Use async/await properly
public async Task<Order> GetOrderAsync(Guid orderId)
{
    return await _repository.GetByIdAsync(orderId);
}
```

### Architecture Guidelines

#### Domain Layer
- Keep domain models rich with behavior
- Use value objects for complex types
- Emit domain events for state changes
- No infrastructure dependencies

```csharp
public class Order
{
    public Guid Id { get; private set; }
    public OrderStatus Status { get; private set; }
    
    public void Complete()
    {
        if (Status != OrderStatus.Pending)
            throw new InvalidOperationException("Can only complete pending orders");
            
        Status = OrderStatus.Completed;
        AddDomainEvent(new OrderCompletedEvent(Id));
    }
}
```

#### Application Layer
- One class per use case
- Use commands for writes, queries for reads
- Inject repositories and services via constructor

```csharp
public class CreateOrderCommandHandler
{
    private readonly IOrderRepository _repository;
    private readonly IEventBus _eventBus;
    
    public CreateOrderCommandHandler(
        IOrderRepository repository,
        IEventBus eventBus)
    {
        _repository = repository;
        _eventBus = eventBus;
    }
    
    public async Task<OrderDto> HandleAsync(CreateOrderCommand command)
    {
        // Implementation
    }
}
```

#### API Layer
- Keep controllers thin
- Use proper HTTP status codes
- Add XML documentation for API methods

```csharp
/// <summary>
/// Creates a new order
/// </summary>
/// <param name="request">The order creation request</param>
/// <returns>The created order</returns>
/// <response code="201">Order created successfully</response>
/// <response code="400">Invalid request data</response>
[HttpPost]
[ProducesResponseType(StatusCodes.Status201Created)]
[ProducesResponseType(StatusCodes.Status400BadRequest)]
public async Task<IActionResult> CreateOrder([FromBody] CreateOrderRequest request)
{
    // Implementation
}
```

### Testing Guidelines

#### Unit Tests
```csharp
public class OrderServiceTests
{
    [Fact]
    public async Task CreateOrder_ShouldPublishOrderCreatedEvent()
    {
        // Arrange
        var mockRepository = new Mock<IOrderRepository>();
        var mockEventBus = new Mock<IEventBus>();
        var service = new OrderService(mockRepository.Object, mockEventBus.Object);
        
        // Act
        await service.CreateOrderAsync(new CreateOrderCommand(...));
        
        // Assert
        mockEventBus.Verify(
            x => x.PublishAsync(It.IsAny<OrderCreatedEvent>()), 
            Times.Once);
    }
}
```

#### Integration Tests
```csharp
public class OrderApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;
    
    public OrderApiTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }
    
    [Fact]
    public async Task CreateOrder_ReturnsCreatedOrder()
    {
        // Arrange
        var request = new CreateOrderRequest { ... };
        
        // Act
        var response = await _client.PostAsJsonAsync("/api/orders", request);
        
        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var order = await response.Content.ReadFromJsonAsync<OrderDto>();
        order.Should().NotBeNull();
    }
}
```

## Commit Messages

Follow the [Conventional Commits](https://www.conventionalcommits.org/) specification:

```
<type>(<scope>): <subject>

<body>

<footer>
```

### Types
- `feat`: New feature
- `fix`: Bug fix
- `docs`: Documentation changes
- `style`: Code style changes (formatting, etc.)
- `refactor`: Code refactoring
- `test`: Adding or updating tests
- `chore`: Maintenance tasks

### Examples

```bash
feat(orders): add order cancellation endpoint

Add new POST endpoint to cancel orders. Includes validation to ensure
only pending orders can be cancelled.

Closes #123
```

```bash
fix(payment): correct refund amount calculation

Fixed issue where refund amount was not including tax.

Fixes #456
```

```bash
docs(readme): update installation instructions

Added Docker Desktop requirement and updated setup steps.
```

## Pull Request Process

1. **Create a feature branch**
   ```bash
   git checkout -b feature/your-feature-name
   ```

2. **Make your changes**
   - Write clean, well-documented code
   - Add tests for new functionality
   - Update documentation if needed

3. **Test your changes**
   ```bash
   dotnet test
   dotnet build
   ```

4. **Commit your changes**
   ```bash
   git add .
   git commit -m "feat: add new feature"
   ```

5. **Update your fork**
   ```bash
   git fetch upstream
   git rebase upstream/main
   ```

6. **Push to your fork**
   ```bash
   git push origin feature/your-feature-name
   ```

7. **Create Pull Request**
   - Go to the original repository on GitHub
   - Click "New Pull Request"
   - Select your fork and branch
   - Fill in the PR template

### PR Checklist

Before submitting, ensure:

- [ ] Code compiles without errors
- [ ] All tests pass
- [ ] New tests added for new functionality
- [ ] Documentation updated
- [ ] Code follows style guidelines
- [ ] Commit messages follow conventions
- [ ] PR description explains changes clearly
- [ ] No merge conflicts with main branch

### PR Template

```markdown
## Description
Brief description of changes

## Type of Change
- [ ] Bug fix
- [ ] New feature
- [ ] Breaking change
- [ ] Documentation update

## Related Issues
Closes #<issue-number>

## Testing
Describe testing performed

## Screenshots (if applicable)
Add screenshots

## Checklist
- [ ] Code compiles
- [ ] Tests pass
- [ ] Documentation updated
```

## Issue Guidelines

### Issue Template

```markdown
## Issue Type
- [ ] Bug Report
- [ ] Feature Request
- [ ] Documentation
- [ ] Question

## Description
Clear description of the issue

## Current Behavior
What currently happens

## Expected Behavior
What should happen

## Steps to Reproduce (for bugs)
1. Step one
2. Step two
3. ...

## Environment
- .NET Version:
- OS:
- Browser (if applicable):

## Additional Context
Any other relevant information
```

## Getting Help

- **Documentation**: Check the [README](./README.md) and [docs](./docs) folder
- **Discussions**: Use GitHub Discussions for questions
- **Issues**: Create an issue for bugs or feature requests

## Recognition

Contributors will be recognized in:
- README.md contributors section
- Release notes
- Project documentation

Thank you for contributing! ??

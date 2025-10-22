# EventTicketing (C# .NET 8)

## Overview
Event ticket booking API with:
- Initialize event
- Book ticket (with waiting list)
- Cancel booking (auto-assign to waiting list)
- Status endpoint
- Orders saved to RDBMS via EF Core

## Requirements
- dotnet 8 SDK
- SQL Server (or use InMemory for testing)

## Setup
1. Update connection string in `src/EventTicketing.Api/appsettings.json` or use default localdb.
2. Apply migrations:
3. Run API:

Here’s a concise summary of your **EventTicketing API architecture**:

---

## 🧩 **Architecture Summary**

### **Pattern:**

**Clean Architecture (a.k.a. Onion / Hexagonal)** — layers are independent and depend *only inward* toward the core business logic.

---

### **Layer Overview**

| Layer                  | Project                         | Role                                                | Depends On            |
| ---------------------- | ------------------------------- | --------------------------------------------------- | --------------------- |
| **Core / Domain**      | `EventTicketing.Core`           | Business logic, entities, interfaces                | None                  |
| **Infrastructure**     | `EventTicketing.Infrastructure` | Implements persistence (EF Core), external services | Core                  |
| **API / Presentation** | `EventTicketing.Api`            | Controllers, DI setup, middleware, authentication   | Core + Infrastructure |
| **Tests**              | `EventTicketing.Tests`          | Unit & integration tests                            | Core + Infrastructure |

---

### **Key Principles**

* **Separation of Concerns:** Each layer focuses on one responsibility.
* **Dependency Inversion:** Core defines abstractions (`IApplicationDbContext`), Infrastructure implements them.
* **Testability:** Core logic can be tested with mocks or in-memory DBs.
* **Maintainability:** New features or technologies (e.g., Google Auth, Redis) can be added without breaking existing logic.
* **Scalability:** Easily extend with new adapters like gRPC or GraphQL.

---

### **Typical Flow**

```
API (Controllers)
   ↓
Infrastructure (EF Core, Identity)
   ↓
Core (Business Rules & Interfaces)
```

All dependencies point **inward**, protecting your business logic.

---

### **Benefits**

✅ Loose coupling
✅ High testability
✅ Easier maintenance
✅ Framework-agnostic core
✅ Future-proof and extensible

---

In short:
**Clean Architecture** keeps your **EventTicketing API** modular, testable, and adaptable — ensuring long-term maintainability and scalability.

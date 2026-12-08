# CustomAdoNetService
1. Project Overview & Objective
Modern web applications avoid querying the database on every incoming HTTP request to minimize latency and server load. This project implements a reusable, high-performance Data Access Layer in C# using ASP.NET Core Web API and ADO.NET, combining connected and disconnected data models, parameterized SQL queries, multi-table atomic transactions, and configurable in-memory caching.
2. Key Features Implemented
•	Connected ADO.NET Model (SqlConnection & SqlCommand): Uses SqlDataReader with CommandBehavior.SingleRow and explicitly typed SqlParameter definitions to prevent SQL injection and optimize execution plan reuse.
•	Disconnected ADO.NET Model (SqlDataAdapter & DataSet): Fetches read-heavy product collections into an in-memory DataSet without holding open database connections.
•	Atomic Multi-Table Transactions (SqlTransaction): Wraps write operations (Create, Update, Delete) across both the Products and AuditLogs tables inside a single database transaction with automatic commit and rollback.
•	Configurable In-Memory Caching (IMemoryCache): Caches frequently accessed GET endpoints using a configurable TTL (ExpirationSeconds in appsettings.json) and invalidates stale cache entries upon data updates.
•	Clean Layered Architecture: Implements Interface-driven Dependency Injection (IProductRepository, ICacheService), input validation via DTOs, and centralized JSON error handling via GlobalExceptionMiddleware
3. Project Folder Structure
CustomAdoNetService/
├── Controllers/
│   └── ProductsController.cs        # RESTful Web API endpoints returning JSON
├── DTOs/
│   └── ProductDto.cs                # Request DTOs with DataAnnotations validation
├── Middleware/
│   └── GlobalExceptionMiddleware.cs # Centralized SQL & runtime JSON error handler
├── Models/
│   └── Product.cs                   # Domain entity model
├── Repositories/
│   ├── IProductRepository.cs        # Repository contract
│   └── ProductRepository.cs         # ADO.NET connected, disconnected & transaction logic
├── Services/
│   ├── ICacheService.cs             # Caching abstraction
│   └── MemoryCacheService.cs        # Configurable IMemoryCache wrapper
├── DatabaseSetup.sql                # SQL Server database, tables & seed script
├── appsettings.json                 # Database connection string & cache expiration config
└── Program.cs                       # Dependency injection & HTTP middleware pipeline
4. SQL Server Database Schema (DatabaseSetup.sql)
Execute the following script in SQL Server Management Studio (SSMS) to initialize the database and tables:
CREATE DATABASE InventorySystemDB;
GO
USE InventorySystemDB;
GO

CREATE TABLE Products (
    Id INT PRIMARY KEY IDENTITY(1,1),
    Name NVARCHAR(100) NOT NULL,
    Price DECIMAL(18, 2) NOT NULL CHECK (Price >= 0),
    Stock INT NOT NULL CHECK (Stock >= 0),
    UpdatedAt DATETIME2 DEFAULT GETUTCDATE()
);

CREATE TABLE AuditLogs (
    LogId INT PRIMARY KEY IDENTITY(1,1),
    EntityName NVARCHAR(50) NOT NULL,
    ActionType NVARCHAR(20) NOT NULL,
    Description NVARCHAR(255) NOT NULL,
    Timestamp DATETIME2 DEFAULT GETUTCDATE()
);

INSERT INTO Products (Name, Price, Stock) VALUES 
('Dell XPS 15 Laptop', 145000.00, 8),
('Logitech MX Master 3S', 8995.00, 30),
('Keychron K2 Mechanical Keyboard', 7500.00, 15);
GO

5. REST API Endpoints Reference
Method	Endpoint	Description	ADO.NET & Caching Strategy
GET	/api/products	Retrieve all products	Disconnected SqlDataAdapter + DataSet with MemoryCache
GET	/api/products/{id}	Retrieve single product by ID	Connected SqlCommand + SqlDataReader with Item Cache
POST	/api/products	Create a new product	Parameterized Insert + SqlTransaction (Products & AuditLogs) + Cache Invalidation
PUT	/api/products/{id}	Update existing product	Parameterized Update + SqlTransaction (Products & AuditLogs) + Cache Invalidation
DELETE	/api/products/{id}	Delete product by ID	Parameterized Delete + SqlTransaction (Products & AuditLogs) + Cache Invalidation

6. Configuration & Verification
Configure the SQL Server connection string and cache expiration duration inside appsettings.json:
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=YOUR_SERVER_NAME;Database=InventorySystemDB;Trusted_Connection=True;TrustServerCertificate=True;"
  },
  "CacheSettings": {
    "ExpirationSeconds": 60
  }
}

Verification Results:
•	Initial GET /api/products request returns "source": "SQLServer_DisconnectedDataSet" confirming data retrieval via SqlDataAdapter and DataSet.
•	Subsequent GET /api/products requests within 60 seconds return "source": "MemoryCache" confirming in-memory caching without hitting SQL Server.
•	POST, PUT, and DELETE requests atomically update both Products and AuditLogs tables and invalidate stale cache entries.
7. Output Verification Screenshot
Live JSON API Response from GET /api/products showing Disconnected DataSet retrieval:
<img width="475" height="552" alt="image" src="https://github.com/user-attachments/assets/b661c7c2-893d-4f5f-a05e-55af10d92e10" />



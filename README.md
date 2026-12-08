# CustomAdoNetService

### 1. Project Overview & Objective
Modern web applications avoid querying the database on every incoming HTTP request to minimize latency and server load. This project implements a reusable, high-performance Data Access Layer in C# using ASP.NET Core Web API and ADO.NET, combining connected and disconnected data models, parameterized SQL queries, multi-table atomic transactions, and configurable in-memory caching.

---

### 2. Key Features Implemented
- **Connected ADO.NET Model (`SqlConnection` & `SqlCommand`):** Uses `SqlDataReader` with `CommandBehavior.SingleRow` and explicitly typed `SqlParameter` definitions to prevent SQL injection and optimize execution plan reuse.
- **Disconnected ADO.NET Model (`SqlDataAdapter` & `DataSet`):** Fetches read-heavy product collections into an in-memory `DataSet` without holding open database connections.
- **Atomic Multi-Table Transactions (`SqlTransaction`):** Wraps write operations (Create, Update, Delete) across both the `Products` and `AuditLogs` tables inside a single database transaction with automatic commit and rollback.
- **Configurable In-Memory Caching (`IMemoryCache`):** Caches frequently accessed GET endpoints using a configurable TTL (`ExpirationSeconds` in `appsettings.json`) and invalidates stale cache entries upon data updates.
- **Clean Layered Architecture:** Implements Interface-driven Dependency Injection (`IProductRepository`, `ICacheService`), input validation via DTOs, and centralized JSON error handling via `GlobalExceptionMiddleware`.

---

### 3. Project Folder Structure
<img width="812" height="420" alt="Project Folder Structure" src="https://github.com/user-attachments/assets/5c1cc3bf-7ac8-4cb9-9d57-7734bec2f88e" />

---

### 4. REST API Endpoints Reference
<img width="817" height="276" alt="REST API Endpoints Reference" src="https://github.com/user-attachments/assets/c7b85b80-0dff-4f3a-9ab5-3b72b5b42ecd" />

---

### 5. Configuration & Verification
Configure the SQL Server connection string and cache expiration duration inside `appsettings.json`:

<img width="818" height="227" alt="appsettings.json Configuration" src="https://github.com/user-attachments/assets/2bccaee1-7157-4ff3-8e9e-e36cddcfbbc9" />

#### Verification Results:
- Initial `GET /api/products` request returns `"source": "SQLServer_DisconnectedDataSet"` confirming data retrieval via `SqlDataAdapter` and `DataSet`.
- Subsequent `GET /api/products` requests within 60 seconds return `"source": "MemoryCache"` confirming in-memory caching without hitting SQL Server.
- `POST`, `PUT`, and `DELETE` requests atomically update both `Products` and `AuditLogs` tables and invalidate stale cache entries.

---

### 6. Output Verification Screenshot
Live JSON API Response from `GET /api/products` showing Disconnected DataSet retrieval:

<img width="1557" height="1078" alt="Output Verification Screenshot" src="https://github.com/user-attachments/assets/3802b45c-6f7d-4f2b-adb7-e5258e79d391" />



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

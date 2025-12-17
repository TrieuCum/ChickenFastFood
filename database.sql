-- SQL script to create database and seed sample data for FastFood assignment
-- Edit the database name or connection settings as needed before running.

CREATE DATABASE FastFoodDb;
GO
USE FastFoodDb;
GO

-- Users table (roles: Admin, Customer, Guest)
CREATE TABLE [Users] (
  [Id] INT IDENTITY(1,1) PRIMARY KEY,
  [Username] NVARCHAR(100) NOT NULL UNIQUE,
  [PasswordHash] NVARCHAR(256) NOT NULL,
  [FullName] NVARCHAR(200) NULL,
  [Email] NVARCHAR(200) NULL,
  [AvatarUrl] NVARCHAR(500) NULL,
  [Role] NVARCHAR(50) NOT NULL,
  [CreatedAt] DATETIME2 DEFAULT GETDATE()
);

-- Food types (categories)
CREATE TABLE FoodTypes (
  Id INT IDENTITY(1,1) PRIMARY KEY,
  Name NVARCHAR(100) NOT NULL
);

-- Food items
CREATE TABLE FoodItems (
  Id INT IDENTITY(1,1) PRIMARY KEY,
  Name NVARCHAR(200) NOT NULL,
  Description NVARCHAR(MAX) NULL,
  Price DECIMAL(18,2) NOT NULL,
  FoodTypeId INT NULL,
  ImageUrl NVARCHAR(500) NULL,
  FOREIGN KEY (FoodTypeId) REFERENCES FoodTypes(Id)
);

-- Combos
CREATE TABLE Combos (
  Id INT IDENTITY(1,1) PRIMARY KEY,
  Name NVARCHAR(200) NOT NULL,
  Description NVARCHAR(MAX) NULL,
  Price DECIMAL(18,2) NOT NULL,
  ImageUrl NVARCHAR(500) NULL
);

CREATE TABLE ComboItems (
  ComboId INT NOT NULL,
  FoodItemId INT NOT NULL,
  Quantity INT NOT NULL DEFAULT 1,
  PRIMARY KEY (ComboId, FoodItemId),
  FOREIGN KEY (ComboId) REFERENCES Combos(Id),
  FOREIGN KEY (FoodItemId) REFERENCES FoodItems(Id)
);

-- Orders and items
CREATE TABLE Orders (
  Id INT IDENTITY(1,1) PRIMARY KEY,
  UserId INT NOT NULL,
  Total DECIMAL(18,2) NOT NULL,
  Status NVARCHAR(50) NOT NULL,
  CreatedAt DATETIME2 DEFAULT GETDATE(),
  FOREIGN KEY (UserId) REFERENCES Users(Id)
);

CREATE TABLE OrderItems (
  Id INT IDENTITY(1,1) PRIMARY KEY,
  OrderId INT NOT NULL,
  FoodItemId INT NOT NULL,
  Quantity INT NOT NULL,
  UnitPrice DECIMAL(18,2) NOT NULL,
  FOREIGN KEY (OrderId) REFERENCES Orders(Id),
  FOREIGN KEY (FoodItemId) REFERENCES FoodItems(Id)
);

-- Seed data
INSERT INTO Users (Username, PasswordHash, FullName, Email, Role)
VALUES 
('admin', 'admin_hashed_password_placeholder', 'Administrator', 'admin@example.com', 'Admin'),
('john', 'john_hashed_password_placeholder', 'John Doe', 'john@example.com', 'Customer');

INSERT INTO FoodTypes (Name) VALUES ('Burger'), ('Drink'), ('Side dishes'), ('Chicken'), ('Spaghetti');

INSERT INTO FoodItems (Name, Description, Price, FoodTypeId, ImageUrl) VALUES
('Classic Burger', 'Beef patty, lettuce, tomato, cheese', 60.00, 1, ''),
('Cheese Burger', 'Beef patty, double cheese', 75.00, 1, ''),
('Coke 330ml', 'Cold soft drink', 15.00, 2, ''),
('Fries', 'Crispy french fries', 20.00, 3, '');

INSERT INTO Combos (Name, Description, Price) VALUES
('Burger Combo', 'Classic Burger + Fries + Coke', 90.00);

INSERT INTO ComboItems (ComboId, FoodItemId, Quantity) VALUES (1,1,1), (1,3,1), (1,4,1);

-- Sample order
INSERT INTO Orders (UserId, Total, Status) VALUES (2, 135.00, 'Delivered');
INSERT INTO OrderItems (OrderId, FoodItemId, Quantity, UnitPrice) VALUES (1,1,1,60.00), (1,2,1,75.00);

GO

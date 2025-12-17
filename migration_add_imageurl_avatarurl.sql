-- Migration script to add ImageUrl to Combos and AvatarUrl to Users
-- Run this script if your database already exists

USE FastFoodDb;
GO

-- Add ImageUrl column to Combos table if it doesn't exist
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Combos]') AND name = 'ImageUrl')
BEGIN
    ALTER TABLE [Combos] ADD [ImageUrl] NVARCHAR(500) NULL;
    PRINT 'Added ImageUrl column to Combos table';
END
ELSE
BEGIN
    PRINT 'ImageUrl column already exists in Combos table';
END
GO

-- Add AvatarUrl column to Users table if it doesn't exist
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Users]') AND name = 'AvatarUrl')
BEGIN
    ALTER TABLE [Users] ADD [AvatarUrl] NVARCHAR(500) NULL;
    PRINT 'Added AvatarUrl column to Users table';
END
ELSE
BEGIN
    PRINT 'AvatarUrl column already exists in Users table';
END
GO

-- Update existing Snack to Side dishes
UPDATE FoodTypes SET Name = 'Side dishes' WHERE Name = 'Snack';
GO

-- Add new food types if they don't exist
IF NOT EXISTS (SELECT 1 FROM FoodTypes WHERE Name = 'Chicken')
BEGIN
    INSERT INTO FoodTypes (Name) VALUES ('Chicken');
    PRINT 'Added Chicken food type';
END
ELSE
BEGIN
    PRINT 'Chicken food type already exists';
END
GO

IF NOT EXISTS (SELECT 1 FROM FoodTypes WHERE Name = 'Spaghetti')
BEGIN
    INSERT INTO FoodTypes (Name) VALUES ('Spaghetti');
    PRINT 'Added Spaghetti food type';
END
ELSE
BEGIN
    PRINT 'Spaghetti food type already exists';
END
GO

PRINT 'Migration completed successfully!';
GO

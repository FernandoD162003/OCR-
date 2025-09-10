USE OCRDB;
GO

IF OBJECT_ID('dbo.OCRDocuments') IS NULL
BEGIN
    CREATE TABLE dbo.OCRDocuments (
        Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,   
        DocName NVARCHAR(255) NOT NULL,             
        OcrText NVARCHAR(MAX) NULL,                
        DocSize NVARCHAR(50) NOT NULL,             
        CreatedAt DATETIME2 NOT NULL 
            CONSTRAINT DF_OCRDocuments_CreatedAt DEFAULT (SYSUTCDATETIME()) 
    );
END
GO




USE OCRDB;
SELECT * FROM OCRDocuments;

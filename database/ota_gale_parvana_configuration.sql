IF OBJECT_ID('dbo.OtaGaleParvanaConfiguration', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OtaGaleParvanaConfiguration (
        ConfigurationId TINYINT NOT NULL PRIMARY KEY,
        ParvanaFeeAmount DECIMAL(10,2) NOT NULL,
        UpdatedAt DATETIME2 NOT NULL CONSTRAINT DF_OtaGaleParvanaConfiguration_UpdatedAt DEFAULT SYSUTCDATETIME(),
        UpdatedBy INT NULL FOREIGN KEY REFERENCES dbo.Users(UserId),
        CONSTRAINT CK_OtaGaleParvanaConfiguration_Singleton CHECK (ConfigurationId = 1),
        CONSTRAINT CK_OtaGaleParvanaConfiguration_Fee CHECK (ParvanaFeeAmount >= 0)
    );
END;

IF NOT EXISTS (SELECT 1 FROM dbo.OtaGaleParvanaConfiguration WHERE ConfigurationId = 1)
    INSERT INTO dbo.OtaGaleParvanaConfiguration(ConfigurationId, ParvanaFeeAmount)
    VALUES (1, 10.00);

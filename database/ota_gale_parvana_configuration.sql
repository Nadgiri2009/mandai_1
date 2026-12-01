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

IF OBJECT_ID('dbo.OtaGaleParvanaFeeHistory', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OtaGaleParvanaFeeHistory (
        HistoryId BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        PreviousFeeAmount DECIMAL(10,2) NOT NULL,
        NewFeeAmount DECIMAL(10,2) NOT NULL,
        ChangedAt DATETIME2 NOT NULL CONSTRAINT DF_OtaGaleParvanaFeeHistory_ChangedAt DEFAULT SYSUTCDATETIME(),
        ChangedBy INT NOT NULL FOREIGN KEY REFERENCES dbo.Users(UserId),
        CONSTRAINT CK_OtaGaleParvanaFeeHistory_ChangedAmounts CHECK (
            PreviousFeeAmount >= 0 AND NewFeeAmount >= 0 AND PreviousFeeAmount <> NewFeeAmount
        )
    );
END;

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID('dbo.OtaGaleParvanaFeeHistory')
      AND name = 'IX_OtaGaleParvanaFeeHistory_ChangedAt'
)
    CREATE INDEX IX_OtaGaleParvanaFeeHistory_ChangedAt
        ON dbo.OtaGaleParvanaFeeHistory(ChangedAt DESC, HistoryId DESC);

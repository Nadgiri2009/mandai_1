SET XACT_ABORT ON;
BEGIN TRANSACTION;

INSERT INTO dbo.Permissions (PermissionCode, PermissionName, IsActive)
SELECT v.PermissionCode, v.PermissionName, 1
FROM (VALUES
    ('Audit.View', 'View audit logs'),
    ('Rate.Manage', 'Manage receipt rates and GST'),
    ('MasterData.Manage', 'Manage customer and property master data'),
    ('Permission.Manage', 'Manage role permissions'),
    ('FieldConfiguration.Manage', 'Manage receipt field configuration'),
    ('Property.Sensitive.View', 'View sensitive Gale owner information'),
    ('Property.Sensitive.Manage', 'Manage sensitive Gale owner information')
) v(PermissionCode, PermissionName)
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.Permissions p WHERE p.PermissionCode = v.PermissionCode
);

INSERT INTO dbo.RolePermissions (RoleId, PermissionId)
SELECT r.RoleId, p.PermissionId
FROM dbo.Roles r
CROSS JOIN dbo.Permissions p
WHERE r.RoleName = 'SuperAdmin' AND p.IsActive = 1
  AND NOT EXISTS (
      SELECT 1 FROM dbo.RolePermissions rp
      WHERE rp.RoleId = r.RoleId AND rp.PermissionId = p.PermissionId
  );

INSERT INTO dbo.RolePermissions (RoleId, PermissionId)
SELECT r.RoleId, p.PermissionId
FROM dbo.Roles r
INNER JOIN dbo.Permissions p
  ON p.PermissionCode IN (
      'Market.View', 'Receipt.Create', 'Receipt.View', 'Receipt.Print',
      'Payment.Create', 'Payment.View'
  )
WHERE r.RoleName = 'Employee'
  AND NOT EXISTS (
      SELECT 1 FROM dbo.RolePermissions rp
      WHERE rp.RoleId = r.RoleId AND rp.PermissionId = p.PermissionId
  );

DELETE rp
FROM dbo.RolePermissions rp
INNER JOIN dbo.Roles r ON r.RoleId=rp.RoleId AND r.RoleName<>'SuperAdmin'
INNER JOIN dbo.Permissions p ON p.PermissionId=rp.PermissionId
WHERE p.PermissionCode='Permission.Manage';

IF OBJECT_ID('dbo.ReceiptFieldConfiguration', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.ReceiptFieldConfiguration (
        FieldKey            VARCHAR(50) NOT NULL PRIMARY KEY,
        FieldLabel          NVARCHAR(120) NOT NULL,
        FieldType           VARCHAR(20) NOT NULL,
        IsVisible           BIT NOT NULL CONSTRAINT DF_ReceiptFieldConfiguration_IsVisible DEFAULT (1),
        IsRequired          BIT NOT NULL CONSTRAINT DF_ReceiptFieldConfiguration_IsRequired DEFAULT (0),
        DisplayOrder        INT NOT NULL,
        ConditionFieldKey   VARCHAR(50) NULL,
        ConditionValue      NVARCHAR(120) NULL,
        IsSystemRequired    BIT NOT NULL CONSTRAINT DF_ReceiptFieldConfiguration_IsSystemRequired DEFAULT (0),
        ConfigVersion       INT NOT NULL CONSTRAINT DF_ReceiptFieldConfiguration_ConfigVersion DEFAULT (1),
        UpdatedAt           DATETIME2(0) NOT NULL CONSTRAINT DF_ReceiptFieldConfiguration_UpdatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy           INT NULL,
        CONSTRAINT CK_ReceiptFieldConfiguration_FieldType
            CHECK (FieldType IN ('Text','Phone','Money','Select','Date','ReadOnly','Multiline'))
    );
END;

INSERT INTO dbo.ReceiptFieldConfiguration
    (FieldKey, FieldLabel, FieldType, IsVisible, IsRequired, DisplayOrder,
     ConditionFieldKey, ConditionValue, IsSystemRequired)
SELECT v.FieldKey, v.FieldLabel, v.FieldType, v.IsVisible, v.IsRequired, v.DisplayOrder,
       v.ConditionFieldKey, v.ConditionValue, v.IsSystemRequired
FROM (VALUES
    ('PTNNumber', N'PTN Number', 'Text', 1, 1, 10, NULL, NULL, 1),
    ('Market', N'Market', 'Select', 1, 1, 20, NULL, NULL, 1),
    ('ReceiptType', N'Record Type', 'Select', 1, 1, 30, NULL, NULL, 1),
    ('Peth', N'Peth', 'Select', 1, 1, 40, NULL, NULL, 1),
    ('Zone', N'Zone', 'Select', 1, 0, 50, NULL, NULL, 0),
    ('SourceNumber', N'Property / Source Number', 'Text', 1, 1, 60, 'ReceiptType', N'GALE|OTA', 1),
    ('CustomerName', N'Customer Name', 'Text', 1, 1, 70, NULL, NULL, 1),
    ('CustomerMobile', N'Mobile Number', 'Phone', 1, 1, 80, NULL, NULL, 1),
    ('BusinessType', N'Business Type', 'Text', 1, 0, 90, NULL, NULL, 0),
    ('PropertyAddress', N'Address', 'Multiline', 1, 0, 100, NULL, NULL, 0),
    ('BaseAmount', N'Base / Rent Amount (INR)', 'Money', 1, 1, 110, NULL, NULL, 1),
    ('PaymentMode', N'Payment Mode', 'Select', 1, 1, 120, NULL, NULL, 1)
) v(FieldKey, FieldLabel, FieldType, IsVisible, IsRequired, DisplayOrder,
    ConditionFieldKey, ConditionValue, IsSystemRequired)
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.ReceiptFieldConfiguration c WHERE c.FieldKey = v.FieldKey
);

UPDATE dbo.ReceiptFieldConfiguration
SET ConditionFieldKey=NULL,ConditionValue=NULL
WHERE FieldKey='PTNNumber' AND ConditionValue=N'GALE|OTA';

UPDATE dbo.ReceiptFieldConfiguration
SET ConditionFieldKey='ReceiptType',ConditionValue=N'GALE|OTA|HAWKER'
WHERE FieldKey='SourceNumber' AND ConditionFieldKey='ReceiptType'
  AND ConditionValue=N'GALE|OTA';

UPDATE dbo.ReceiptFieldConfiguration
SET FieldLabel=N'Property / Source Number'
WHERE FieldKey='SourceNumber' AND FieldLabel=N'GALE / OTA Number';

COMMIT TRANSACTION;

DECLARE @AdminMobile VARCHAR(10) = '$(AdminMobile)';
DECLARE @AdminName NVARCHAR(150) = N'Initial Administrator';
DECLARE @SuperAdminRoleId INT = (SELECT RoleId FROM dbo.Roles WHERE RoleName = 'SuperAdmin');

IF LEN(@AdminMobile) <> 10 OR @AdminMobile LIKE '%[^0-9]%'
    THROW 50002, 'AdminMobile must contain exactly 10 digits.', 1;

IF NULLIF(LTRIM(RTRIM(@AdminName)), N'') IS NULL
    THROW 50003, 'AdminName is required.', 1;

IF @SuperAdminRoleId IS NULL
    THROW 50004, 'Run database/schema.sql before bootstrapping the administrator.', 1;

IF EXISTS (SELECT 1 FROM dbo.Users WHERE MobileNumber = @AdminMobile)
BEGIN
    UPDATE dbo.Users
    SET RoleId = @SuperAdminRoleId,
        FullName = @AdminName,
        IsActive = 1,
        UpdatedAt = SYSUTCDATETIME()
    WHERE MobileNumber = @AdminMobile;
END
ELSE
BEGIN
    INSERT INTO dbo.Users (EmployeeSerialNo, MobileNumber, PasswordHash, RoleId, FullName, IsActive)
    SELECT ISNULL(MAX(EmployeeSerialNo), 0) + 1,
        @AdminMobile,
        CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', CONVERT(VARCHAR(36), NEWID())), 2),
        @SuperAdminRoleId,
        @AdminName,
        1
    FROM dbo.Users WITH (TABLOCKX, HOLDLOCK);
END;

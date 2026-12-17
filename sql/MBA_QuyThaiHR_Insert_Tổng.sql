/*
    MBA_QuyThaiHR - INSERT DATA ONLY
    Based on IdentitySeeder.cs in the uploaded project MBA_QUYTHAIHR.zip
    Target: MBA_QUYTHAIHR_DB

    - Only INSERT statements; no CREATE/ALTER/DROP/DELETE.
    - Does not insert AspNetUsers/AspNetRoles. IdentitySeeder handles accounts and links
      UserId to existing employees when the application starts.
    - Safe to run repeatedly: each row is checked by its business key.
*/
USE [MBA_QUYTHAIHR_DB];
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    /* 1. DEPARTMENTS - same codes and names as IdentitySeeder.cs */
    IF NOT EXISTS (SELECT 1 FROM dbo.MBA_Departments WHERE DepartmentCode = N'HR')
        INSERT INTO dbo.MBA_Departments (DepartmentCode, DepartmentName, Description, IsActive, ManagerEmployeeId)
        VALUES (N'HR', N'Phong nhan su', N'Quan ly nhan su va hanh chinh', 1, NULL);

    IF NOT EXISTS (SELECT 1 FROM dbo.MBA_Departments WHERE DepartmentCode = N'ACC')
        INSERT INTO dbo.MBA_Departments (DepartmentCode, DepartmentName, Description, IsActive, ManagerEmployeeId)
        VALUES (N'ACC', N'Phong ke toan', N'Quan ly tai chinh va tien luong', 1, NULL);

    IF NOT EXISTS (SELECT 1 FROM dbo.MBA_Departments WHERE DepartmentCode = N'IT')
        INSERT INTO dbo.MBA_Departments (DepartmentCode, DepartmentName, Description, IsActive, ManagerEmployeeId)
        VALUES (N'IT', N'Phong cong nghe thong tin', N'Quan ly he thong cong nghe thong tin', 1, NULL);

    IF NOT EXISTS (SELECT 1 FROM dbo.MBA_Departments WHERE DepartmentCode = N'BUS')
        INSERT INTO dbo.MBA_Departments (DepartmentCode, DepartmentName, Description, IsActive, ManagerEmployeeId)
        VALUES (N'BUS', N'Phong kinh doanh', N'Quan ly hoat dong kinh doanh', 1, NULL);

    /* 2. POSITIONS - same codes and names as IdentitySeeder.cs */
    IF NOT EXISTS (SELECT 1 FROM dbo.MBA_Positions WHERE PositionCode = N'TP')
        INSERT INTO dbo.MBA_Positions (PositionCode, PositionName, Description, IsActive)
        VALUES (N'TP', N'Truong phong', N'Chuc vu truong phong', 1);

    IF NOT EXISTS (SELECT 1 FROM dbo.MBA_Positions WHERE PositionCode = N'PTP')
        INSERT INTO dbo.MBA_Positions (PositionCode, PositionName, Description, IsActive)
        VALUES (N'PTP', N'Pho phong', N'Chuc vu pho phong', 1);

    IF NOT EXISTS (SELECT 1 FROM dbo.MBA_Positions WHERE PositionCode = N'TK')
        INSERT INTO dbo.MBA_Positions (PositionCode, PositionName, Description, IsActive)
        VALUES (N'TK', N'Thu ky', N'Chuc vu thu ky', 1);

    IF NOT EXISTS (SELECT 1 FROM dbo.MBA_Positions WHERE PositionCode = N'NV')
        INSERT INTO dbo.MBA_Positions (PositionCode, PositionName, Description, IsActive)
        VALUES (N'NV', N'nhan vien', N'Chuc vu nhan vien', 1);

    /* 3. WORK SHIFTS - same codes and values as IdentitySeeder.cs */
    IF NOT EXISTS (SELECT 1 FROM dbo.MBA_WorkShifts WHERE ShiftCode = N'Ca_Sang')
        INSERT INTO dbo.MBA_WorkShifts
            (ShiftCode, ShiftName, StartTime, EndTime, BreakMinutes, LateGraceMinutes, EarlyLeaveGraceMinutes, IsOvernight, IsActive)
        VALUES (N'Ca_Sang', N'Ca Sang', '08:00:00', '12:00:00', 0, 5, 5, 0, 1);

    IF NOT EXISTS (SELECT 1 FROM dbo.MBA_WorkShifts WHERE ShiftCode = N'Ca_Chieu')
        INSERT INTO dbo.MBA_WorkShifts
            (ShiftCode, ShiftName, StartTime, EndTime, BreakMinutes, LateGraceMinutes, EarlyLeaveGraceMinutes, IsOvernight, IsActive)
        VALUES (N'Ca_Chieu', N'Ca Chieu', '13:00:00', '17:00:00', 0, 5, 5, 0, 1);

    IF NOT EXISTS (SELECT 1 FROM dbo.MBA_WorkShifts WHERE ShiftCode = N'Ca_Hanh_Chinh')
        INSERT INTO dbo.MBA_WorkShifts
            (ShiftCode, ShiftName, StartTime, EndTime, BreakMinutes, LateGraceMinutes, EarlyLeaveGraceMinutes, IsOvernight, IsActive)
        VALUES (N'Ca_Hanh_Chinh', N'Ca Hanh Chinh', '08:00:00', '17:00:00', 60, 5, 5, 0, 1);

    IF NOT EXISTS (SELECT 1 FROM dbo.MBA_WorkShifts WHERE ShiftCode = N'Ca_Dem')
        INSERT INTO dbo.MBA_WorkShifts
            (ShiftCode, ShiftName, StartTime, EndTime, BreakMinutes, LateGraceMinutes, EarlyLeaveGraceMinutes, IsOvernight, IsActive)
        VALUES (N'Ca_Dem', N'Ca Dem', '22:00:00', '06:00:00', 30, 5, 5, 0, 1);

    /* 4. EMPLOYEES - exact sample profiles from IdentitySeeder.cs.
       UserId stays NULL here; app IdentitySeeder will link the Identity accounts. */
    IF NOT EXISTS (SELECT 1 FROM dbo.MBA_Employees WHERE EmployeeCode = N'NV000')
        INSERT INTO dbo.MBA_Employees
            (EmployeeCode, FullName, DateOfBirth, Gender, Phone, Email, Address, HireDate, IsActive, UserId, DepartmentId, PositionId)
        SELECT N'NV000', N'Nguyen Van A', '1995-05-15', N' Nu', N'0987653421', N'testhr@quythai.local', N'Ha Noi', '2026-01-01', 1, NULL, d.DepartmentId, p.PositionId
        FROM dbo.MBA_Departments d CROSS JOIN dbo.MBA_Positions p
        WHERE d.DepartmentCode = N'HR' AND p.PositionCode = N'TP';

    IF NOT EXISTS (SELECT 1 FROM dbo.MBA_Employees WHERE EmployeeCode = N'NV001')
        INSERT INTO dbo.MBA_Employees
            (EmployeeCode, FullName, DateOfBirth, Gender, Phone, Email, Address, HireDate, IsActive, UserId, DepartmentId, PositionId)
        SELECT N'NV001', N'Nguyen Minh Anh', '1995-05-15', N' Nu', N'0987653421', N'mahr@quythai.local', N'Ha Noi', '2026-01-01', 1, NULL, d.DepartmentId, p.PositionId
        FROM dbo.MBA_Departments d CROSS JOIN dbo.MBA_Positions p
        WHERE d.DepartmentCode = N'HR' AND p.PositionCode = N'TP';

    IF NOT EXISTS (SELECT 1 FROM dbo.MBA_Employees WHERE EmployeeCode = N'NV002')
        INSERT INTO dbo.MBA_Employees
            (EmployeeCode, FullName, DateOfBirth, Gender, Phone, Email, Address, HireDate, IsActive, UserId, DepartmentId, PositionId)
        SELECT N'NV002', N'Tran Quoc Bao', '1995-05-15', N' Nam', N'0987653421', N'qbAccountant@quythai.local', N'Ha Noi', '2026-01-01', 1, NULL, d.DepartmentId, p.PositionId
        FROM dbo.MBA_Departments d CROSS JOIN dbo.MBA_Positions p
        WHERE d.DepartmentCode = N'ACC' AND p.PositionCode = N'NV';

    IF NOT EXISTS (SELECT 1 FROM dbo.MBA_Employees WHERE EmployeeCode = N'NV003')
        INSERT INTO dbo.MBA_Employees
            (EmployeeCode, FullName, DateOfBirth, Gender, Phone, Email, Address, HireDate, IsActive, UserId, DepartmentId, PositionId)
        SELECT N'NV003', N'Le Hoang Nam', '1995-05-15', N' Nam', N'0987653421', N'hgnemployee@quythai.local', N'Ha Noi', '2026-01-01', 1, NULL, d.DepartmentId, p.PositionId
        FROM dbo.MBA_Departments d CROSS JOIN dbo.MBA_Positions p
        WHERE d.DepartmentCode = N'IT' AND p.PositionCode = N'NV';

    IF NOT EXISTS (SELECT 1 FROM dbo.MBA_Employees WHERE EmployeeCode = N'NV004')
        INSERT INTO dbo.MBA_Employees
            (EmployeeCode, FullName, DateOfBirth, Gender, Phone, Email, Address, HireDate, IsActive, UserId, DepartmentId, PositionId)
        SELECT N'NV004', N'Pham Thu Ha', '1995-05-15', N' Nu', N'0987653421', N'thbus@quythai.local', N'Ha Noi', '2026-01-01', 1, NULL, d.DepartmentId, p.PositionId
        FROM dbo.MBA_Departments d CROSS JOIN dbo.MBA_Positions p
        WHERE d.DepartmentCode = N'BUS' AND p.PositionCode = N'NV';

    IF NOT EXISTS (SELECT 1 FROM dbo.MBA_Employees WHERE EmployeeCode = N'NV005')
        INSERT INTO dbo.MBA_Employees
            (EmployeeCode, FullName, DateOfBirth, Gender, Phone, Email, Address, HireDate, IsActive, UserId, DepartmentId, PositionId)
        SELECT N'NV005', N'Do Duc Huy', '1995-05-15', N' Nam', N'0987653421', N'dhbus@quythai.local', N'Ha Noi', '2026-01-01', 1, NULL, d.DepartmentId, p.PositionId
        FROM dbo.MBA_Departments d CROSS JOIN dbo.MBA_Positions p
        WHERE d.DepartmentCode = N'BUS' AND p.PositionCode = N'NV';

    IF NOT EXISTS (SELECT 1 FROM dbo.MBA_Employees WHERE EmployeeCode = N'NV006')
        INSERT INTO dbo.MBA_Employees
            (EmployeeCode, FullName, DateOfBirth, Gender, Phone, Email, Address, HireDate, IsActive, UserId, DepartmentId, PositionId)
        SELECT N'NV006', N'Vu Ngoc Mai', '1995-05-15', N' Nu', N'0987653421', N'nmhr@quythai.local', N'Ha Noi', '2026-01-01', 1, NULL, d.DepartmentId, p.PositionId
        FROM dbo.MBA_Departments d CROSS JOIN dbo.MBA_Positions p
        WHERE d.DepartmentCode = N'HR' AND p.PositionCode = N'NV';

    IF NOT EXISTS (SELECT 1 FROM dbo.MBA_Employees WHERE EmployeeCode = N'NV007')
        INSERT INTO dbo.MBA_Employees
            (EmployeeCode, FullName, DateOfBirth, Gender, Phone, Email, Address, HireDate, IsActive, UserId, DepartmentId, PositionId)
        SELECT N'NV007', N'Hoang Tuan Kiet', '1995-05-15', N' Nam', N'0987653421', N'tkaccountant@quythai.local', N'Ha Noi', '2026-01-01', 1, NULL, d.DepartmentId, p.PositionId
        FROM dbo.MBA_Departments d CROSS JOIN dbo.MBA_Positions p
        WHERE d.DepartmentCode = N'ACC' AND p.PositionCode = N'NV';

    IF NOT EXISTS (SELECT 1 FROM dbo.MBA_Employees WHERE EmployeeCode = N'NV008')
        INSERT INTO dbo.MBA_Employees
            (EmployeeCode, FullName, DateOfBirth, Gender, Phone, Email, Address, HireDate, IsActive, UserId, DepartmentId, PositionId)
        SELECT N'NV008', N'Nguyen Thao Vy', '1995-05-15', N' Nu', N'0987653421', N'tvit@quythai.local', N'Ha Noi', '2026-01-01', 1, NULL, d.DepartmentId, p.PositionId
        FROM dbo.MBA_Departments d CROSS JOIN dbo.MBA_Positions p
        WHERE d.DepartmentCode = N'IT' AND p.PositionCode = N'NV';

    /* 5. CONTRACTS - same contract values as IdentitySeeder.cs */
    IF NOT EXISTS (SELECT 1 FROM dbo.MBA_Contracts WHERE ContractNumber = N'HD-2026-NV000')
        INSERT INTO dbo.MBA_Contracts (ContractNumber, EmployeeId, ContractType, StartDate, EndDate, BaseSalary, Notes, IsActive, CreatedAt)
        SELECT N'HD-2026-NV000', EmployeeId, N'Xac dinh thoi han 12 thang', '2026-01-01', '2026-12-31', 2800000, N'Hop dong mau', 1, SYSUTCDATETIME() FROM dbo.MBA_Employees WHERE EmployeeCode=N'NV000';

    IF NOT EXISTS (SELECT 1 FROM dbo.MBA_Contracts WHERE ContractNumber = N'HD-2026-NV001')
        INSERT INTO dbo.MBA_Contracts (ContractNumber, EmployeeId, ContractType, StartDate, EndDate, BaseSalary, Notes, IsActive, CreatedAt)
        SELECT N'HD-2026-NV001', EmployeeId, N'Xac dinh thoi han 12 thang', '2026-01-01', '2026-12-31', 1800000, N'Hop dong mau', 1, SYSUTCDATETIME() FROM dbo.MBA_Employees WHERE EmployeeCode=N'NV001';

    IF NOT EXISTS (SELECT 1 FROM dbo.MBA_Contracts WHERE ContractNumber = N'HD-2026-NV002')
        INSERT INTO dbo.MBA_Contracts (ContractNumber, EmployeeId, ContractType, StartDate, EndDate, BaseSalary, Notes, IsActive, CreatedAt)
        SELECT N'HD-2026-NV002', EmployeeId, N'Xac dinh thoi han 12 thang', '2026-01-01', '2026-12-31', 1400000, N'Hop dong mau', 1, SYSUTCDATETIME() FROM dbo.MBA_Employees WHERE EmployeeCode=N'NV002';

    IF NOT EXISTS (SELECT 1 FROM dbo.MBA_Contracts WHERE ContractNumber = N'HD-2026-NV003')
        INSERT INTO dbo.MBA_Contracts (ContractNumber, EmployeeId, ContractType, StartDate, EndDate, BaseSalary, Notes, IsActive, CreatedAt)
        SELECT N'HD-2026-NV003', EmployeeId, N'Xac dinh thoi han 12 thang', '2026-01-01', '2026-12-31', 1600000, N'Hop dong mau', 1, SYSUTCDATETIME() FROM dbo.MBA_Employees WHERE EmployeeCode=N'NV003';

    IF NOT EXISTS (SELECT 1 FROM dbo.MBA_Contracts WHERE ContractNumber = N'HD-2026-NV004')
        INSERT INTO dbo.MBA_Contracts (ContractNumber, EmployeeId, ContractType, StartDate, EndDate, BaseSalary, Notes, IsActive, CreatedAt)
        SELECT N'HD-2026-NV004', EmployeeId, N'Xac dinh thoi han 12 thang', '2026-01-01', '2026-12-31', 1600000, N'Hop dong mau', 1, SYSUTCDATETIME() FROM dbo.MBA_Employees WHERE EmployeeCode=N'NV004';

    IF NOT EXISTS (SELECT 1 FROM dbo.MBA_Contracts WHERE ContractNumber = N'HD-2026-NV005')
        INSERT INTO dbo.MBA_Contracts (ContractNumber, EmployeeId, ContractType, StartDate, EndDate, BaseSalary, Notes, IsActive, CreatedAt)
        SELECT N'HD-2026-NV005', EmployeeId, N'Xac dinh thoi han 12 thang', '2026-01-01', '2026-12-31', 1500000, N'Hop dong mau', 1, SYSUTCDATETIME() FROM dbo.MBA_Employees WHERE EmployeeCode=N'NV005';

    IF NOT EXISTS (SELECT 1 FROM dbo.MBA_Contracts WHERE ContractNumber = N'HD-2026-NV006')
        INSERT INTO dbo.MBA_Contracts (ContractNumber, EmployeeId, ContractType, StartDate, EndDate, BaseSalary, Notes, IsActive, CreatedAt)
        SELECT N'HD-2026-NV006', EmployeeId, N'Xac dinh thoi han 12 thang', '2026-01-01', '2026-12-31', 1600000, N'Hop dong mau', 1, SYSUTCDATETIME() FROM dbo.MBA_Employees WHERE EmployeeCode=N'NV006';

    IF NOT EXISTS (SELECT 1 FROM dbo.MBA_Contracts WHERE ContractNumber = N'HD-2026-NV007')
        INSERT INTO dbo.MBA_Contracts (ContractNumber, EmployeeId, ContractType, StartDate, EndDate, BaseSalary, Notes, IsActive, CreatedAt)
        SELECT N'HD-2026-NV007', EmployeeId, N'Xac dinh thoi han 12 thang', '2026-01-01', '2026-12-31', 1500000, N'Hop dong mau', 1, SYSUTCDATETIME() FROM dbo.MBA_Employees WHERE EmployeeCode=N'NV007';

    IF NOT EXISTS (SELECT 1 FROM dbo.MBA_Contracts WHERE ContractNumber = N'HD-2026-NV008')
        INSERT INTO dbo.MBA_Contracts (ContractNumber, EmployeeId, ContractType, StartDate, EndDate, BaseSalary, Notes, IsActive, CreatedAt)
        SELECT N'HD-2026-NV008', EmployeeId, N'Xac dinh thoi han 12 thang', '2026-01-01', '2026-12-31', 2000000, N'Hop dong mau', 1, SYSUTCDATETIME() FROM dbo.MBA_Employees WHERE EmployeeCode=N'NV008';

    /* 6. SALARY STRUCTURES - same amounts and effective date as IdentitySeeder.cs */
    IF NOT EXISTS (SELECT 1 FROM dbo.MBA_SalaryStructures s JOIN dbo.MBA_Employees e ON e.EmployeeId=s.EmployeeId WHERE e.EmployeeCode=N'NV000' AND s.EffectiveFrom='2026-01-01')
        INSERT INTO dbo.MBA_SalaryStructures (EmployeeId, BaseSalary, Allowances, EffectiveFrom, EffectiveTo, IsActive, Notes, CreatedAt)
        SELECT EmployeeId, 2800000, 4000000, '2026-01-01', NULL, 1, N'Cau truc luong mau', SYSUTCDATETIME() FROM dbo.MBA_Employees WHERE EmployeeCode=N'NV000';

    IF NOT EXISTS (SELECT 1 FROM dbo.MBA_SalaryStructures s JOIN dbo.MBA_Employees e ON e.EmployeeId=s.EmployeeId WHERE e.EmployeeCode=N'NV001' AND s.EffectiveFrom='2026-01-01')
        INSERT INTO dbo.MBA_SalaryStructures (EmployeeId, BaseSalary, Allowances, EffectiveFrom, EffectiveTo, IsActive, Notes, CreatedAt)
        SELECT EmployeeId, 1800000, 3000000, '2026-01-01', NULL, 1, N'Cau truc luong mau', SYSUTCDATETIME() FROM dbo.MBA_Employees WHERE EmployeeCode=N'NV001';

    IF NOT EXISTS (SELECT 1 FROM dbo.MBA_SalaryStructures s JOIN dbo.MBA_Employees e ON e.EmployeeId=s.EmployeeId WHERE e.EmployeeCode=N'NV002' AND s.EffectiveFrom='2026-01-01')
        INSERT INTO dbo.MBA_SalaryStructures (EmployeeId, BaseSalary, Allowances, EffectiveFrom, EffectiveTo, IsActive, Notes, CreatedAt)
        SELECT EmployeeId, 1400000, 2000000, '2026-01-01', NULL, 1, N'Cau truc luong mau', SYSUTCDATETIME() FROM dbo.MBA_Employees WHERE EmployeeCode=N'NV002';

    IF NOT EXISTS (SELECT 1 FROM dbo.MBA_SalaryStructures s JOIN dbo.MBA_Employees e ON e.EmployeeId=s.EmployeeId WHERE e.EmployeeCode=N'NV003' AND s.EffectiveFrom='2026-01-01')
        INSERT INTO dbo.MBA_SalaryStructures (EmployeeId, BaseSalary, Allowances, EffectiveFrom, EffectiveTo, IsActive, Notes, CreatedAt)
        SELECT EmployeeId, 1600000, 1500000, '2026-01-01', NULL, 1, N'Cau truc luong mau', SYSUTCDATETIME() FROM dbo.MBA_Employees WHERE EmployeeCode=N'NV003';

    IF NOT EXISTS (SELECT 1 FROM dbo.MBA_SalaryStructures s JOIN dbo.MBA_Employees e ON e.EmployeeId=s.EmployeeId WHERE e.EmployeeCode=N'NV004' AND s.EffectiveFrom='2026-01-01')
        INSERT INTO dbo.MBA_SalaryStructures (EmployeeId, BaseSalary, Allowances, EffectiveFrom, EffectiveTo, IsActive, Notes, CreatedAt)
        SELECT EmployeeId, 1600000, 1000000, '2026-01-01', NULL, 1, N'Cau truc luong mau', SYSUTCDATETIME() FROM dbo.MBA_Employees WHERE EmployeeCode=N'NV004';

    IF NOT EXISTS (SELECT 1 FROM dbo.MBA_SalaryStructures s JOIN dbo.MBA_Employees e ON e.EmployeeId=s.EmployeeId WHERE e.EmployeeCode=N'NV005' AND s.EffectiveFrom='2026-01-01')
        INSERT INTO dbo.MBA_SalaryStructures (EmployeeId, BaseSalary, Allowances, EffectiveFrom, EffectiveTo, IsActive, Notes, CreatedAt)
        SELECT EmployeeId, 1500000, 2000000, '2026-01-01', NULL, 1, N'Cau truc luong mau', SYSUTCDATETIME() FROM dbo.MBA_Employees WHERE EmployeeCode=N'NV005';

    IF NOT EXISTS (SELECT 1 FROM dbo.MBA_SalaryStructures s JOIN dbo.MBA_Employees e ON e.EmployeeId=s.EmployeeId WHERE e.EmployeeCode=N'NV006' AND s.EffectiveFrom='2026-01-01')
        INSERT INTO dbo.MBA_SalaryStructures (EmployeeId, BaseSalary, Allowances, EffectiveFrom, EffectiveTo, IsActive, Notes, CreatedAt)
        SELECT EmployeeId, 1600000, 1000000, '2026-01-01', NULL, 1, N'Cau truc luong mau', SYSUTCDATETIME() FROM dbo.MBA_Employees WHERE EmployeeCode=N'NV006';

    IF NOT EXISTS (SELECT 1 FROM dbo.MBA_SalaryStructures s JOIN dbo.MBA_Employees e ON e.EmployeeId=s.EmployeeId WHERE e.EmployeeCode=N'NV007' AND s.EffectiveFrom='2026-01-01')
        INSERT INTO dbo.MBA_SalaryStructures (EmployeeId, BaseSalary, Allowances, EffectiveFrom, EffectiveTo, IsActive, Notes, CreatedAt)
        SELECT EmployeeId, 1500000, 1000000, '2026-01-01', NULL, 1, N'Cau truc luong mau', SYSUTCDATETIME() FROM dbo.MBA_Employees WHERE EmployeeCode=N'NV007';

    IF NOT EXISTS (SELECT 1 FROM dbo.MBA_SalaryStructures s JOIN dbo.MBA_Employees e ON e.EmployeeId=s.EmployeeId WHERE e.EmployeeCode=N'NV008' AND s.EffectiveFrom='2026-01-01')
        INSERT INTO dbo.MBA_SalaryStructures (EmployeeId, BaseSalary, Allowances, EffectiveFrom, EffectiveTo, IsActive, Notes, CreatedAt)
        SELECT EmployeeId, 2000000, 4000000, '2026-01-01', NULL, 1, N'Cau truc luong mau', SYSUTCDATETIME() FROM dbo.MBA_Employees WHERE EmployeeCode=N'NV008';

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO

/* Verify inserted rows */
SELECT DepartmentCode, DepartmentName FROM dbo.MBA_Departments WHERE DepartmentCode IN (N'HR',N'ACC',N'IT',N'BUS') ORDER BY DepartmentCode;
SELECT PositionCode, PositionName FROM dbo.MBA_Positions WHERE PositionCode IN (N'TP',N'PTP',N'TK',N'NV') ORDER BY PositionCode;
SELECT EmployeeCode, FullName, Email, DepartmentId, PositionId FROM dbo.MBA_Employees WHERE EmployeeCode BETWEEN N'NV000' AND N'NV008' ORDER BY EmployeeCode;
SELECT ContractNumber, EmployeeId, BaseSalary FROM dbo.MBA_Contracts WHERE ContractNumber LIKE N'HD-2026-NV%' ORDER BY ContractNumber;
SELECT EmployeeId, BaseSalary, Allowances, EffectiveFrom FROM dbo.MBA_SalaryStructures WHERE EffectiveFrom='2026-01-01' ORDER BY EmployeeId;
GO

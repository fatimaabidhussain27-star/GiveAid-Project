-- Run this in SSMS (connected to .\SQLEXPRESS) if EProjectDb was left half-created or "stuck",
-- e.g. after a "Connection Timeout Expired" while the site was first starting.
USE master;
GO
IF DB_ID(N'EProjectDb') IS NOT NULL
BEGIN
    ALTER DATABASE [EProjectDb] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;   -- kicks out any hanging connections
    DROP DATABASE [EProjectDb];
END
GO
-- The site recreates and re-seeds EProjectDb automatically on the next start.

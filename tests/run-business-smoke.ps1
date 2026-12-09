param([string]$Container = 'quanlydien-db-sqlserver-1', [int]$Port = 14333)
$ErrorActionPreference = 'Stop'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$root = Split-Path $PSScriptRoot -Parent
$db = 'QuanLyDien_Smoke_' + [Guid]::NewGuid().ToString('N')
function Invoke-TestSql([string]$sql) {
    $sql | docker exec -i $Container /bin/bash -lc 'export SQLCMDPASSWORD="$MSSQL_SA_PASSWORD"; exec /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -f 65001'
    if ($LASTEXITCODE -ne 0) { throw 'SQL test setup failed.' }
}
$previousConnection = $env:QUANLYDIEN_CONNECTION_STRING
$created = $false
$loginCreated = $false
$password = [Guid]::NewGuid().ToString('N') + 'aA1!'
try {
    Invoke-TestSql "CREATE DATABASE [$db];"
    $created = $true
    foreach ($file in @('schema.sql', 'tariff-group-migration.sql', 'seed.sql')) {
        $sql = Get-Content -LiteralPath (Join-Path $root "database/$file") -Raw -Encoding utf8
        Invoke-TestSql ($sql.Replace('[QuanLyDien]', "[$db]").Replace("N'QuanLyDien'", "N'$db'"))
    }
    Invoke-TestSql "CREATE LOGIN [$db] WITH PASSWORD = '$password', CHECK_POLICY = OFF;"
    $loginCreated = $true
    Invoke-TestSql "USE [$db]; CREATE USER [quanlydien_app] FOR LOGIN [$db]; GRANT SELECT ON dbo.NGUOI_DUNG TO [quanlydien_app];"
    foreach ($file in @('phase2-permissions.sql', 'phase3.sql', 'phase4-accounts.sql', 'phase5-invoice-info.sql', 'phase6-admin.sql')) {
        $sql = Get-Content -LiteralPath (Join-Path $root "database/$file") -Raw -Encoding utf8
        Invoke-TestSql ($sql.Replace('[QuanLyDien]', "[$db]"))
    }
    $env:QUANLYDIEN_CONNECTION_STRING = "Server=tcp:127.0.0.1,$Port;Database=$db;User ID=$db;Password=$password;Encrypt=True;TrustServerCertificate=True"
    dotnet run --project (Join-Path $PSScriptRoot 'BusinessSmoke.csproj') --disable-build-servers
    if ($LASTEXITCODE -ne 0) { throw 'Business smoke tests failed.' }
}
finally {
    $env:QUANLYDIEN_CONNECTION_STRING = $previousConnection
    if ($created) {
        Invoke-TestSql "USE master; ALTER DATABASE [$db] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$db];"
    }
    if ($loginCreated) { Invoke-TestSql "DROP LOGIN [$db];" }
}

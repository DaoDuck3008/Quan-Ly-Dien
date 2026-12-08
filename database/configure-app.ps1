param([ValidateRange(1,65535)][int]$Port = 14333)

$ErrorActionPreference = 'Stop'
$project = Join-Path (Split-Path -Parent $PSScriptRoot) 'QuanLyDien'
$localFile = Join-Path $project 'connection.local.txt'
if (Test-Path -LiteralPath $localFile) {
    Write-Output 'App connection is already configured.'
    return
}
$null = Get-Command sqlcmd -ErrorAction Stop
$saPassword = $env:MSSQL_SA_PASSWORD ?? 'QuanLyDien@123456'
$password = '123456'
$oldPassword = $env:SQLCMDPASSWORD
$env:SQLCMDPASSWORD = $saPassword
try {
    @"
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF SUSER_ID(N'quanlydien_app') IS NOT NULL
    THROW 51012, N'Login quanlydien_app already exists. Use its current credentials for the app.', 1;
BEGIN TRANSACTION;
CREATE LOGIN [quanlydien_app] WITH PASSWORD = '$password', DEFAULT_DATABASE = [QuanLyDien], CHECK_POLICY = OFF;
CREATE USER [quanlydien_app] FOR LOGIN [quanlydien_app];
GRANT SELECT ON dbo.NGUOI_DUNG TO [quanlydien_app];
COMMIT;
"@ | sqlcmd -S "tcp:127.0.0.1,$Port" -U sa -C -d QuanLyDien -b -l 5
    if ($LASTEXITCODE -ne 0) { throw 'Could not configure the app login.' }
    [IO.File]::WriteAllText($localFile, "Server=tcp:127.0.0.1,$Port;Database=QuanLyDien;User ID=quanlydien_app;Password=$password;Encrypt=True;TrustServerCertificate=True;Connect Timeout=5")
    Write-Output 'Configured the app with a read-only SQL login for authentication.'
} finally {
    $env:SQLCMDPASSWORD = $oldPassword
}

param(
    [Parameter(Mandatory=$true)]
    [string]$ConnectionString,

    [Parameter(Mandatory=$true)]
    [string]$ScriptPath
)

Write-Host "Executing database migration script..."

try {
    $result = Invoke-Sqlcmd `
        -ConnectionString $ConnectionString `
        -InputFile $ScriptPath `
        -QueryTimeout 300 `
        -ErrorAction Stop

    Write-Host "Migration completed successfully."
}
catch {
    Write-Error "Migration failed: $_"
    exit 1
}

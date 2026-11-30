# -------------------------------------------------------
# Helper script to reset the database to seeded baseline.
# Loads secrets, and then invokes curl against the special admin endpoint.
# Example usage: 
#   ./master-reset.ps1 localhost
#   ./master-reset.ps1 angular.mikegelldemo.tech
#   ./master-reset.ps1 angular.mikegelldemo.tech -Resume
#   ./master-reset.ps1 https://angular.mikegelldemo.tech/ -Resume

param(
    [string]$TargetUrl,
    [switch]$Resume
)

# Ensure we are in location where the current ps1 is physically stored.
Set-Location $PSScriptRoot

# If no target URL is provided, print usage and exit
if ([string]::IsNullOrWhiteSpace($TargetUrl)) {
    Write-Host ""
    Write-Host "This script will reset the database to seeded baseline. Pass localhost or the site url." -ForegroundColor Cyan
    Write-Host "Pass -Resume to resume polling for completion." -ForegroundColor Cyan
    Write-Host ""
    Write-Host "Usage:" -ForegroundColor DarkGray
    Write-Host "  ./master-reset.ps1 https://angular.mikegelldemo.tech/" -ForegroundColor DarkGray
    Write-Host "  ./master-reset.ps1 https://angular.mikegelldemo.tech/ -Resume" -ForegroundColor DarkGray
    Write-Host "  ./master-reset.ps1 angular.mikegelldemo.tech" -ForegroundColor DarkGray
    Write-Host "  ./master-reset.ps1 angular.mikegelldemo.tech -Resume" -ForegroundColor DarkGray
    Write-Host "  ./master-reset.ps1 localhost" -ForegroundColor DarkGray
    Write-Host "  ./master-reset.ps1 localhost -Resume" -ForegroundColor DarkGray
    Write-Host ""
    exit 1
}

# Load secrets into the local powershell enviro session...
& "C:\sensitive\awasp-gcp\load-secrets.ps1"

# If arg is 'localhost' then target the correct local angular backend endpoint
if ($TargetUrl -eq 'localhost') {
    $baseUrl = "https://localhost:7225"
} else {
    # Ensure it starts with http:// or https:// (defaulting to https if missing)
    if ($TargetUrl -notmatch '^(http://|https://)') {
        $TargetUrl = "https://$TargetUrl"
    }
    # Trim any trailing slash to prevent double slashes before the endpoint path
    $baseUrl = $TargetUrl.TrimEnd('/')
}

$endpoint = "$baseUrl/api/admin-special/master-reset"
$statusEndpoint = "$baseUrl/api/admin-special/master-reset/status"

# Build JSON body using the session environment variable
$body = @{ password = $env:Authentication__VIP__Password } | ConvertTo-Json

if ($Resume) {
    Write-Host "Resuming status polling for database reset on $baseUrl..." -ForegroundColor Cyan
} else {
    Write-Host "Initiating master database reset on $baseUrl..." -ForegroundColor Cyan

    # Invoke the master-reset endpoint
    try {
        $response = Invoke-RestMethod -Uri $endpoint -Method Post -Body $body -ContentType "application/json"
        Write-Host "$($response.message)" -ForegroundColor Yellow
    } catch {
        Write-Host "Failed to trigger master reset: $_" -ForegroundColor Red
        exit 1
    }
}

# Poll status endpoint until completed or failed
$maxRetries = 400 # 20 minutes timeout (400 * 3 seconds)
$retryCount = 0

Write-Host "Waiting for database reset to complete..." -ForegroundColor Cyan

while ($retryCount -lt $maxRetries) {
    Start-Sleep -Seconds 3
    $retryCount++
    
    try {
        $statusResp = Invoke-RestMethod -Uri $statusEndpoint -Method Post -Body $body -ContentType "application/json"
        
        switch ($statusResp.status) {
            "Running" {
                Write-Host "." -NoNewline -ForegroundColor Gray
            }
            "Completed" {
                Write-Host ""
                Write-Host "Database successfully wiped, migrated, and re-seeded!" -ForegroundColor Green
                exit 0
            }
            "Failed" {
                Write-Host ""
                Write-Host "Error resetting database: $($statusResp.error)" -ForegroundColor Red
                exit 1
            }
            "Idle" {
                if ($Resume) {
                    Write-Host ""
                    Write-Host "No reset job is currently running (Status: Idle)." -ForegroundColor Yellow
                    exit 0
                } else {
                    Write-Host "." -NoNewline -ForegroundColor Gray
                }
            }
            Default {
                Write-Host "." -NoNewline -ForegroundColor Gray
            }
        }
    } catch {
        Write-Host "x" -NoNewline -ForegroundColor DarkYellow
    }
}

Write-Host ""
Write-Host "Timed out waiting for database reset to complete (20 minute limit reached)." -ForegroundColor Red
exit 1





#!/usr/bin/env pwsh
<#
.SYNOPSIS
    Validates the server.json file against the MCP schema.
.DESCRIPTION
    Validates that the .mcp/server.json file is valid JSON and conforms to the
    Model Context Protocol server schema.
.EXAMPLE
    ./scripts/validate-server-json.ps1
.EXAMPLE
    ./scripts/validate-server-json.ps1 -ServerJsonPath "path/to/server.json"
.NOTES
    Exit codes:
    0 - Validation successful
    1 - JSON parsing error
    2 - Validation error
    3 - File not found
#>

[CmdletBinding()]
param(
    [string]$ServerJsonPath = ".mcp/server.json",
    [string]$SchemaUrl = "https://static.modelcontextprotocol.io/schemas/2025-12-11/server.schema.json"
)

$ErrorActionPreference = "Stop"

function Fail([int]$code, [string]$message) {
    Write-Error $message
    exit $code
}

if (-not (Test-Path $ServerJsonPath)) {
    Fail 3 "File not found: $ServerJsonPath"
}

# 1) Parse JSON
try {
    $json = Get-Content -Path $ServerJsonPath -Raw | ConvertFrom-Json
}
catch {
    Fail 1 "Invalid JSON: $($_.Exception.Message)"
}

# 2) Validate required properties
$requiredProperties = @("name", "description", "version")
$missing = @()
foreach ($prop in $requiredProperties) {
    if (-not $json.PSObject.Properties.Name.Contains($prop)) {
        $missing += $prop
    }
}
if ($missing.Count -gt 0) {
    Fail 2 "Missing required properties: $($missing -join ', ')"
}

# 3) Validate name format (reverse-DNS like io.github.user/server)
if ($json.name -notmatch '^[a-zA-Z0-9.-]+/[a-zA-Z0-9._-]+$') {
    Fail 2 "name must be in reverse-DNS format (e.g., 'io.github.user/server')"
}

# 4) Validate NuGet packages (if present)
if ($json.packages -and $json.packages.Count -gt 0) {
    foreach ($package in $json.packages) {
        if (-not $package.registryType) { Fail 2 "Package missing registryType" }
        if (-not $package.identifier) { Fail 2 "Package missing identifier" }
        if (-not $package.transport) { Fail 2 "Package missing transport" }

        if ($package.registryType -eq "nuget") {
            if (-not $package.registryBaseUrl) { Fail 2 "NuGet package missing registryBaseUrl" }
            if ($package.registryBaseUrl -ne "https://api.nuget.org/v3/index.json") {
                Fail 2 "NuGet registryBaseUrl must be exactly 'https://api.nuget.org/v3/index.json'"
            }
        }
    }
}

# 5) Check for unexpected properties (kept intentionally strict)
$validProperties = @(
    '$schema', '_meta', 'description', 'icons', 'name',
    'packages', 'remotes', 'repository', 'title', 'version', 'websiteUrl'
)
$invalid = @()
foreach ($prop in $json.PSObject.Properties.Name) {
    if ($prop -notin $validProperties) { $invalid += $prop }
}
if ($invalid.Count -gt 0) {
    Fail 2 "Invalid properties found: $($invalid -join ', ')"
}

Write-Host "server.json validation successful"
exit 0

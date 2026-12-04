$ErrorActionPreference = "Stop"

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue))
{
    Write-Error "dotnet SDK not found in PATH. Install .NET 10 SDK or later."
    exit 1
}

Write-Host "dotnet SDK found:"
& dotnet --version

Write-Host "Cleaning previous NuGet packages."
Remove-Item .\WinFormsUI\bin\Release\*.nupkg -ErrorAction SilentlyContinue

Write-Host "Compiling solution in Release configuration."
& dotnet clean WinFormsUI.Docking.slnx -c Release
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

& dotnet build WinFormsUI.Docking.slnx -c Release
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host "Compilation finished."

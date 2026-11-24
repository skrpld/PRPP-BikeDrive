param([switch]$Check)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    if (!(Test-Path $compiler)) {
        $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
    }
    $null = New-Item -ItemType Directory -Force bin
    $options = @('/nologo', '/target:winexe', '/optimize+', '/codepage:65001', '/platform:anycpu',
        '/reference:System.Data.dll', '/reference:System.Drawing.dll', '/reference:System.Windows.Forms.dll',
        '/resource:Data\initial.db,initial.db', '/win32icon:Images\icon.ico', '/out:bin\BikeDrive.exe')
    foreach ($image in Get-ChildItem Images -File | Where-Object Extension -ne '.ico') {
        $options += "/resource:$($image.FullName),$($image.Name)"
    }
    $sources = @(Get-ChildItem *.cs | ForEach-Object FullName)
    if ($Check) {
        $options = @($options | Where-Object { $_ -notlike '/target:*' -and $_ -notlike '/out:*' })
        $options += '/target:exe', '/main:Smoke', '/out:bin\Smoke.exe'
        $sources += (Resolve-Path 'Checks\Smoke.cs').Path
    }
    & $compiler @options @sources
    if ($LASTEXITCODE -ne 0) { throw 'Ошибка сборки.' }
    if ($Check) {
        & .\bin\Smoke.exe
        if ($LASTEXITCODE -ne 0) { throw 'Ошибка проверки.' }
    }
} finally {
    Pop-Location
}

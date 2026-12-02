param([string]$OfficialZip)
$ErrorActionPreference='Stop'
Push-Location (Split-Path $PSScriptRoot)
try {
    & ./build.ps1
    $compiler=Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
    & $compiler /nologo /codepage:65001 /platform:x64 /out:dist\Checks.exe /main:InstallChecks /resource:payload\MouseAimFix.zip,MouseAimFix.zip /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:System.Web.Extensions.dll /r:Microsoft.CSharp.dll installer\Install.cs installer\Setup.cs tools\InstallChecks.cs
    if ($LASTEXITCODE) {throw 'Falha ao compilar o teste'}
    $parent=(Resolve-Path dist).Path
    $root=[IO.Path]::GetFullPath((Join-Path $parent ('mouseaim-check-'+[guid]::NewGuid().ToString('N'))))
    try {
        $extra = @()
        if ($OfficialZip) { $extra += (Resolve-Path -LiteralPath $OfficialZip).Path }
        & ./dist/Checks.exe $root (Resolve-Path ./dist/Instalar-Mira.exe).Path @extra
        if ($LASTEXITCODE) {throw 'Falha na instalação de teste'}
    } finally {
        if ([IO.Path]::GetDirectoryName($root) -eq $parent -and [IO.Path]::GetFileName($root) -match '^mouseaim-check-[a-f0-9]{32}$' -and (Test-Path -LiteralPath $root)) {
            Remove-Item -LiteralPath $root -Recurse -Force
        }
    }
} finally { Pop-Location }

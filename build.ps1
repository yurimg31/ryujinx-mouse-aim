$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $null = New-Item -ItemType Directory -Force dist
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
    & $compiler /nologo /codepage:65001 /optimize+ /platform:x64 /target:winexe /out:dist\Instalar-Mira.exe /resource:payload\MouseAimFix.zip,MouseAimFix.zip /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:System.Web.Extensions.dll /r:Microsoft.CSharp.dll installer\Install.cs installer\Setup.cs
    if ($LASTEXITCODE) { throw 'Falha ao compilar o instalador.' }
}
finally { Pop-Location }

param([Parameter(Mandatory)][string]$Tag)
$ErrorActionPreference='Stop'
Push-Location (Split-Path $PSScriptRoot)
try {
    & ./tools/test.ps1
    gh release create $Tag dist/Instalar-Mira.exe payload/MouseAimFix.zip --repo yurimg31/ryujinx-mouse-aim --verify-tag --title "Mira com Mouse $Tag" --generate-notes
    if ($LASTEXITCODE) { throw 'Falha na publicação da release.' }
} finally { Pop-Location }

[CmdletBinding()]
param([switch]$Test, [string]$Preview)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    if (!(Test-Path "$framework\csc.exe")) {
        $framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319'
    }
    if (!(Test-Path "$framework\csc.exe")) { throw 'Install Microsoft .NET Framework 4.8 first.' }
    New-Item -ItemType Directory -Path bin -Force | Out-Null
    $common = @('/nologo','/optimize+','/platform:anycpu','/codepage:65001','/warnaserror+',
        '/r:System.Xaml.dll',"/r:$framework\WPF\PresentationCore.dll",
        "/r:$framework\WPF\PresentationFramework.dll","/r:$framework\WPF\WindowsBase.dll")
    # WPF resolves bundled typefaces from the assembly's generated resource stream.
    $font = [IO.File]::OpenRead((Join-Path $PSScriptRoot 'fonts\Cinzel.ttf'))
    $sinhala = [IO.File]::OpenRead((Join-Path $PSScriptRoot 'fonts\NotoSerifSinhala.ttf'))
    $writer = [Resources.ResourceWriter]::new((Join-Path $PSScriptRoot 'bin\DishGuide.g.resources'))
    try {
        $writer.AddResource('fonts/cinzel.ttf', $font, $true)
        $writer.AddResource('fonts/notoserifsinhala.ttf', $sinhala, $true)
        $writer.Generate()
    } finally {
        $writer.Dispose()
        $font.Dispose()
        $sinhala.Dispose()
    }
    $options = $common + @('/resource:bin\DishGuide.g.resources,DishGuide.g.resources',
        '/resource:fonts\OFL-Sinhala.txt,NotoSerifSinhala-OFL.txt',
        '/resource:fonts\OFL.txt,Cinzel-OFL.txt','/resource:src\Main.xaml,Main.xaml','/resource:src\WMM2025.COF,WMM2025.COF',
        '/resource:src\Guide.xaml,Guide.xaml','/resource:src\Map.xaml,Map.xaml','/r:System.Net.Http.dll',
        'src\App.cs','src\Ui.cs','src\Graphics.cs','src\Pointing.cs','src\Map.cs')
    & "$framework\csc.exe" /target:winexe /win32icon:src\DishGuide.ico /win32manifest:src\app.manifest /out:bin\DishGuide.exe @options
    if ($LASTEXITCODE -ne 0) { throw 'Compilation failed.' }
    if ($Test) {
        & "$framework\csc.exe" /target:exe /out:bin\Tests.exe @common /r:bin\DishGuide.exe tests\Tests.cs
        if ($LASTEXITCODE -ne 0) { throw 'Test compilation failed.' }
        & .\bin\Tests.exe "$Preview"
        if ($LASTEXITCODE -ne 0) { throw 'Tests failed.' }
    }
    Write-Output "Built $PSScriptRoot\bin\DishGuide.exe"
} finally {
    Pop-Location
}


param(
    [Parameter(Mandatory = $true)]
    [string] $GamePath,
    [string] $OutputDirectory = (Join-Path $PSScriptRoot 'build')
)

$ErrorActionPreference = 'Stop'
$game = (Resolve-Path -LiteralPath $GamePath).Path
$output = [IO.Path]::GetFullPath($OutputDirectory)
[void][IO.Directory]::CreateDirectory($output)
$managed = Join-Path $game 'CloverPit_Data\Managed'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'

$payload = Join-Path $output 'locale.gz'
& python.exe (Join-Path $PSScriptRoot 'build_locale.py') --game $game --output $payload
if ($LASTEXITCODE -ne 0) { throw 'Polish locale payload build failed.' }

$module = Join-Path $output 'CloverPit.Polish.dll'
$moduleOptions = @('/nologo', '/noconfig', '/nostdlib', '/optimize+', '/target:library', '/codepage:65001',
    "/resource:$payload,locale.gz", "/out:$module")
$moduleOptions += @('mscorlib', 'netstandard', 'System', 'System.Core', 'System.IO.Compression',
    'Assembly-CSharp', 'Unity.TextMeshPro', 'UnityEngine.CoreModule', 'UnityEngine.TextCoreFontEngineModule',
    'UnityEngine.TextCoreTextEngineModule', 'UnityEngine.TextRenderingModule', 'UnityEngine.UI', 'UnityEngine.ImageConversionModule',
    'UnityEngine.UIModule') | ForEach-Object { "/reference:$(Join-Path $managed "$_.dll")" }
& $compiler @moduleOptions (Join-Path $PSScriptRoot 'Locale.cs') (Join-Path $PSScriptRoot 'TextureEdit.cs') (Join-Path $PSScriptRoot 'TextLayout.cs') (Join-Path $PSScriptRoot 'ChaosSticker.cs')
if ($LASTEXITCODE -ne 0) { throw 'Unity module compilation failed.' }

$exe = Join-Path $output 'CloverPit-PL.exe'
$sticker = Join-Path $PSScriptRoot 'assets\chaos.png'
$font = Join-Path $PSScriptRoot 'assets\BebasNeue-Regular.ttf'
$fontNotice = Join-Path $PSScriptRoot 'assets\BebasNeue-OFL.txt'
$installerOptions = @('/nologo', '/optimize+', '/target:winexe', '/codepage:65001', '/reference:System.Windows.Forms.dll',
    '/reference:System.Drawing.dll', '/reference:System.Web.Extensions.dll', "/resource:$module,CloverPit.Polish.dll",
    "/resource:$sticker,CloverPit-PL-chaos.png", "/resource:$font,CloverPit-PL-BebasNeue.ttf",
    "/resource:$fontNotice,CloverPit-PL-Font-OFL.txt", "/out:$exe")
& $compiler @installerOptions (Join-Path $PSScriptRoot 'Installer.cs') (Join-Path $PSScriptRoot 'UnityRegistration.cs')
if ($LASTEXITCODE -ne 0) { throw 'Polish installer compilation failed.' }

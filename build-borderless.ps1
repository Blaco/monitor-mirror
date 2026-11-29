$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$src = Join-Path $PSScriptRoot 'vendor\borderless-gaming'
$vswhere = Join-Path ([Environment]::GetEnvironmentVariable('ProgramFiles(x86)')) 'Microsoft Visual Studio\Installer\vswhere.exe'
$msbuild = & $vswhere -latest -products * -requires Microsoft.Component.MSBuild -find 'MSBuild\Current\Bin\MSBuild.exe' | Select-Object -First 1
if (!$msbuild) { throw 'Install MSBuild with the .NET Framework 4.8 targeting pack.' }
& $msbuild "$src\BorderlessGaming\BorderlessGaming.csproj" /restore /p:Configuration=Release /verbosity:minimal
if ($LASTEXITCODE) { throw 'Borderless Gaming build failed.' }
$out = "$src\BorderlessGaming\bin\Release"
$stream = [IO.File]::Create("$PSScriptRoot\borderless.pack")
$writer = [IO.BinaryWriter]::new($stream)
function Write-Entry($name, $file) {
    $bytes = [Text.Encoding]::Unicode.GetBytes($name)
    $writer.Write([int]$bytes.Length)
    $writer.Write($bytes)
    $bytes = [IO.File]::ReadAllBytes($file)
    $writer.Write([int]$bytes.Length)
    $writer.Write($bytes)
}
try {
    foreach ($file in Get-ChildItem $out -Recurse -File | Where-Object Extension -in '.exe','.config','.dll') {
        Write-Entry $file.FullName.Substring($out.Length+1) $file.FullName
    }
    foreach ($file in Get-ChildItem "$src\Languages\*.lang") { Write-Entry "Languages\$($file.Name)" $file.FullName }
    Write-Entry 'LICENSE.txt' "$src\LICENSE"
} finally { $writer.Dispose() }

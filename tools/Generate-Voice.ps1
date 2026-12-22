param([string]$PythonExe='python')
$ErrorActionPreference='Stop'
$Root=Split-Path -Parent $PSScriptRoot
$EnvPath=Join-Path $Root '.venv'
$Exe=Join-Path $EnvPath 'Scripts\python.exe'
function Invoke-CheckedProgram([string]$Program,[string[]]$Arguments) {
    & $Program @Arguments
    if ($LASTEXITCODE -ne 0) { throw "Command failed ($LASTEXITCODE): $Program" }
}
if (!(Test-Path -LiteralPath $Exe)) {
    Invoke-CheckedProgram $PythonExe @('-m','venv',$EnvPath)
}
Invoke-CheckedProgram $Exe @('-m','pip','install','--only-binary=:all:','--index-url','https://download.pytorch.org/whl/cpu','torch==2.8.0+cpu')
$ScriptFile=Join-Path $PSScriptRoot 'voice.py'
Invoke-CheckedProgram $Exe @($ScriptFile)
Invoke-CheckedProgram $Exe @($ScriptFile,'--check')

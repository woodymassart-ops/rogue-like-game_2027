#requires -Version 5.1

[CmdletBinding()]
param(
    [string]$UnityPath,
    [ValidatePattern('\A[0-9]+\.[0-9]+\.[0-9]+\z')]
    [string]$Version,
    [switch]$SkipTests
)

$ErrorActionPreference = 'Stop'

function Invoke-Unity {
    param([string]$Stage, [string[]]$UnityArguments)

    $logPath = Join-Path $runDirectory "$Stage.log"
    $arguments = @('-batchmode', '-projectPath', ('"{0}"' -f $PSScriptRoot),
        '-logFile', ('"{0}"' -f $logPath)) + $UnityArguments
    Write-Host "Unity $Stage - log $logPath"

    $proc = Start-Process -FilePath $UnityPath -ArgumentList $arguments -WindowStyle Hidden -PassThru
    try {
        $proc.WaitForExit()
        if ($proc.ExitCode -ne 0) {
            throw "Unity $Stage failed (exit code $($proc.ExitCode)). See $logPath"
        }
    }
    finally {
        $proc.Dispose()
    }
}

$testsStatus = if ($SkipTests) { 'Skipped' } else { 'Not run' }
$buildStatus = 'Not run'
$executablePath = '-'
$exitCode = 1

try {
    if (-not $UnityPath) {
        $versionFile = Join-Path $PSScriptRoot 'ProjectSettings\ProjectVersion.txt'
        $editorVersion = [regex]::Match((Get-Content -LiteralPath $versionFile -Raw), '(?m)^m_EditorVersion:[ \t]+(\S+)').Groups[1].Value
        if (-not $editorVersion) {
            throw "Could not read the Unity editor version from $versionFile"
        }
        $UnityPath = "C:\Program Files\Unity\Hub\Editor\$editorVersion\Editor\Unity.exe"
    }
    if (-not (Test-Path -LiteralPath $UnityPath -PathType Leaf)) {
        throw "Unity editor not found at $UnityPath. Supply its path with -UnityPath."
    }
    $UnityPath = (Get-Item -LiteralPath $UnityPath).FullName

    $runDirectory = Join-Path $PSScriptRoot ('Builds\TestResults\' + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $runDirectory -Force | Out-Null

    if (-not $SkipTests) {
        $testsStatus = 'KO'
        foreach ($platform in @('EditMode', 'PlayMode')) {
            $resultsPath = Join-Path $runDirectory "$platform.xml"
            # The Test Framework exits Unity after the test run.
            Invoke-Unity $platform @('-runTests', '-testPlatform', $platform,
                '-testResults', ('"{0}"' -f $resultsPath))

            if (-not (Test-Path -LiteralPath $resultsPath -PathType Leaf)) {
                throw "Unity $platform produced no results. See $(Join-Path $runDirectory "$platform.log")"
            }
            [xml]$results = Get-Content -LiteralPath $resultsPath -Raw
            if ($results.DocumentElement.Name -ne 'test-run' -or
                $results.DocumentElement.GetAttribute('result') -ne 'Passed') {
                throw "Unity $platform tests did not pass. See $resultsPath"
            }
        }
        $testsStatus = 'OK'
    }

    $buildStatus = 'KO'
    $buildArguments = @('-quit', '-buildTarget', 'Win64', '-executeMethod',
        'RogueLikeGame.EditorTools.Build.WindowsBuild.BuildWindows')
    if ($Version) {
        $buildArguments += @('-buildVersion', $Version)
    }
    Invoke-Unity 'Windows' $buildArguments

    $buildLog = Join-Path $runDirectory 'Windows.log'
    $output = Select-String -LiteralPath $buildLog -Pattern '^Windows executable: (.+)$' | Select-Object -Last 1
    if (-not $output -or -not (Test-Path -LiteralPath $output.Matches[0].Groups[1].Value -PathType Leaf)) {
        throw "Windows build did not report an existing executable. See $buildLog"
    }
    $executablePath = $output.Matches[0].Groups[1].Value
    $buildStatus = 'OK'
    $exitCode = 0
}
catch {
    Write-Host $_.Exception.Message -ForegroundColor Red
}
finally {
    Write-Host "Tests: $testsStatus | Build: $buildStatus | Executable: $executablePath"
}

exit $exitCode

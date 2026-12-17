#requires -Version 5.1

[CmdletBinding()]
param(
    [string]$UnityPath,
    [ValidatePattern('\A[0-9]+\.[0-9]+\.[0-9]+\z')]
    [string]$Version,
    [switch]$Demo,
    [switch]$SkipTests
)

$ErrorActionPreference = 'Stop'

function Invoke-Unity {
    param([string]$Stage, [string[]]$UnityArguments)

    $logPath = Join-Path $runDirectory "$Stage.log"
    $arguments = @('-batchmode', '-projectPath', ('"{0}"' -f $PSScriptRoot),
        '-logFile', ('"{0}"' -f $logPath)) + $UnityArguments
    Write-Host "Unity $Stage - journal $logPath"

    $proc = Start-Process -FilePath $UnityPath -ArgumentList $arguments -WindowStyle Hidden -PassThru
    try {
        # PS 5.1 doit conserver le handle. Attendre uniquement Unity, sans le client de licence.
        $null = $proc.Handle
        $proc.WaitForExit()
        $unityExitCode = $proc.ExitCode
    }
    finally {
        $proc.Dispose()
    }

    if ($unityExitCode -eq 0) { return }

    $lockPattern = 'another Unity instance is running with this project open|Cannot open project in use|project is already open in another Unity instance'
    if ((Test-Path -LiteralPath $logPath -PathType Leaf) -and
        (Select-String -LiteralPath $logPath -Pattern $lockPattern -Quiet)) {
        throw "Ce projet est déjà ouvert dans Unity. Fermez l'éditeur et relancez le script. Voir $logPath"
    }
    if ($unityExitCode -eq 2 -and $UnityArguments -contains '-runTests') {
        throw "Tests $Stage échoués (code Unity 2). Voir $runDirectory pour les résultats et le journal."
    }
    throw "Échec de Unity à l'étape $Stage (code $unityExitCode). Voir $logPath"
}

$testsStatus = if ($SkipTests) { 'ignorés' } else { 'non lancés' }
$buildStatus = 'non lancé'
$executablePath = '-'
$exitCode = 1

try {
    if (-not $UnityPath) {
        $versionFile = Join-Path $PSScriptRoot 'ProjectSettings\ProjectVersion.txt'
        $editorVersion = [regex]::Match((Get-Content -LiteralPath $versionFile -Raw), '(?m)^m_EditorVersion:[ \t]+(\S+)').Groups[1].Value
        if (-not $editorVersion) {
            throw "Impossible de lire la version de Unity dans $versionFile"
        }
        $UnityPath = "C:\Program Files\Unity\Hub\Editor\$editorVersion\Editor\Unity.exe"
    }
    if (-not (Test-Path -LiteralPath $UnityPath -PathType Leaf)) {
        throw "Unity introuvable à cet emplacement : $UnityPath. Indiquez le chemin de Unity.exe avec -UnityPath."
    }
    $UnityPath = (Get-Item -LiteralPath $UnityPath).FullName

    $runName = (Get-Date -Format 'yyyy-MM-dd_HH-mm-ss') + '_' + [guid]::NewGuid().ToString('N').Substring(0, 8)
    $runDirectory = Join-Path $PSScriptRoot "Builds\TestResults\$runName"
    New-Item -ItemType Directory -Path $runDirectory | Out-Null

    if (-not $SkipTests) {
        $testsStatus = 'KO'
        foreach ($platform in @('EditMode', 'PlayMode')) {
            $resultsPath = Join-Path $runDirectory "$platform.xml"
            # The Test Framework exits Unity after the test run.
            Invoke-Unity $platform @('-runTests', '-testPlatform', $platform,
                '-testResults', ('"{0}"' -f $resultsPath))

            if (-not (Test-Path -LiteralPath $resultsPath -PathType Leaf)) {
                throw "Aucun résultat pour les tests $platform. Voir $(Join-Path $runDirectory "$platform.log")"
            }
            [xml]$results = Get-Content -LiteralPath $resultsPath -Raw
            if ($results.DocumentElement.Name -ne 'test-run' -or
                $results.DocumentElement.GetAttribute('result') -ne 'Passed') {
                throw "Tests $platform échoués. Voir $resultsPath"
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
    if ($Demo) { $buildArguments += '-manorDemo' }
    Invoke-Unity 'Windows' $buildArguments

    $settings = Join-Path $PSScriptRoot 'ProjectSettings\ProjectSettings.asset'
    $product = Select-String -LiteralPath $settings -Encoding UTF8 -Pattern '^\s*productName:\s*(.+)$' | Select-Object -First 1
    if (-not $product) {
        throw "Nom du produit introuvable dans $settings"
    }
    $productName = $product.Matches[0].Groups[1].Value.Trim()
    if ($productName -match '^".*"$') {
        $productName = ConvertFrom-Json -InputObject $productName
    } elseif ($productName -match "^'(.*)'$") {
        $productName = $Matches[1].Replace("''", "'")
    }
    $folder = if ($Demo) { 'Builds\WindowsDemo' } else { 'Builds\Windows' }
    $outputDirectory = Join-Path $PSScriptRoot $folder
    $executablePath = Join-Path $outputDirectory "$productName.exe"
    if (-not (Test-Path -LiteralPath $executablePath -PathType Leaf)) {
        throw "Exécutable Windows introuvable : $executablePath. Voir $(Join-Path $runDirectory 'Windows.log')"
    }
    $buildStatus = 'OK'
    $exitCode = 0
}
catch {
    Write-Host $_.Exception.Message -ForegroundColor Red
}
finally {
    Write-Host "Tests : $testsStatus | Build : $buildStatus | Exécutable : $executablePath"
}

exit $exitCode

# Run from a Windows checkout with Git for Windows and Git LFS.
param([string]$EditorVersion)
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    git lfs install --local
    if ($LASTEXITCODE -ne 0) { throw 'Git LFS setup failed. Inspect existing hooks before retrying.' }

    $versionFile = 'ProjectSettings/ProjectVersion.txt'
    if (!$EditorVersion -and (Test-Path -LiteralPath $versionFile)) {
        $line = Select-String -LiteralPath $versionFile -Pattern '^m_EditorVersion: (\S+)' | Select-Object -First 1
        if (!$line) { throw "Cannot detect Unity version from $versionFile" }
        $EditorVersion = $line.Matches[0].Groups[1].Value
    }
    if (!$EditorVersion) { $EditorVersion = '6000.7.1f1' }
    if ($EditorVersion -notmatch '^[0-9][0-9A-Za-z.]+$') { throw 'Invalid Unity version' }
    $tool = "$env:ProgramFiles\Unity\Hub\Editor\$EditorVersion\Editor\Data\Tools\UnityYAMLMerge.exe"
    if (!(Test-Path -LiteralPath $tool -PathType Leaf)) { throw "Missing $tool" }

    # Git supplies relative temporary filenames without a .unity extension.
    # Use absolute Windows paths and disable external fallback dialogs.
    $driver = "'$($tool.Replace('\','/'))'" + ' merge -h --force --fallback none "$(pwd -W)/%O" "$(pwd -W)/%B" "$(pwd -W)/%A" "$(pwd -W)/%A"'
    $argument = $driver
    if (!$PSNativeCommandArgumentPassing -or $PSNativeCommandArgumentPassing -eq 'Legacy') {
        $argument = $driver.Replace('"', '\"')
    }
    git config --local merge.unityyaml.driver $argument
    if ($LASTEXITCODE -ne 0) { throw 'Failed to register UnityYAMLMerge' }
    if ((git config --local --get merge.unityyaml.driver) -cne $driver) {
        throw 'Unexpected quoting in Git configuration. Retry using PowerShell 7.3+.'
    }
    Write-Output "Unity Smart Merge configured for $EditorVersion"
}
finally {
    Pop-Location
}

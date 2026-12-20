$ErrorActionPreference = "Stop"

$repositoryRoot = $PSScriptRoot
$outputPath = "bin\Preflight-$PID\"
$solution = "JiraGitHubMcp.slnx"
$appAssembly = Join-Path $repositoryRoot "src\JiraGitHubMcp\bin\Preflight-$PID\JiraGitHubMcp.dll"

Push-Location $repositoryRoot
try {
    & dotnet build $solution "-p:OutputPath=$outputPath" 2>&1 |
        ForEach-Object { [Console]::Error.WriteLine($_.ToString()) }
    $buildExitCode = $LASTEXITCODE
    if ($buildExitCode -ne 0) {
        exit $buildExitCode
    }

    & dotnet test $solution --no-build "-p:OutputPath=$outputPath" 2>&1 |
        ForEach-Object { [Console]::Error.WriteLine($_.ToString()) }
    $testExitCode = $LASTEXITCODE
    if ($testExitCode -ne 0) {
        exit $testExitCode
    }

    & dotnet exec $appAssembly
    exit $LASTEXITCODE
}
finally {
    Pop-Location
}

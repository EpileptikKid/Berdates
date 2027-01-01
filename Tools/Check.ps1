[CmdletBinding()]
param(
    [ValidateSet("Core", "EditMode", "PlayMode", "Build", "Player", "Frames", "Restart", "All")]
    [string] $Step = "Core",
    [string] $UnityPath = "$env:ProgramFiles\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$logs = Join-Path $root "Artifacts"
$game = Join-Path $root "Game"
$player = Join-Path $root "Builds\Windows\Berdates.exe"

function Invoke-BerdatesProcess([string]$file, [string[]]$options, [string]$log) {
    if (!(Test-Path -LiteralPath $file)) { throw "File not found: $file" }
    $quoted = foreach ($option in $options) { '"' + $option + '"' }
    $process = Start-Process -FilePath $file -ArgumentList $quoted -PassThru -WindowStyle Hidden
    if (!$process.WaitForExit(1800000)) { throw "Timeout. Check process $($process.Id) and $log" }
    if ($process.ExitCode -ne 0) {
        Get-Content -LiteralPath $log -Tail 16 -ErrorAction SilentlyContinue
        throw "Exit code $($process.ExitCode). See $log"
    }
}

function Invoke-BerdatesStep([string]$task) {
    Write-Host "Berdates / $task"
    if ($task -eq "Core") {
        dotnet run --project Tests/Berdates.Tests.csproj --configuration Release
        if ($LASTEXITCODE -ne 0) { throw "Core tests failed" }
        return
    }
    $log = Join-Path $logs "$task.log"
    if ($task -eq "Restart") {
        $runId = [Guid]::NewGuid().ToString("N")
        foreach ($phase in @("question","reaction","message","resume")) {
            $stageLog = Join-Path $logs "Restart-$phase.log"
            $arguments = @("-sampleCheck","-saveProbe",$phase,"-saveRun",$runId,
                "-logFile",$stageLog,"-screen-fullscreen","0","-screen-width","1280","-screen-height","720")
            Invoke-BerdatesProcess $player $arguments $stageLog
            if (!(Select-String -LiteralPath $stageLog -SimpleMatch "SAVE PASS $phase $runId")) {
                throw "Missing restart result. See $stageLog"
            }
            Write-Host "PASS restart / $phase"
        }
        return
    }
    if ($task -in @("Player","Frames")) {
        $arguments = @("-sampleCheck","-logFile",$log,"-screen-fullscreen","0",
            "-screen-width","1280","-screen-height","720")
        if ($task -eq "Frames") { $arguments += "-sampleFrames" }
        Invoke-BerdatesProcess $player $arguments $log
        if (!(Select-String -LiteralPath $log -SimpleMatch "SAMPLE PASS")) {
            throw "Missing player result. See $log"
        }
        Write-Host "PASS player smoke"
        return
    }
    $options = @("-batchmode","-nographics","-projectPath",$game,"-buildTarget","Win64","-logFile",$log)
    if ($task -eq "Build") {
        Invoke-BerdatesProcess $UnityPath ($options + @("-quit","-executeMethod","Berdates.Editor.SampleBuild.Windows")) $log
        if (!(Test-Path -LiteralPath $player) -or !(Select-String -LiteralPath $log -SimpleMatch "Sample built:")) {
            throw "Missing Windows build. See $log"
        }
        Write-Host "PASS $player"
        return
    }
    $report = Join-Path $logs "$task.xml"
    $started = [DateTime]::UtcNow
    Invoke-BerdatesProcess $UnityPath ($options + @("-runTests","-testPlatform",$task,"-testResults",$report)) $log
    if ((Get-Item -LiteralPath $report).LastWriteTimeUtc -lt $started) { throw "Stale report $report" }
    $run = ([xml](Get-Content -LiteralPath $report -Raw -Encoding UTF8)).'test-run'
    if ($run.result -ne "Passed" -or [int]$run.passed -lt 1 -or [int]$run.failed -gt 0) {
        throw "Test run incomplete. See $report"
    }
    if ($task -eq "EditMode") {
        # A green run without one of the required branch tests is incomplete.
        foreach ($case in @("QA02_A_Skipped","QA02_B_Daytime","QA02_C_Then_D","QA02_D_Then_C")) {
            $tests = $run.SelectNodes(".//test-case[@classname='Berdates.Tests.DialogueSlotTests' and @name='$case']")
            if ($tests.Count -ne 1 -or $tests[0].result -ne "Passed") {
                throw "Expected one passing $case test. See $report"
            }
            Write-Host "PASS $case"
        }
    }
    Write-Host "PASS $task ($($run.passed) tests)"
}

Push-Location $root
try {
    New-Item -Path $logs -ItemType Directory -Force | Out-Null
    if ($Step -eq "All") {
        foreach ($item in @("Core","EditMode","PlayMode","Build","Player","Restart")) { Invoke-BerdatesStep $item }
    } else { Invoke-BerdatesStep $Step }
} finally { Pop-Location }

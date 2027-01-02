[CmdletBinding()]
param(
    [ValidateSet("Core", "EditMode", "PlayMode", "Build", "Player", "Frames", "FramesHD", "Restart", "Slots", "All")]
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

function Invoke-BerdatesProbe([string]$runId, [string]$phase, [string]$suite) {
    $stageLog = Join-Path $logs "$suite-$phase.log"
    $arguments = @("-sampleCheck","-saveProbe",$phase,"-saveRun",$runId,
        "-logFile",$stageLog,"-screen-fullscreen","0","-screen-width","1280","-screen-height","720")
    Invoke-BerdatesProcess $player $arguments $stageLog
    if (!(Select-String -LiteralPath $stageLog -SimpleMatch "SAVE PASS $phase $runId")) {
        throw "Missing $suite result. See $stageLog"
    }
    Write-Host "PASS $suite / $phase"
}

function Get-BerdatesDialogue([string]$path) {
    $envelope = Get-Content -LiteralPath $path -Raw -Encoding UTF8 | ConvertFrom-Json
    return ($envelope.payload | ConvertFrom-Json).dialogue
}

function Test-BerdatesSlots {
    $samples = Join-Path $root "Tests\Fixtures\FirstEncounter\v1"
    $question = Join-Path $samples "question.json"
    $start = Get-BerdatesDialogue $question
    foreach ($branch in @("sunset","sketch")) {
        $prefix = if ($branch -eq "sketch") { "sketch-" } else { "" }
        $runId = [Guid]::NewGuid().ToString("N")
        # Match the Windows player's temporaryCachePath. Never write to LocalLow.
        $folder = Join-Path ([IO.Path]::GetTempPath()) "Berdates\Berdates\BerdatesTests\$runId"
        New-Item -Path $folder -ItemType Directory | Out-Null
        $copy = Join-Path $folder "quick.json"
        Copy-Item -LiteralPath $question -Destination $copy
        Invoke-BerdatesProbe $runId "$($prefix)reaction" "Slots"

        # Compare the live choice with its frozen result before testing the historical save.
        $fixture = Join-Path $samples "$branch.json"
        $expected = Get-BerdatesDialogue $fixture
        $actual = Get-BerdatesDialogue $copy
        if (!$start.runId -or $actual.runId -ne $start.runId -or $expected.runId -ne $start.runId) {
            throw "Expected two branches of the same saved encounter."
        }
        foreach ($field in @("companionId","experienceId","visitedBank","revision","disclosures","history")) {
            $observed = ConvertTo-Json -InputObject $actual.$field -Depth 8 -Compress
            $reference = ConvertTo-Json -InputObject $expected.$field -Depth 8 -Compress
            if ($observed -cne $reference) { throw "Unexpected $field in $branch" }
        }
        Copy-Item -LiteralPath $fixture -Destination $copy -Force
        Invoke-BerdatesProbe $runId "$($prefix)message" "Slots"
        Invoke-BerdatesProbe $runId "$($prefix)resume" "Slots"
        $final = Get-BerdatesDialogue $copy
        $messages = @($final.history | Where-Object isMessage)
        if ($messages.Count -ne 1 -or $messages[0].lineId -ne "$branch.message") {
            throw "Expected only one $branch message."
        }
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
    if ($task -eq "Slots") {
        Test-BerdatesSlots
        return
    }
    if ($task -eq "Restart") {
        $runId = [Guid]::NewGuid().ToString("N")
        foreach ($phase in @("question","reaction","message","resume")) {
            Invoke-BerdatesProbe $runId $phase "Restart"
        }
        return
    }
    if ($task -in @("Player","Frames","FramesHD")) {
        $started = [DateTime]::UtcNow
        $arguments = @("-sampleCheck","-logFile",$log,"-screen-fullscreen","0",
            "-screen-width","1280","-screen-height","720")
        if ($task -ne "Player") { $arguments += "-sampleFrames" }
        if ($task -eq "FramesHD") { $arguments += "-sampleFullHD" }
        Invoke-BerdatesProcess $player $arguments $log
        if (!(Select-String -LiteralPath $log -SimpleMatch "OBSERVATION PASS") -or
            !(Select-String -LiteralPath $log -SimpleMatch "SHADOW PASS") -or
            !(Select-String -LiteralPath $log -SimpleMatch "PACE PASS") -or
            !(Select-String -LiteralPath $log -SimpleMatch "BANK PASS") -or
            !(Select-String -LiteralPath $log -SimpleMatch "STREET PASS") -or
            !(Select-String -LiteralPath $log -SimpleMatch "CROWD PASS") -or
            !(Select-String -LiteralPath $log -SimpleMatch "GREETING PASS") -or
            !(Select-String -LiteralPath $log -SimpleMatch "INTRO PASS") -or
            !(Select-String -LiteralPath $log -SimpleMatch "CONTACT PASS") -or
            !(Select-String -LiteralPath $log -SimpleMatch "QA-03 PASS") -or
            !(Select-String -LiteralPath $log -SimpleMatch "QA-04 PASS") -or
            !(Select-String -LiteralPath $log -SimpleMatch "QA-05 PASS") -or
            !(Select-String -LiteralPath $log -Pattern '^PHONE PASS: .*photo, scroll, pointer reply, return') -or
            !(Select-String -LiteralPath $log -SimpleMatch "SAMPLE PASS")) {
            throw "Missing bank, street, crowd, greeting, introduction, contact, QA-03, QA-04, QA-05, phone or dialogue result. Check the current build and $log"
        }
        if ($task -ne "Player") {
            if (!(Select-String -LiteralPath $log -SimpleMatch "SHADOW FRAME PASS")) {
                throw "Missing deck shadow comparison. See $log"
            }
            $folder = if ($task -eq "FramesHD") { Join-Path $logs "FullHD" } else { $logs }
            $required = @("StreetClock", "MeetingPoint", "BankTurn", "Willow", "Horizon",
                "SunsetBank", "Night", "Daylight", "PhoneSunset", "PhoneDaylight",
                "SunsetBlocked", "SunsetAway",
                "WillowSunset", "WillowNight", "WillowDay",
                "PasserFeet", "LadaFeet",
                "Street", "NearLada", "River", "Return", "Oncoming", "Missed", "SecondPass",
                "Paused", "Greeting", "IntroChoice", "IntroReply", "IntroHurry", "IntroInvitation", "ContactAdded",
                "WalkPast", "RepeatPass", "Contacts", "Chat", "ChatLarge", "Phone", "PhoneLarge", "PhoneEnd", "PhoneAnswer")
            $frames = foreach ($name in $required) {
                $image = Get-Item -LiteralPath (Join-Path $folder "$name.png")
                if ($image.LastWriteTimeUtc -lt $started) { throw "Stale frame $name" }
                (Get-FileHash -LiteralPath $image.FullName).Hash
            }
            if (@($frames | Sort-Object -Unique).Count -ne $required.Count) { throw "Repeated street frame" }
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
        $intro = $run.SelectNodes(".//test-case[@classname='Berdates.Tests.StoryTests' and @methodname='IntroductionEndsWithAnInvitation' and @result='Passed']")
        if ($intro.Count -ne 2) { throw "Expected two passing introduction routes. See $report" }
        # A green run without one of the required branch tests is incomplete.
        foreach ($case in @("QA02_A_Skipped","QA02_B_Daytime","QA02_C_Then_D","QA02_D_Then_C")) {
            $tests = $run.SelectNodes(".//test-case[@classname='Berdates.Tests.DialogueSlotTests' and @name='$case']")
            if ($tests.Count -ne 1 -or $tests[0].result -ne "Passed") {
                throw "Expected one passing $case test. See $report"
            }
            Write-Host "PASS $case"
        }
    }
    if ($task -eq "PlayMode") {
        foreach ($case in @("StreetStopsAtLadaRailPlantersAndFacade","StreetFurnitureBlocksMovement",
            "ClockDoesNotRequireBankAndWillowHasAReturnPath","BankRailsBenchAndWillowBlockRunning",
            "WalkThroughMovingCrowdToWillowAndBack",
            "StillCameraSeesSunsetAsTimePasses",
            "MissedCompanionReturnsWithinReach","CrowdReusesWalkersAndKeepsClearOfWaitingPlayer",
            "PedestriansCastShadowsWithoutGroundDiscs",
            "GreetingRequiresProximityViewAndClearSight","PausedStreetAndGreetingConsumeOneKeyPressAtATime",
            "KeyboardIntroductionReturnsControlAndKeepsOneContact",
            "StartupShowsOnlyStreetAndRestoresItAfterPhoneAndPause",
            "StreetClockIgnoresReadingPauseAndPreview",
            "F4UsesTheRealWalkAfterPresetsAndLoading",
            "PhoneReturnsFocusAndPreservesReadingPosition","PhoneAcceptsMouseClicksOnBothReplies",
            "SunsetTipSurvivesReopeningAndKeepsJournalSeparate",
            "PausedPreviewKeepsReplyAndRestoresFocus",
            "SpeedIsIndependentOfDiagonalInputPitchAndBobbing","StreetMouseKeyboardAndDialogueKeepSeparateControls")) {
            $tests = $run.SelectNodes(".//test-case[@name='$case']")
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
        foreach ($item in @("Core","EditMode","PlayMode","Build","Player","Restart","Slots")) { Invoke-BerdatesStep $item }
    } else { Invoke-BerdatesStep $Step }
} finally { Pop-Location }

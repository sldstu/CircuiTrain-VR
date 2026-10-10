param([string]$UnityEditor='C:/Program Files/Unity/Hub/Editor/6000.4.11f1/Editor')
$ErrorActionPreference='Stop'
$projectRoot=Split-Path $PSScriptRoot -Parent
Push-Location $projectRoot
try {
    $outputRoot=Join-Path $projectRoot 'Temp/TrainingCompile'
    New-Item -ItemType Directory -Force $outputRoot | Out-Null
    $responseRoot=Get-ChildItem 'Library/Bee/artifacts' -Filter 'CircuiTrain.Training.rsp' -Recurse | Sort-Object LastWriteTime -Descending | Select-Object -First 1 -ExpandProperty DirectoryName
    if(!$responseRoot) { throw 'Import the project once to generate Unity compiler response files.' }
    $assemblies=@('CircuiTrain.Training','Assembly-CSharp','CircuiTrain.Training.Tests','Assembly-CSharp-Editor')
    foreach($assembly in $assemblies) {
        $source=Join-Path $responseRoot ($assembly+'.rsp')
        $lines=Get-Content -LiteralPath $source
        $lines=$lines | Where-Object { $_ -notmatch '^-(out|refout):' }
        # Cached Unity response files may still list a script deleted since the last import.
        $lines=$lines | Where-Object { $sourcePath=$_.Trim('"'); !$sourcePath.EndsWith('.cs') -or (Test-Path -LiteralPath $sourcePath) }
        $lines=$lines | ForEach-Object { $_.Replace('Library/Bee/artifacts/'+(Split-Path $responseRoot -Leaf)+'/CircuiTrain.Training.ref.dll',($outputRoot.Replace('\','/')+'/CircuiTrain.Training.dll')) }
        $lines=$lines | ForEach-Object { $_.Replace('Library/Bee/artifacts/'+(Split-Path $responseRoot -Leaf)+'/Assembly-CSharp.ref.dll',($outputRoot.Replace('\','/')+'/Assembly-CSharp.dll')) }
        if($assembly -eq 'CircuiTrain.Training') { $extra=@('Assets/_CircuiTrain/Scripts/Training/Core/TrainingAccounts.cs','Assets/_CircuiTrain/Scripts/Training/Core/ToolSafetyAssessment.cs','Assets/_CircuiTrain/Scripts/Training/Core/ToolSafetyLearning.cs','Assets/_CircuiTrain/Scripts/Training/Core/ToolSafetySession.cs','Assets/_CircuiTrain/Scripts/Training/Core/WorkshopRehearsal.cs','Assets/_CircuiTrain/Scripts/Training/Core/ToolDemonstration.cs','Assets/_CircuiTrain/Scripts/Training/Core/HubWorkstationCommands.cs') }
        elseif($assembly -eq 'Assembly-CSharp') { $extra=@('Assets/_CircuiTrain/Scripts/Training/MainWorkshopExperience.cs','Assets/_CircuiTrain/Scripts/Training/ToolSafetyWorkflow.cs','Assets/_CircuiTrain/Scripts/Training/HubSafetyPresentation.cs','Assets/_CircuiTrain/Scripts/Training/HubToolPresentation.cs','Assets/_CircuiTrain/Scripts/Training/HubWorkshopInteraction.cs','Assets/_CircuiTrain/Scripts/Training/HubWorkshopTutor.cs','Assets/_CircuiTrain/Scripts/Training/TrainingShellScreen.cs') }
        elseif($assembly -eq 'CircuiTrain.Training.Tests') { $extra=@('Assets/_CircuiTrain/Tests/Editor/TrainingAccountsTests.cs','Assets/_CircuiTrain/Tests/Editor/ToolSafetyTests.cs','Assets/_CircuiTrain/Tests/Editor/ToolDemonstrationTests.cs','Assets/_CircuiTrain/Tests/Editor/ToolPresentationTests.cs','Assets/_CircuiTrain/Tests/Editor/WorkstationTests.cs','Assets/_CircuiTrain/Tests/Editor/TrainingShellTests.cs') }
        else { $extra=@('Assets/_CircuiTrain/Editor/MainWorkshopPlayMode.cs','Assets/_CircuiTrain/Editor/MainWorkshopRestoration.cs','Assets/_CircuiTrain/Editor/WorkshopPlayModeValidation.cs','Assets/_CircuiTrain/Editor/TrainingShellMigration.cs') }
        foreach($file in $extra) { if(!($lines | Where-Object { $_.Trim('"') -eq $file })) { $lines += ('"'+$file+'"') } }
        $practiceFiles = switch($assembly) {
            'CircuiTrain.Training' { @('Assets/_CircuiTrain/Scripts/Training/Core/ToolUsePractice.cs','Assets/_CircuiTrain/Scripts/Training/Core/ToolTeachingLearning.cs','Assets/_CircuiTrain/Scripts/Training/Core/LampAssemblyAssessment.cs','Assets/_CircuiTrain/Scripts/Training/Core/LampAssemblySession.cs','Assets/_CircuiTrain/Scripts/Training/Core/LampAssemblyLearning.cs') }
            'Assembly-CSharp' { @('Assets/_CircuiTrain/Scripts/Training/MainToolPractice.cs','Assets/_CircuiTrain/Scripts/Training/MainToolPractice.Lamp.cs','Assets/_CircuiTrain/Scripts/Training/MainToolPractice.Workpieces.cs','Assets/_CircuiTrain/Scripts/Training/MainToolPractice.SimpleInput.cs','Assets/_CircuiTrain/Scripts/Training/PracticeToolArticulation.cs','Assets/_CircuiTrain/Scripts/Training/MainWorkbenchInteraction.cs','Assets/_CircuiTrain/Scripts/Training/MeterTestLeads.cs') }
            'CircuiTrain.Training.Tests' { @('Assets/_CircuiTrain/Tests/Editor/ToolUsePracticeTests.cs','Assets/_CircuiTrain/Tests/Editor/LampAssemblyTests.cs','Assets/_CircuiTrain/Tests/Editor/SimpleToolUseTests.cs') }
            'Assembly-CSharp-Editor' { @('Assets/_CircuiTrain/Editor/ToolPracticeAssetBuilder.cs','Assets/_CircuiTrain/Editor/MainSelectionPlayMode.cs','Assets/_CircuiTrain/Editor/MainLampPlayMode.cs','Assets/_CircuiTrain/Editor/MainWorkbenchPolish.cs','Assets/_CircuiTrain/Editor/MainSimplePlayMode.cs') }
        }
        foreach($file in $practiceFiles) { if((Test-Path -LiteralPath $file) -and !($lines | Where-Object { $_.Trim('"') -eq $file })) { $lines += ('"'+$file+'"') } }
        $controlledFiles = switch($assembly) {
            'Assembly-CSharp' { @('Assets/_CircuiTrain/Scripts/Training/MainToolPractice.ControlledPresentation.cs','Assets/_CircuiTrain/Scripts/Training/MainToolPractice.ControlledMeter.cs','Assets/_CircuiTrain/Scripts/Training/MainToolPractice.ToolRail.cs','Assets/_CircuiTrain/Scripts/Training/MainOperationCamera.cs','Assets/_CircuiTrain/Scripts/Training/MainWorkshopExperience.MissionHud.cs','Assets/_CircuiTrain/Scripts/Training/WorkshopSoundBank.cs','Assets/_CircuiTrain/Scripts/Training/WorkshopSoundPlayer.cs') }
            'CircuiTrain.Training.Tests' { @('Assets/_CircuiTrain/Tests/Editor/ControlledToolUseTests.cs') }
            'Assembly-CSharp-Editor' { @('Assets/_CircuiTrain/Editor/MainControlledPlayMode.cs','Assets/_CircuiTrain/Editor/MainToolRailIcons.cs','Assets/_CircuiTrain/Editor/MainWallDecorationPolish.cs','Assets/_CircuiTrain/Editor/MainMissionAudioSetup.cs') }
        }
        if($assembly -eq 'Assembly-CSharp') { $controlledFiles+=@('Assets/_CircuiTrain/Scripts/Training/MainToolPractice.Guidance.cs','Assets/_CircuiTrain/Scripts/Training/WorkshopOperationGuidance.cs','Assets/_CircuiTrain/Scripts/Training/MainStrippingFocus.cs','Assets/_CircuiTrain/Scripts/Training/MainToolPractice.Tutorial.cs') }
        if($assembly -eq 'Assembly-CSharp-Editor') { $controlledFiles+=@('Assets/_CircuiTrain/Editor/MainPresentationPolish.cs') }
        foreach($file in $controlledFiles) { if((Test-Path -LiteralPath $file) -and !($lines | Where-Object { $_.Trim('"') -eq $file })) { $lines += ('"'+$file+'"') } }
        $locationFiles = @(switch($assembly) {
            'CircuiTrain.Training' { @('Assets/_CircuiTrain/Scripts/Training/Core/LocationOneAssessment.cs','Assets/_CircuiTrain/Scripts/Training/Core/LocationOneLearning.cs','Assets/_CircuiTrain/Scripts/Training/Core/LocationOneSession.cs') }
            'Assembly-CSharp' { @('Assets/_CircuiTrain/Scripts/Training/MainToolPractice.LocationOne.cs','Assets/_CircuiTrain/Scripts/Training/MainWorkshopExperience.LocationOne.cs','Assets/_CircuiTrain/Scripts/Training/MainCircuitDiagram.cs') }
            'CircuiTrain.Training.Tests' { @('Assets/_CircuiTrain/Tests/Editor/LocationOneTests.cs') }
            'Assembly-CSharp-Editor' { @('Assets/_CircuiTrain/Editor/MainLocationOneSetup.cs','Assets/_CircuiTrain/Editor/MainLocationOnePlayMode.cs','Assets/_CircuiTrain/Editor/UiSoundConsistencyValidation.cs') }
        })
        if($assembly -eq 'CircuiTrain.Training') { $locationFiles+=@('Assets/_CircuiTrain/Scripts/Training/Core/ShortCircuitAssessment.cs','Assets/_CircuiTrain/Scripts/Training/Core/ShortCircuitSession.cs','Assets/_CircuiTrain/Scripts/Training/Core/ShortCircuitLearning.cs') }
        if($assembly -eq 'Assembly-CSharp') { $locationFiles+=@('Assets/_CircuiTrain/Scripts/Training/MainToolPractice.ShortCircuit.cs','Assets/_CircuiTrain/Scripts/Training/MainWorkshopExperience.ShortCircuit.cs','Assets/_CircuiTrain/Scripts/Training/MainShortCircuitCinematic.cs','Assets/_CircuiTrain/Scripts/Training/MadameShortPerformance.cs','Assets/_CircuiTrain/Scripts/Training/MadameShortMotion.cs') }
        if($assembly -eq 'CircuiTrain.Training.Tests') { $locationFiles+=@('Assets/_CircuiTrain/Tests/Editor/ShortCircuitTests.cs','Assets/_CircuiTrain/Tests/Editor/ShortCircuitTestDriver.cs') }
        if($assembly -eq 'Assembly-CSharp-Editor') { $locationFiles+=@('Assets/_CircuiTrain/Editor/MadameShortAnimationBuilder.cs','Assets/_CircuiTrain/Editor/MainShortCircuitPlayMode.cs','Assets/_CircuiTrain/Editor/MainShortCircuitSetup.cs') }
        foreach($file in $locationFiles) { if((Test-Path -LiteralPath $file) -and !($lines | Where-Object { $_.Trim('"') -eq $file })) { $lines += ('"'+$file+'"') } }
        $lines += ('-out:"'+(Join-Path $outputRoot ($assembly+'.dll'))+'"')
        $response=Join-Path $outputRoot ($assembly+'.rsp')
        # Mechanical derivative of Unity's response file; never modify its cached originals.
        [IO.File]::WriteAllLines($response,$lines)
        & 'C:/Program Files/dotnet/dotnet.exe' (Join-Path $UnityEditor 'Data/DotNetSdkRoslyn/csc.dll') ('@'+$response)
        if($LASTEXITCODE -ne 0) { throw "$assembly compilation failed." }
        Write-Output "Compiled $assembly (standalone compiler check; not Unity test execution)."
    }
} finally { Pop-Location }

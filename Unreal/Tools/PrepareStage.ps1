# Only the disposable project receives these hooks. Never edit the original Unity scripts.
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../../..").Path
$dest=(Resolve-Path "$root/UEStage/Assets/Darkroom").Path
if ($dest -ne "$root\UEStage\Assets\Darkroom") {throw 'Expected isolated UEStage copy'}
$source="$root/game/Assets/Game/Darkroom"
$room=[IO.File]::ReadAllText("$source/Darkroom.Room.cs")
$room=$room.Replace('Albums(x,y+.028f,2.43f,j);','BindBooks(x,y+.028f,2.43f,j);')
$room=$room -replace 'for\(int j=1;j<=4;j\+\+\)\s+Layer\(height\*j/5,[^;]*;',''
if (!$room.Contains('BindBooks(') -or $room.Contains('Layer(height*j/5')) {throw 'Review changed shelf layout'}
[IO.File]::WriteAllText("$dest/Darkroom.Room.cs",$room)
Copy-Item "$PSScriptRoot/Export.cs","$PSScriptRoot/Dress.cs" -Destination "$root/UEStage/Assets"

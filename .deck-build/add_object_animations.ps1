$ErrorActionPreference = 'Stop'

$source = (Resolve-Path 'C:\ai\projects\magnifier\output\태양계_대학원_강의_애니메이션_최종.pptx').Path
$destination = 'C:\ai\projects\magnifier\output\태양계_대학원_강의_객체애니메이션.pptx'

# msoAnimEffectFade = 10, msoAnimationLevelNone = 0,
# msoAnimTriggerOnPageClick = 1, msoAnimTriggerWithPrevious = 2,
# msoAnimTriggerAfterPrevious = 3.
$fade = 10
$levelNone = 0
$onClick = 1
$withPrevious = 2
$afterPrevious = 3

Copy-Item -LiteralPath $source -Destination $destination -Force
$app = $null
$presentation = $null
$totalEffects = 0

function Add-FadeEffect {
    param(
        [Parameter(Mandatory = $true)] $Sequence,
        [Parameter(Mandatory = $true)] $Shape,
        [Parameter(Mandatory = $true)] [int] $Trigger
    )

    $effect = $Sequence.AddEffect($Shape, $fade, $levelNone, $Trigger, -1)
    $effect.Timing.Duration = 0.5
    $effect.Timing.TriggerDelayTime = 0
    return $effect
}

function Add-Stage {
    param(
        [Parameter(Mandatory = $true)] $Sequence,
        [Parameter(Mandatory = $true)] [AllowEmptyCollection()] [System.Collections.Generic.List[object]] $Shapes,
        [Parameter(Mandatory = $true)] [int] $FirstTrigger
    )

    if ($Shapes.Count -eq 0) {
        return 0
    }

    $added = 0
    foreach ($shape in $Shapes) {
        $trigger = if ($added -eq 0) { $FirstTrigger } else { $withPrevious }
        Add-FadeEffect -Sequence $Sequence -Shape $shape -Trigger $trigger | Out-Null
        $added += 1
    }
    return $added
}

try {
    $app = New-Object -ComObject PowerPoint.Application
    $presentation = $app.Presentations.Open($destination, $false, $false, $false)

    foreach ($slide in $presentation.Slides) {
        $sequence = $slide.TimeLine.MainSequence
        $titleShapes = [System.Collections.Generic.List[object]]::new()
        $firstClickShapes = [System.Collections.Generic.List[object]]::new()
        $secondClickShapes = [System.Collections.Generic.List[object]]::new()

        for ($i = 1; $i -le $slide.Shapes.Count; $i += 1) {
            $shape = $slide.Shapes.Item($i)
            $hasText = $false
            try {
                $hasText = ($shape.HasTextFrame -ne 0 -and $shape.TextFrame.HasText -ne 0)
            }
            catch {
                $hasText = $false
            }

            # PowerPoint uses 13 for an embedded picture. Text boxes, including the
            # editable Korean copy, are detected through HasTextFrame instead.
            $isPicture = ($shape.Type -eq 13)
            if (-not $hasText -and -not $isPicture) {
                continue
            }

            if ($slide.SlideIndex -eq 1) {
                if ($hasText -and $shape.Top -lt 450) {
                    $titleShapes.Add($shape)
                }
                elseif ($hasText) {
                    $firstClickShapes.Add($shape)
                }
                continue
            }

            if ($hasText -and $shape.Top -lt 195) {
                $titleShapes.Add($shape)
            }
            elseif ($shape.Left -lt 650) {
                $firstClickShapes.Add($shape)
            }
            else {
                $secondClickShapes.Add($shape)
            }
        }

        $totalEffects += Add-Stage -Sequence $sequence -Shapes $titleShapes -FirstTrigger $afterPrevious
        $totalEffects += Add-Stage -Sequence $sequence -Shapes $firstClickShapes -FirstTrigger $onClick
        $totalEffects += Add-Stage -Sequence $sequence -Shapes $secondClickShapes -FirstTrigger $onClick
    }

    $presentation.Save()
    Write-Output "Saved $totalEffects object-level fade effects across $($presentation.Slides.Count) slides."
}
finally {
    if ($presentation -ne $null) {
        $presentation.Close()
        [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($presentation)
    }
    if ($app -ne $null) {
        $app.Quit()
        [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($app)
    }
    [GC]::Collect()
    [GC]::WaitForPendingFinalizers()
}

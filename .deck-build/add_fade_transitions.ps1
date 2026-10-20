$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem

$deck = (Resolve-Path 'C:\ai\projects\magnifier\output\태양계_대학원_강의_애니메이션_최종.pptx').Path
$zip = [System.IO.Compression.ZipFile]::Open($deck, [System.IO.Compression.ZipArchiveMode]::Update)
$updated = 0

try {
    $slideEntries = @($zip.Entries | Where-Object { $_.FullName -match '^ppt/slides/slide\d+\.xml$' })
    foreach ($entry in $slideEntries) {
        $reader = [System.IO.StreamReader]::new($entry.Open(), [System.Text.Encoding]::UTF8, $true)
        try {
            $xml = $reader.ReadToEnd()
        }
        finally {
            $reader.Dispose()
        }

        if ($xml -match '<p:transition\b') {
            continue
        }

        $transition = '<p:transition spd="med" advClick="1"><p:fade/></p:transition>'
        if ($xml.Contains('<p:timing')) {
            $updatedXml = [regex]::Replace($xml, '(?=<p:timing)', $transition, 1)
        }
        elseif ($xml.Contains('<p:extLst')) {
            $updatedXml = [regex]::Replace($xml, '(?=<p:extLst)', $transition, 1)
        }
        else {
            $updatedXml = $xml.Replace('</p:sld>', "$transition</p:sld>")
        }

        $stream = $entry.Open()
        try {
            $stream.SetLength(0)
            $writer = [System.IO.StreamWriter]::new($stream, [System.Text.UTF8Encoding]::new($false))
            try {
                $writer.Write($updatedXml)
            }
            finally {
                $writer.Dispose()
            }
        }
        finally {
            $stream.Dispose()
        }
        $updated += 1
    }
}
finally {
    $zip.Dispose()
}

Write-Output "Applied fade transitions to $updated slide XML parts."

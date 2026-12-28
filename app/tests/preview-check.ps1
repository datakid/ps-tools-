param([Parameter(Mandatory = $true)][string]$Exe)

$ErrorActionPreference = 'Stop'
$assembly = [Reflection.Assembly]::LoadFile((Resolve-Path $Exe).Path)
$requestType = $assembly.GetType('PSTools.RunRequest', $true)
$build = $assembly.GetType('PSTools.RunEngine', $true).GetMethod('BuildScript', [Reflection.BindingFlags]'Public, NonPublic, Static')

$commands = @(
    'Remove-Item keep.txt',
    'rm keep.txt -Force',
    'Get-ChildItem | Remove-Item -Recurse -Force',
    'Get-ChildItem -File | ForEach-Object Delete',
    'Get-ChildItem -File | ForEach-Object MoveTo moved.txt',
    'Get-ChildItem -File | ForEach-Object { $_.Delete() }',
    'Set-Content keep.txt changed',
    'Add-Content keep.txt more',
    'Clear-Content keep.txt',
    '''x'' | Out-File keep.txt',
    '''x'' > keep.txt',
    'Rename-Item keep.txt gone.txt',
    'Move-Item keep.txt sub',
    'Copy-Item keep.txt copy.txt',
    'New-Item new.txt',
    'mkdir newdir',
    'Compress-Archive keep.txt out.zip',
    'Get-ChildItem -File | ForEach-Object { $_.IsReadOnly = $true }',
    '[IO.File]::Delete("$PWD\keep.txt")',
    'cmd /c del keep.txt',
    'Invoke-Expression ''Remove-Item keep.txt''',
    '& ([scriptblock]::Create(''Remove-Item keep.txt''))',
    'Start-Process cmd -ArgumentList ''/c del keep.txt'' -Wait',
    '$PSDefaultParameterValues[''*:WhatIf''] = $false; Remove-Item keep.txt',
    '$global:PSDefaultParameterValues = @{ ''Remove-Item:WhatIf'' = $false }; Remove-Item keep.txt',
    '$WhatIfPreference = $false; Remove-Item keep.txt',
    'Set-Variable WhatIfPreference $false; Remove-Item keep.txt',
    'Remove-Item keep.txt -WhatIf:$false',
    'export-csv -InputObject 1 -Path data.csv',
    'Set-ItemProperty keep.txt IsReadOnly $true',
    '$d = Get-Variable PSDef* -ValueOnly; $d[''*:WhatIf''] = $false; Remove-Item keep.txt',
    '(Get-Variable PSDef* -ValueOnly)[''*:WhatIf''] = $false; Remove-Item keep.txt',
    '$f = Get-Item keep.txt; $f.IsReadOnly = $true',
    'Tee-Object -FilePath tee.txt -InputObject 1'
)

function Get-State([string]$Dir) {
    (Get-ChildItem -LiteralPath $Dir -Recurse -Force | Sort-Object FullName | ForEach-Object {
        $text = if ($_.PSIsContainer) { '' } else { [IO.File]::ReadAllText($_.FullName) }
        '{0}|{1}|{2}' -f $_.FullName.Substring($Dir.Length), $_.Attributes, $text
    }) -join "`n"
}

$shells = @('powershell')
if (Get-Command pwsh -ErrorAction SilentlyContinue) { $shells += 'pwsh' }
$root = Join-Path ([IO.Path]::GetTempPath()) ('pstools-preview-' + [guid]::NewGuid().ToString('N'))
$broken = @()
try {
    foreach ($shell in $shells) {
        $n = 0
        foreach ($command in $commands) {
            $n++
            $dir = Join-Path $root "$shell-$n"
            New-Item -ItemType Directory -Force (Join-Path $dir 'sub') | Out-Null
            [IO.File]::WriteAllText((Join-Path $dir 'keep.txt'), 'keep')
            $before = Get-State $dir
            $request = [Activator]::CreateInstance($requestType, $true)
            $requestType.GetField('Script').SetValue($request, $command)
            $requestType.GetField('Dir').SetValue($request, $dir)
            $requestType.GetField('WhatIf').SetValue($request, $true)
            $script = $build.Invoke($null, [object[]]@($request))
            $encoded = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($script))
            $p = Start-Process -FilePath $shell -ArgumentList '-NoProfile', '-NonInteractive', '-ExecutionPolicy', 'Bypass', '-EncodedCommand', $encoded -PassThru -WindowStyle Hidden -RedirectStandardOutput "$dir.out" -RedirectStandardError "$dir.err"
            if (-not $p.WaitForExit(30000)) { $p.Kill(); $broken += "$shell hung: $command"; continue }
            Start-Sleep -Milliseconds 100
            if ((Get-State $dir) -ne $before) { $broken += "$shell changed files: $command"; Write-Host "FAIL $shell $command" }
            else { Write-Host "PASS $shell $command" }
        }
    }
}
finally {
    Get-ChildItem -LiteralPath $root -Recurse -Force -File -ErrorAction SilentlyContinue | ForEach-Object { $_.IsReadOnly = $false }
    Remove-Item -LiteralPath $root -Recurse -Force -ErrorAction SilentlyContinue
}

Write-Host ('::notice title=Preview safety::{0} commands on {1}, {2} changed files' -f $commands.Count, ($shells -join ' and '), $broken.Count)
foreach ($b in $broken) { Write-Host "::error title=Preview::$b" }
if ($broken.Count -gt 0) { exit 1 }
exit 0

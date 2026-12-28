using System.Text;

namespace PSTools
{
    static class PreviewGuard
    {
        public const int BlockedExit = 3;

        static readonly string[] Lines =
        {
            "$__pt = $null; $__pe = $null; $__why = ''",
            "$__ast = [System.Management.Automation.Language.Parser]::ParseInput($__src, [ref]$__pt, [ref]$__pe)",
            "if ($__pe.Count -gt 0) { $__why = 'it does not parse: ' + $__pe[0].Message }",
            "if ($__src -match 'PSDefaultParameterValues') { $__why = 'it changes the default parameters of commands' }",
            "$__verbs = 'Get','Where','ForEach','Sort','Select','Measure','Group','Format','Write','Test','Compare','Join','Split','Resolve','ConvertTo','ConvertFrom'",
            "$__plain = 'Set-Location','Push-Location','Pop-Location','Out-Null','Out-String','Out-Default','Import-Csv','Start-Sleep'",
            "$__funcs = 'mkdir','Compress-Archive','Expand-Archive'",
            "$__calls = 'ToString','Trim','TrimStart','TrimEnd','Split','Contains','StartsWith','EndsWith','ToLower','ToUpper','Substring','PadLeft','PadRight','IndexOf','AddDays','AddHours','AddMinutes','AddMonths'",
            "$__types = 'int','int32','long','int64','double','decimal','string','char','bool','datetime','timespan','version','regex','array','hashtable','ordered','pscustomobject','int[]','string[]'",
            "foreach ($__n in $__ast.FindAll({ $true }, $true)) {",
            "  if ($__why) { break }",
            "  if ($__n -is [System.Management.Automation.Language.CommandAst]) {",
            "    $__c = $__n.GetCommandName()",
            "    if (-not $__c) { $__why = 'it picks a command while running: ' + $__n.Extent.Text; break }",
            "    if ($__c -eq '?') { $__c = 'Where-Object' }",
            "    if ($__c -match '[*?\\[\\]]') { $__why = $__c + ' cannot be checked'; break }",
            "    foreach ($__p in $__n.CommandElements) {",
            "      if ($__p -is [System.Management.Automation.Language.CommandParameterAst] -and $__p.ParameterName -match '^(wh|wi$)') { if ($__p.Argument) { $__why = 'it sets -WhatIf itself' } }",
            "      if ($__p -is [System.Management.Automation.Language.VariableExpressionAst] -and $__p.Splatted) { $__why = 'it passes hidden parameters with @' + $__p.VariablePath.UserPath }",
            "    }",
            "    if ($__why) { break }",
            "    $__i = Get-Command -Name $__c -ErrorAction SilentlyContinue | Select-Object -First 1",
            "    if ($__i -is [System.Management.Automation.AliasInfo]) { $__i = $__i.ResolvedCommand }",
            "    if ($null -eq $__i) { $__why = $__c + ' was not found'; break }",
            "    $__good = $false",
            "    if ($__i.CommandType -eq 'Cmdlet') {",
            "      if ($__plain -contains $__i.Name) { $__good = $true }",
            "      elseif ($__verbs -contains $__i.Verb -and $__i.ModuleName -like 'Microsoft.PowerShell.*') { $__good = $true }",
            "      elseif ($__i.Parameters.ContainsKey('WhatIf')) { $__good = $true }",
            "    }",
            "    elseif ($__i.CommandType -eq 'Function' -and $__funcs -contains $__i.Name) { $__good = $true }",
            "    if (-not $__good) { $__why = $__c + ' has no preview and would really run' }",
            "  }",
            "  elseif ($__n -is [System.Management.Automation.Language.InvokeMemberExpressionAst]) {",
            "    $__m = $__n.Member.Value",
            "    $__good = (-not $__n.Static) -and $__m -and ($__calls -contains $__m)",
            "    if (-not $__n.Static -and $__m -eq 'Replace' -and $__n.Expression -is [System.Management.Automation.Language.MemberExpressionAst] -and 'Name','BaseName','FullName','Extension' -contains $__n.Expression.Member.Value) { $__good = $true }",
            "    if (-not $__good) { $__why = 'it calls a method that has no preview: ' + $__n.Extent.Text }",
            "  }",
            "  elseif ($__n -is [System.Management.Automation.Language.AssignmentStatementAst]) {",
            "    $__deep = $__n.Left.Find({ param($__a) $__a -is [System.Management.Automation.Language.MemberExpressionAst] -or $__a -is [System.Management.Automation.Language.IndexExpressionAst] }, $true)",
            "    if ($__deep -or $__n.Left.Extent.Text -match 'Preference') { $__why = 'it changes a value directly: ' + $__n.Extent.Text }",
            "  }",
            "  elseif ($__n -is [System.Management.Automation.Language.VariableExpressionAst]) {",
            "    if ($__n.VariablePath.IsDriveQualified -and $__n.VariablePath.DriveName -ne 'env') { $__why = 'it uses a file or function as a variable: ' + $__n.Extent.Text }",
            "  }",
            "  elseif ($__n -is [System.Management.Automation.Language.TypeConstraintAst]) {",
            "    if ($__types -notcontains $__n.TypeName.FullName) { $__why = 'it converts to a type that has no preview: ' + $__n.Extent.Text }",
            "  }",
            "  elseif ($__n -is [System.Management.Automation.Language.BinaryExpressionAst]) {",
            "    if ($__n.Operator -eq 'As') { $__why = 'it converts with -as: ' + $__n.Extent.Text }",
            "  }",
            "  elseif ($__n -is [System.Management.Automation.Language.FileRedirectionAst]) {",
            "    if ($__n.Location.Extent.Text -ne '$null') { $__why = 'it writes a file with >' }",
            "  }",
            "}",
            "if ($__why) { [Console]::Error.WriteLine('No preview for this command, so nothing was run: ' + $__why); exit 3 }",
            "$global:WhatIfPreference = $true"
        };

        public static string Script(string command)
        {
            var sb = new StringBuilder();
            sb.AppendLine("$__src = " + Placeholders.Quote(command, ActionShell.PowerShell));
            foreach (string line in Lines) sb.AppendLine(line);
            return sb.ToString();
        }
    }
}

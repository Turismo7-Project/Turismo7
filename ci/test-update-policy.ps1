# FEAT-RT-297: compile the production version policy without Windows Forms.
$ErrorActionPreference = 'Stop'
$source = Get-Content -Raw -LiteralPath "$PSScriptRoot/../loader/Version.cs"
Add-Type -TypeDefinition ($source + @'
public static class PolicyCheck {
    public static bool Allows(string current, string target) {
        return Turismo7.LauncherVersion.CanInstall(current, target);
    }
}
'@)
$cases = @(
    @('1.0.0','1.0.0',$true),
    @('1.0.9','1.0.10',$true),
    @('1.0.10','1.0.9',$false),
    @('2.0.1','1.0.0',$false),
    @('1.0.0','1.1.0-rc.1',$false),
    @('1.0.0','1.01.0',$false),
    @('1.0.0','2147483648.0.0',$false),
    @('','1.0.0',$false)
)
foreach ($case in $cases) {
    if ([PolicyCheck]::Allows($case[0], $case[1]) -ne $case[2]) {
        throw "Policy failed for $case"
    }
}
Write-Host "$($cases.Count) version checks passed"

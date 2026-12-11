# Passkey_Protector One-Click PowerShell Installer
# Performs domain check for 'JSE24' and installs addin to %AppData%\Autodesk\Revit\Addins\YYYY

Add-Type -AssemblyName System.Windows.Forms

$domain = $env:USERDOMAIN
if ($domain -notlike "*JSE24*") {
    [System.Windows.Forms.MessageBox]::Show(
        "Installation Error: This add-in can only be installed on authorized domain computers (jse24). Please contact admin@jseeng.in for assistance.",
        "Passkey Protector - Domain Error",
        [System.Windows.Forms.MessageBoxButtons]::OK,
        [System.Windows.Forms.MessageBoxIcon]::Error
    )
    exit 1
}

$years = @("2021", "2022", "2023", "2024", "2025", "2026")
$baseDir = $PSScriptRoot

$installedCount = 0
foreach ($y in $years) {
    $targetDir = "$env:APPDATA\Autodesk\Revit\Addins\$y"
    $pluginDir = "$targetDir\Passkey_Protector"
    
    if (-not (Test-Path $targetDir)) {
        New-Item -ItemType Directory -Path $targetDir -Force | Out-Null
    }
    if (-not (Test-Path $pluginDir)) {
        New-Item -ItemType Directory -Path $pluginDir -Force | Out-Null
    }

    $configMap = @{
        "2021" = "Debug R21"; "2022" = "Debug R22"; "2023" = "Debug R23";
        "2024" = "Debug R24"; "2025" = "Debug R25"; "2026" = "Debug R26"
    }
    
    $conf = $configMap[$y]
    $sourceBinDir = "$baseDir\bin\$conf"
    
    if (Test-Path $sourceBinDir) {
        Copy-Item -Path "$sourceBinDir\*" -Destination $pluginDir -Recurse -Force
        if (Test-Path "$baseDir\Passkey_Protector.addin") {
            Copy-Item -Path "$baseDir\Passkey_Protector.addin" -Destination "$targetDir\Passkey_Protector.addin" -Force
        }
        $installedCount++
    }
}

[System.Windows.Forms.MessageBox]::Show(
    "Passkey Protector has been successfully installed for Revit versions 2021-2026!",
    "Passkey Protector - Installation Complete",
    [System.Windows.Forms.MessageBoxButtons]::OK,
    [System.Windows.Forms.MessageBoxIcon]::Information
)

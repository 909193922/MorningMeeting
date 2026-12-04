# Generates Release signing keystores and MSBuild props for Leader / Display APKs.
param(
    [switch]$Force,
    [string]$StorePass = "MorningMeetingV2@2026",
    [string]$KeyPass = "MorningMeetingV2@2026"
)

$ErrorActionPreference = "Stop"
$here = $PSScriptRoot

function Find-Keytool {
    $keytool = Get-Command keytool -ErrorAction SilentlyContinue
    if ($keytool) { return $keytool.Source }
    $candidates = @(
        "$env:JAVA_HOME\bin\keytool.exe",
        "${env:ProgramFiles}\Android\Android Studio\jbr\bin\keytool.exe"
    )
    foreach ($c in $candidates) {
        if (Test-Path $c) { return $c }
    }
    $glob = Get-ChildItem "${env:ProgramFiles}\Java\*\bin\keytool.exe" -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($glob) { return $glob.FullName }
    throw "keytool not found. Install JDK or Android Studio and add keytool to PATH."
}

function New-KeystoreIfNeeded(
    [string]$Keytool,
    [string]$KeystorePath,
    [string]$Alias,
    [string]$Dname
) {
    if ((Test-Path $KeystorePath) -and -not $Force) {
        Write-Host "Skip existing keystore: $KeystorePath"
        return
    }
    if (Test-Path $KeystorePath) { Remove-Item $KeystorePath -Force }
    Write-Host "Creating keystore: $KeystorePath"
    & $Keytool -genkeypair -v `
        -keystore $KeystorePath `
        -alias $Alias `
        -keyalg RSA -keysize 2048 -validity 10000 `
        -storepass $StorePass -keypass $KeyPass `
        -dname $Dname
}

function Write-SigningProps(
    [string]$PropsPath,
    [string]$KeystoreFileName,
    [string]$Alias
) {
    $content = @"
<Project>
  <PropertyGroup Condition="'`$(Configuration)' == 'Release'">
    <AndroidKeyStore>true</AndroidKeyStore>
    <AndroidSigningKeyStore>`$(MSBuildThisFileDirectory)$KeystoreFileName</AndroidSigningKeyStore>
    <AndroidSigningKeyAlias>$Alias</AndroidSigningKeyAlias>
    <AndroidSigningKeyPass>$KeyPass</AndroidSigningKeyPass>
    <AndroidSigningStorePass>$StorePass</AndroidSigningStorePass>
  </PropertyGroup>
</Project>
"@
    Set-Content -Path $PropsPath -Value $content -Encoding UTF8
    Write-Host "Wrote props: $PropsPath"
}

$keytool = Find-Keytool
$dname = "CN=HL Mando MorningMeeting, OU=Mobile, O=HL Mando, L=Local, ST=Local, C=CN"

New-KeystoreIfNeeded -Keytool $keytool `
    -KeystorePath (Join-Path $here "morningmeeting-leader.keystore") `
    -Alias "leader" -Dname $dname

New-KeystoreIfNeeded -Keytool $keytool `
    -KeystorePath (Join-Path $here "morningmeeting-display.keystore") `
    -Alias "display" -Dname $dname

Write-SigningProps (Join-Path $here "Android.Signing.Leader.props") "morningmeeting-leader.keystore" "leader"
Write-SigningProps (Join-Path $here "Android.Signing.Display.props") "morningmeeting-display.keystore" "display"

$meta = @{
    generatedAt = (Get-Date).ToString("o")
    leaderKeystore = "morningmeeting-leader.keystore"
    displayKeystore = "morningmeeting-display.keystore"
} | ConvertTo-Json
Set-Content (Join-Path $here "signing.local.json") $meta -Encoding UTF8

Write-Host "Done. Run dotnet publish -c Release -f net10.0-android for Leader/Display."

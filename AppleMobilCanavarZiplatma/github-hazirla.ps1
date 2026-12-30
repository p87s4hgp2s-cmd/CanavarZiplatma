# GitHub'a gönderilecek temiz kopyayı hazırlar. İmza anahtarları, rekorlar ve APK'lar kopyaya girmez.
$kok = (Resolve-Path "$PSScriptRoot\..").Path
$hedef = 'D:\AppleAraclari\github-paketi'
$dosyalar = 'CanavarZiplatma\Oyun.cs', 'CanavarZiplatma\RekorListesi.cs', 'MobilCanavarZiplatma\Cizer.cs'
robocopy "$PSScriptRoot" "$hedef\AppleMobilCanavarZiplatma" /MIR /XD bin obj .vs iphone-sonuc* /XF *.zip /NFL /NDL /NJH /NJS | Out-Null
foreach ($d in $dosyalar) {
    New-Item -ItemType Directory -Force (Split-Path "$hedef\$d") | Out-Null
    Copy-Item -LiteralPath "$kok\$d" "$hedef\$d" -Force
}
New-Item -ItemType Directory -Force "$hedef\.github\workflows" | Out-Null
Copy-Item -LiteralPath "$PSScriptRoot\mac-derleme.yml" "$hedef\.github\workflows\mac-derleme.yml" -Force
Write-Output "Hazır: $hedef"

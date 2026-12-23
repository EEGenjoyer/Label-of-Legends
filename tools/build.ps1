$ErrorActionPreference='Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)
Add-Type -AssemblyName System.IO.Compression.FileSystem
function Restore-PackageArchive($key,$package,$version,$sha){
 $archive=Join-Path $PWD "build/cache/$key.zip"
 if(!(Test-Path $archive)){
  Invoke-WebRequest -UseBasicParsing -Uri "https://api.nuget.org/v3-flatcontainer/$package/$version/$package.$version.nupkg" -OutFile $archive
 }
 if((Get-FileHash $archive -Algorithm SHA256).Hash -ne $sha){throw "Checksum mismatch. Remove $archive and retry."}
 $folder=Join-Path $PWD "build/cache/$sha"
 if(!(Test-Path $folder)){
  $temp="$folder-$([guid]::NewGuid())"
  [IO.Compression.ZipFile]::ExtractToDirectory($archive,$temp)
  Move-Item -LiteralPath $temp -Destination $folder
 }
 return $folder
}
New-Item -ItemType Directory -Force build/cache | Out-Null
$refs=Restore-PackageArchive refs microsoft.windows.sdk.contracts 10.0.19041.1 7DC674587605F02B0B22266071834DD6E23EFAEED0D615C2A7F1C2601C18698D
$pdfium=Restore-PackageArchive pdfium bblanchon.pdfium.win32 161.0.8218 70204AFEA33724DC1286827A79DA5DE6F8F4C4B02D0DF00EFB5D5CE5C25F1784
$out=Join-Path $PWD 'build/Label of Legends'
New-Item -ItemType Directory -Force "$out/_Training/assets","$out/Samples","$out/Licences" | Out-Null
Copy-Item -LiteralPath "$pdfium/runtimes/win-x64/native/pdfium.dll",assets/exercise.template,assets/NeuroTrain.ico -Destination $out
Copy-Item -LiteralPath LICENSE -Destination $out
Copy-Item -LiteralPath Samples/Animal_cell_en.png,Samples/Animal_cell_fr.png,Samples/CREDITS.txt -Destination "$out/Samples"
Copy-Item -LiteralPath Licences/Apache-2.0.txt,Licences/Lucide-LICENSE.txt,Licences/PDFium-LICENSE.txt,Licences/NOTICES.txt -Destination "$out/Licences"
# Match the exact Windows x64 release and preserve all upstream licence files.
if((Get-FileHash "$out/pdfium.dll").Hash -ne '11D98455FB929224AE006EE7FF4166ACD8E251A76BD258938E8BAF8A4458D710'){
 throw 'PDFium changed. Review the matching notices before packaging.'
}
$entries=Get-Content 'Licences/PDFium.sha256'
if($entries.Count -ne 21){throw 'Incomplete PDFium licence manifest'}
foreach($entry in $entries){
 if($entry -notmatch '^([a-f0-9]{64}) (LICENSE|licenses/[a-z0-9_-]+\.[a-z0-9]+)$'){throw 'Invalid notice manifest'}
 $hash=$Matches[1]
 $name=$Matches[2]
 $dest="$out/Licences/PDFium/$name"
 New-Item -ItemType Directory -Force (Split-Path $dest) | Out-Null
 Copy-Item -LiteralPath "Licences/PDFium/$name" -Destination $dest
 if((Get-FileHash -LiteralPath $dest).Hash -ne $hash){throw "PDFium notice mismatch: $name"}
}
foreach($name in 'closed.cur','open.cur','point.cur','folder.png','file-image.png','file-code.png','file-text.png'){
 Copy-Item -LiteralPath "assets/$name" -Destination "$out/_Training/assets"
}
$files=Get-ChildItem src -Filter *.cs | Select-Object -ExpandProperty FullName
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /define:STUDENT /reference:System.Runtime.dll /reference:System.Runtime.InteropServices.WindowsRuntime.dll /reference:System.Threading.Tasks.dll /reference:System.Collections.dll /reference:System.Runtime.WindowsRuntime.dll "/reference:$refs\ref\netstandard2.0\Windows.Foundation.FoundationContract.winmd" "/reference:$refs\ref\netstandard2.0\Windows.Foundation.UniversalApiContract.winmd" /target:winexe /platform:x64 /win32icon:assets\NeuroTrain.ico "/out:$out\Label of Legends.exe" /reference:System.Web.Extensions.dll /reference:System.Xml.Linq.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll $files
if($LASTEXITCODE){throw 'Build failed'}




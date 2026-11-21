$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$out = Join-Path $root 'SalvaInstallaDriver.exe'
& $csc /nologo /target:winexe /platform:x64 /optimize+ `
  "/out:$out" `
  "/win32icon:$root\src\driver.ico" `
  "/win32manifest:$root\src\app.manifest" `
  /r:System.dll /r:System.Core.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll `
  "$root\src\Program.cs" "$root\src\Services.cs" "$root\src\MainForm.cs"
if ($LASTEXITCODE -ne 0) { throw "Compilazione non riuscita: $LASTEXITCODE" }
Write-Host "Creato $out"
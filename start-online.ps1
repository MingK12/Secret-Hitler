$ErrorActionPreference = "Stop"

Write-Host "A compilar e iniciar SecretHitler.Web (.NET 10) na porta 5000..." -ForegroundColor Green
$env:ASPNETCORE_URLS = "http://0.0.0.0:5000"
$serverJob = Start-Process -FilePath "dotnet" -ArgumentList "run", "--project", "SecretHitler.Web/SecretHitler.Web.csproj", "--no-launch-profile" -NoNewWindow -PassThru

Start-Sleep -Seconds 3

try {
  if (Get-Command cloudflared -ErrorAction SilentlyContinue) {
    Write-Host "A abrir Cloudflare Quick Tunnel (copia o URL https://...trycloudflare.com abaixo):" -ForegroundColor Cyan
    cloudflared tunnel --url http://localhost:5000
  } elseif (Get-Command ssh -ErrorAction SilentlyContinue) {
    Write-Host "Cloudflared nao encontrado. A abrir tunel via localhost.run (copia o URL https://...):" -ForegroundColor Cyan
    ssh -o StrictHostKeyChecking=accept-new -R 80:localhost:5000 nokey@localhost.run
  } else {
    Write-Host "Servidor a correr em http://localhost:5000. Instala cloudflared (winget install Cloudflare.cloudflared) para partilhar online." -ForegroundColor Yellow
    Wait-Process -Id $serverJob.Id
  }
} finally {
  if ($serverJob -and -not $serverJob.HasExited) {
    Stop-Process -Id $serverJob.Id -Force
  }
}

# Dừng toàn bộ Producer và Consumer đang chạy ngầm
Get-Process -Name "VnExpressCrawler.Producer" -ErrorAction SilentlyContinue | Stop-Process -Force
Get-Process -Name "VnExpressCrawler.Consumer" -ErrorAction SilentlyContinue | Stop-Process -Force
Write-Host "Đã dừng Producer và Consumer." -ForegroundColor Green

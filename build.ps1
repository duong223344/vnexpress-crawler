# Dừng app trước, rồi build — tránh lỗi file bị khóa
& "$PSScriptRoot\stop.ps1"
dotnet build "$PSScriptRoot\VnExpressCrawler.sln"

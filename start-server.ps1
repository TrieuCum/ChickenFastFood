# Script khởi động FastFoodApi và hiển thị thông tin kết nối

Write-Host "=== FastFoodApi Server ===" -ForegroundColor Green
Write-Host ""

# Lấy IP của máy
$ipAddresses = Get-NetIPAddress -AddressFamily IPv4 | Where-Object { 
    $_.IPAddress -notlike "127.*" -and 
    $_.IPAddress -notlike "169.254.*" 
} | Select-Object -ExpandProperty IPAddress

Write-Host "IP của máy bạn:" -ForegroundColor Cyan
foreach ($ip in $ipAddresses) {
    Write-Host "  - $ip" -ForegroundColor White
}

Write-Host "`nNgười khác có thể truy cập qua:" -ForegroundColor Cyan
Write-Host "  - HTTP:  http://$($ipAddresses[0]):64001" -ForegroundColor Yellow
Write-Host "  - HTTPS: https://$($ipAddresses[0]):64000" -ForegroundColor Yellow

Write-Host "`nĐang khởi động server..." -ForegroundColor Green
Write-Host "Nhấn Ctrl+C để dừng server`n" -ForegroundColor Magenta

# Chạy ứng dụng
dotnet run

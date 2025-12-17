# Script mở Firewall cho FastFoodApi
# Chạy với quyền Administrator

Write-Host "=== Mở Firewall cho FastFoodApi ===" -ForegroundColor Green

# Mở port HTTP 64001
Write-Host "Đang mở port 64001 (HTTP)..." -ForegroundColor Yellow
New-NetFirewallRule -DisplayName "FastFoodApi HTTP" -Direction Inbound -LocalPort 64001 -Protocol TCP -Action Allow -ErrorAction SilentlyContinue

# Mở port HTTPS 64000
Write-Host "Đang mở port 64000 (HTTPS)..." -ForegroundColor Yellow
New-NetFirewallRule -DisplayName "FastFoodApi HTTPS" -Direction Inbound -LocalPort 64000 -Protocol TCP -Action Allow -ErrorAction SilentlyContinue

# Hiển thị IP của máy
$ipAddresses = Get-NetIPAddress -AddressFamily IPv4 | Where-Object { $_.IPAddress -notlike "127.*" -and $_.IPAddress -notlike "169.254.*" } | Select-Object -ExpandProperty IPAddress

Write-Host "`n=== Thành công! ===" -ForegroundColor Green
Write-Host "Firewall đã được mở cho các port:" -ForegroundColor Cyan
Write-Host "  - HTTP:  port 64001" -ForegroundColor White
Write-Host "  - HTTPS: port 64000" -ForegroundColor White
Write-Host "`nIP của máy bạn:" -ForegroundColor Cyan
foreach ($ip in $ipAddresses) {
    Write-Host "  - $ip" -ForegroundColor White
}
Write-Host "`nNgười khác có thể truy cập qua:" -ForegroundColor Cyan
Write-Host "  - HTTP:  http://$($ipAddresses[0]):64001" -ForegroundColor Yellow
Write-Host "  - HTTPS: https://$($ipAddresses[0]):64000" -ForegroundColor Yellow
Write-Host "`nLưu ý: Nếu dùng HTTPS, trình duyệt sẽ cảnh báo vì certificate tự ký." -ForegroundColor Magenta
Write-Host "       Nhấn 'Advanced' -> 'Proceed to site' để tiếp tục." -ForegroundColor Magenta


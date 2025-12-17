# Hướng Dẫn Mở Host Cho Người Khác Truy Cập

## 📋 Mục Lục
1. [Cấu hình ứng dụng](#1-cấu-hình-ứng-dụng)
2. [Mở Firewall](#2-mở-firewall)
3. [Lấy IP của máy](#3-lấy-ip-của-máy)
4. [Truy cập từ máy khác](#4-truy-cập-từ-máy-khác)
5. [Truy cập từ Internet (Port Forwarding)](#5-truy-cập-từ-internet-port-forwarding)

---

## 1. Cấu hình ứng dụng

### ✅ Đã cấu hình sẵn
File `Properties/launchSettings.json` đã được cập nhật để bind vào `0.0.0.0` thay vì `localhost`, cho phép truy cập từ mạng LAN.

---

## 2. Mở Firewall

### Cách 1: Dùng Script PowerShell (Khuyến nghị)

1. **Mở PowerShell với quyền Administrator:**
   - Nhấn `Win + X`
   - Chọn "Windows PowerShell (Admin)" hoặc "Terminal (Admin)"

2. **Chạy script:**
   ```powershell
   cd "C:\Users\admin\Documents\C# 6\FastFoodApi_Assignment\FastFoodApi_Assignment\FastFoodApi\FastFoodApi"
   .\open-firewall.ps1
   ```

### Cách 2: Mở Firewall thủ công

1. Mở **Windows Defender Firewall**:
   - Tìm "Windows Defender Firewall" trong Start Menu
   - Chọn "Advanced settings"

2. Tạo rule mới:
   - Click "Inbound Rules" → "New Rule"
   - Chọn "Port" → Next
   - Chọn "TCP" → "Specific local ports": `64000,64001` → Next
   - Chọn "Allow the connection" → Next
   - Chọn tất cả (Domain, Private, Public) → Next
   - Đặt tên: "FastFoodApi" → Finish

---

## 3. Lấy IP của máy

### Cách 1: Dùng PowerShell
```powershell
ipconfig
```
Tìm dòng **IPv4 Address** (ví dụ: `192.168.1.100`)

### Cách 2: Dùng Command Prompt
```cmd
ipconfig
```

### Cách 3: Dùng Settings
1. Mở **Settings** → **Network & Internet**
2. Chọn mạng bạn đang dùng (WiFi hoặc Ethernet)
3. Xem **IPv4 address**

---

## 4. Truy cập từ máy khác

### Trên cùng mạng LAN (WiFi/Router)

1. **Chạy ứng dụng:**
   ```powershell
   dotnet run
   ```

2. **Lấy IP của máy server** (ví dụ: `192.168.1.100`)

3. **Từ máy khác, mở trình duyệt và truy cập:**
   - **HTTP:** `http://192.168.1.100:64001`
   - **HTTPS:** `https://192.168.1.100:64000`

   ⚠️ **Lưu ý:** Nếu dùng HTTPS, trình duyệt sẽ cảnh báo vì certificate tự ký. Nhấn "Advanced" → "Proceed to site" để tiếp tục.

### Kiểm tra kết nối

Từ máy khác, ping thử:
```cmd
ping 192.168.1.100
```

Nếu ping được → mạng OK, tiếp tục truy cập web.

---

## 5. Truy cập từ Internet (Port Forwarding)

⚠️ **Cảnh báo bảo mật:** Chỉ làm khi cần thiết. Mở port ra Internet có rủi ro bảo mật.

### Bước 1: Lấy IP Public
Truy cập: https://whatismyipaddress.com/

### Bước 2: Cấu hình Router (Port Forwarding)

1. **Đăng nhập vào Router:**
   - Mở trình duyệt: `http://192.168.1.1` (hoặc IP của router)
   - Đăng nhập với username/password (thường là `admin/admin`)

2. **Tìm Port Forwarding/Virtual Server:**
   - Thường ở mục "Advanced" → "Port Forwarding" hoặc "NAT"
   - Tạo rule mới:
     - **Service Name:** FastFoodApi
     - **External Port:** 64001 (hoặc port khác)
     - **Internal IP:** IP của máy server (ví dụ: 192.168.1.100)
     - **Internal Port:** 64001
     - **Protocol:** TCP
     - **Save/Apply**

3. **Truy cập từ Internet:**
   - Người khác truy cập: `http://[IP_PUBLIC]:64001`
   - Ví dụ: `http://123.45.67.89:64001`

### Bước 3: Cấu hình Firewall Router
Đảm bảo router firewall cho phép port 64001.

---

## 🔧 Troubleshooting

### ❌ Không truy cập được từ máy khác

1. **Kiểm tra Firewall:**
   ```powershell
   Get-NetFirewallRule -DisplayName "FastFoodApi*"
   ```

2. **Kiểm tra ứng dụng đang chạy:**
   - Xem console output khi chạy `dotnet run`
   - Phải thấy: `Now listening on: http://0.0.0.0:64001`

3. **Kiểm tra IP:**
   - Đảm bảo máy server và máy client cùng mạng (cùng WiFi/router)

4. **Thử telnet từ máy khác:**
   ```cmd
   telnet 192.168.1.100 64001
   ```
   Nếu kết nối được → port mở OK.

### ❌ Lỗi "Connection refused"

- Ứng dụng chưa chạy hoặc đã tắt
- Firewall chưa mở port
- IP không đúng

### ❌ Lỗi "This site can't be reached"

- Kiểm tra IP có đúng không
- Kiểm tra máy server và client có cùng mạng không
- Thử ping IP server

---

## 📝 Ghi chú

- **Development:** Dùng HTTP (port 64001) cho đơn giản
- **Production:** Nên dùng HTTPS với certificate hợp lệ
- **Security:** Không nên mở port ra Internet nếu không cần thiết
- **Performance:** Rate limiting đã được cấu hình (100 req/phút/IP)

---

## 🚀 Quick Start

```powershell
# 1. Mở firewall (chạy với Admin)
.\open-firewall.ps1

# 2. Lấy IP
ipconfig

# 3. Chạy ứng dụng
dotnet run

# 4. Từ máy khác, truy cập:
# http://[IP_CUA_BAN]:64001
```

---

**Chúc bạn thành công! 🎉**


# Hướng dẫn Deploy FastFood API lên Hosting

## Tổng quan

Hướng dẫn này sẽ giúp bạn deploy FastFood API lên các nền tảng hosting phổ biến.

## Yêu cầu

- .NET 8.0 Runtime hoặc SDK
- SQL Server hoặc SQL Server Express
- Web server (IIS, Nginx, hoặc Kestrel)
- SSL Certificate (cho HTTPS)

---

## 1. Chuẩn bị Project

### 1.1. Cấu hình Production

Cập nhật `appsettings.json` hoặc tạo `appsettings.Production.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=YOUR_SERVER;Database=FastFoodDb;User Id=YOUR_USER;Password=YOUR_PASSWORD;TrustServerCertificate=True;"
  },
  "Jwt": {
    "Key": "YOUR_SECRET_KEY_AT_LEAST_32_CHARACTERS_LONG_FOR_PRODUCTION",
    "Issuer": "FastFoodApi",
    "Audience": "FastFoodApiUsers",
    "ExpireMinutes": 1440
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*"
}
```

**Lưu ý quan trọng:**
- Thay đổi JWT Key thành một chuỗi ngẫu nhiên mạnh (ít nhất 32 ký tự)
- Cập nhật connection string với thông tin database thực tế
- Không commit file này vào Git nếu chứa thông tin nhạy cảm

### 1.2. Build Project

```bash
# Build cho production
dotnet publish -c Release -o ./publish

# Hoặc với self-contained deployment
dotnet publish -c Release -r win-x64 --self-contained -o ./publish
```

---

## 2. Deploy lên Windows Server với IIS

### 2.1. Cài đặt Prerequisites

1. **Cài đặt .NET 8.0 Hosting Bundle:**
   - Download từ: https://dotnet.microsoft.com/download/dotnet/8.0
   - Cài đặt `Microsoft .NET 8.0 Hosting Bundle`

2. **Cài đặt SQL Server:**
   - SQL Server Express hoặc Full version
   - Tạo database và user

### 2.2. Cấu hình IIS

1. **Tạo Application Pool:**
   - Mở IIS Manager
   - Right-click "Application Pools" → "Add Application Pool"
   - Name: `FastFoodApi`
   - .NET CLR Version: `No Managed Code`
   - Managed Pipeline Mode: `Integrated`

2. **Tạo Website:**
   - Right-click "Sites" → "Add Website"
   - Site name: `FastFoodApi`
   - Application pool: `FastFoodApi`
   - Physical path: Đường dẫn đến thư mục `publish`
   - Binding:
     - Type: `http` hoặc `https`
     - IP address: `All Unassigned`
     - Port: `80` (http) hoặc `443` (https)
     - Host name: `your-domain.com` (nếu có)

3. **Cấu hình SSL:**
   - Mua SSL certificate hoặc dùng Let's Encrypt
   - Bind certificate trong IIS Site Bindings

### 2.3. Cấu hình Permissions

```powershell
# Cấp quyền cho IIS_IUSRS
icacls "C:\path\to\publish" /grant "IIS_IUSRS:(OI)(CI)F" /T
```

### 2.4. Cấu hình web.config (nếu cần)

Tạo file `web.config` trong thư mục publish:

```xml
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <location path="." inheritInChildApplications="false">
    <system.webServer>
      <handlers>
        <add name="aspNetCore" path="*" verb="*" modules="AspNetCoreModuleV2" resourceType="Unspecified" />
      </handlers>
      <aspNetCore processPath="dotnet" 
                  arguments=".\FastFoodApi.dll" 
                  stdoutLogEnabled="false" 
                  stdoutLogFile=".\logs\stdout" 
                  hostingModel="inprocess" />
    </system.webServer>
  </location>
</configuration>
```

### 2.5. Chạy Migrations

```bash
# Tạo database và tables
dotnet ef database update

# Hoặc chạy SQL script từ file database.sql
```

---

## 3. Deploy lên Linux với Nginx

### 3.1. Cài đặt Prerequisites

```bash
# Cài đặt .NET 8.0 Runtime
wget https://dot.net/v1/dotnet-install.sh
chmod +x dotnet-install.sh
./dotnet-install.sh --version 8.0.0

# Cài đặt Nginx
sudo apt update
sudo apt install nginx -y

# Cài đặt SQL Server (hoặc PostgreSQL/MySQL)
# Xem hướng dẫn tại: https://docs.microsoft.com/sql/linux
```

### 3.2. Deploy Application

```bash
# Tạo thư mục cho app
sudo mkdir -p /var/www/fastfoodapi
sudo chown -R $USER:$USER /var/www/fastfoodapi

# Copy files từ publish folder
cp -r ./publish/* /var/www/fastfoodapi/

# Tạo systemd service
sudo nano /etc/systemd/system/fastfoodapi.service
```

**Nội dung file service:**

```ini
[Unit]
Description=FastFood API
After=network.target

[Service]
Type=notify
ExecStart=/usr/bin/dotnet /var/www/fastfoodapi/FastFoodApi.dll
Restart=always
RestartSec=10
KillSignal=SIGINT
SyslogIdentifier=fastfoodapi
User=www-data
Environment=ASPNETCORE_ENVIRONMENT=Production
Environment=ASPNETCORE_URLS=http://localhost:5000

[Install]
WantedBy=multi-user.target
```

### 3.3. Cấu hình Nginx

```bash
sudo nano /etc/nginx/sites-available/fastfoodapi
```

**Nội dung:**

```nginx
server {
    listen 80;
    server_name your-domain.com www.your-domain.com;

    # Redirect HTTP to HTTPS
    return 301 https://$server_name$request_uri;
}

server {
    listen 443 ssl http2;
    server_name your-domain.com www.your-domain.com;

    ssl_certificate /etc/letsencrypt/live/your-domain.com/fullchain.pem;
    ssl_certificate_key /etc/letsencrypt/live/your-domain.com/privkey.pem;

    # Security headers
    add_header X-Content-Type-Options "nosniff" always;
    add_header X-Frame-Options "DENY" always;
    add_header X-XSS-Protection "1; mode=block" always;

    location / {
        proxy_pass http://localhost:5000;
        proxy_http_version 1.1;
        proxy_set_header Upgrade $http_upgrade;
        proxy_set_header Connection keep-alive;
        proxy_set_header Host $host;
        proxy_set_header X-Real-IP $remote_addr;
        proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
        proxy_set_header X-Forwarded-Proto $scheme;
        proxy_cache_bypass $http_upgrade;
    }

    # Static files
    location /wwwroot {
        alias /var/www/fastfoodapi/wwwroot;
        expires 30d;
        add_header Cache-Control "public, immutable";
    }
}
```

### 3.4. Enable và Start Services

```bash
# Enable và start app service
sudo systemctl enable fastfoodapi
sudo systemctl start fastfoodapi

# Enable site và restart Nginx
sudo ln -s /etc/nginx/sites-available/fastfoodapi /etc/nginx/sites-enabled/
sudo nginx -t
sudo systemctl restart nginx

# Check status
sudo systemctl status fastfoodapi
```

### 3.5. Cài đặt SSL với Let's Encrypt

```bash
# Cài đặt Certbot
sudo apt install certbot python3-certbot-nginx -y

# Lấy certificate
sudo certbot --nginx -d your-domain.com -d www.your-domain.com

# Auto-renewal
sudo certbot renew --dry-run
```

---

## 4. Deploy lên Cloud Platforms

### 4.1. Azure App Service

1. **Tạo App Service:**
   ```bash
   az webapp create --resource-group myResourceGroup \
                    --plan myAppServicePlan \
                    --name fastfoodapi \
                    --runtime "DOTNET|8.0"
   ```

2. **Deploy:**
   ```bash
   az webapp deployment source config-zip \
     --resource-group myResourceGroup \
     --name fastfoodapi \
     --src ./publish.zip
   ```

3. **Cấu hình Connection String:**
   - Azure Portal → App Service → Configuration
   - Thêm connection string: `DefaultConnection`

4. **Cấu hình App Settings:**
   - Thêm JWT settings vào App Settings

### 4.2. AWS Elastic Beanstalk

1. **Cài đặt EB CLI:**
   ```bash
   pip install awsebcli
   ```

2. **Khởi tạo:**
   ```bash
   eb init -p "64bit Amazon Linux 2 v2.0.0 running .NET Core" fastfoodapi
   eb create fastfoodapi-env
   ```

3. **Deploy:**
   ```bash
   eb deploy
   ```

4. **Cấu hình Environment Variables:**
   ```bash
   eb setenv ConnectionStrings__DefaultConnection="YOUR_CONNECTION_STRING"
   eb setenv Jwt__Key="YOUR_JWT_KEY"
   ```

### 4.3. Heroku

1. **Cài đặt Heroku CLI**

2. **Tạo Procfile:**
   ```
   web: dotnet FastFoodApi.dll --urls http://0.0.0.0:$PORT
   ```

3. **Deploy:**
   ```bash
   heroku create fastfoodapi
   heroku config:set ConnectionStrings__DefaultConnection="YOUR_CONNECTION_STRING"
   heroku config:set Jwt__Key="YOUR_JWT_KEY"
   git push heroku main
   ```

---

## 5. Database Setup

### 5.1. Tạo Database

```sql
CREATE DATABASE FastFoodDb;
GO

USE FastFoodDb;
GO

-- Chạy script từ file database.sql
```

### 5.2. Chạy Migrations

```bash
# Nếu dùng Entity Framework Migrations
dotnet ef database update

# Hoặc chạy SQL script trực tiếp
sqlcmd -S YOUR_SERVER -d FastFoodDb -i database.sql
```

---

## 6. Security Checklist

- [ ] Đổi JWT Key thành giá trị ngẫu nhiên mạnh
- [ ] Cấu hình HTTPS và SSL certificate
- [ ] Cập nhật connection string với credentials an toàn
- [ ] Cấu hình firewall (chỉ mở port 80, 443)
- [ ] Disable Swagger trong production (nếu cần)
- [ ] Cấu hình CORS đúng với domain của bạn
- [ ] Enable logging và monitoring
- [ ] Setup backup cho database
- [ ] Cấu hình rate limiting phù hợp
- [ ] Review và test tất cả endpoints

---

## 7. Monitoring và Logging

### 7.1. Application Insights (Azure)

```csharp
// Thêm vào Program.cs
builder.Services.AddApplicationInsightsTelemetry();
```

### 7.2. Logging

Cấu hình logging trong `appsettings.Production.json`:

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "Microsoft.EntityFrameworkCore": "Error"
    }
  }
}
```

---

## 8. Troubleshooting

### Lỗi 500 Internal Server Error

1. Check logs:
   ```bash
   # Linux
   sudo journalctl -u fastfoodapi -f
   
   # Windows
   # Check Event Viewer hoặc logs folder
   ```

2. Check database connection
3. Check file permissions
4. Check environment variables

### Lỗi 502 Bad Gateway

1. Check app service đang chạy:
   ```bash
   sudo systemctl status fastfoodapi
   ```

2. Check port configuration
3. Check firewall rules

### Database Connection Issues

1. Verify connection string
2. Check SQL Server đang chạy
3. Check firewall rules cho SQL Server port (1433)
4. Verify credentials

---

## 9. Maintenance

### Update Application

```bash
# Build mới
dotnet publish -c Release -o ./publish

# Copy files lên server
# Restart service
sudo systemctl restart fastfoodapi
```

### Backup Database

```bash
# SQL Server
sqlcmd -S YOUR_SERVER -Q "BACKUP DATABASE FastFoodDb TO DISK='backup.bak'"
```

---

## 10. Performance Optimization

1. **Enable Response Compression:**
   ```csharp
   builder.Services.AddResponseCompression();
   app.UseResponseCompression();
   ```

2. **Enable Caching:**
   ```csharp
   builder.Services.AddMemoryCache();
   ```

3. **Database Indexing:**
   - Thêm indexes cho các cột thường query

4. **CDN cho Static Files:**
   - Sử dụng CDN cho wwwroot files

---

## Support

Nếu gặp vấn đề, kiểm tra:
- Application logs
- Server logs
- Database logs
- Network connectivity
- SSL certificate status

---

## Tài liệu tham khảo

- [ASP.NET Core Deployment](https://docs.microsoft.com/aspnet/core/host-and-deploy/)
- [.NET 8.0 Documentation](https://docs.microsoft.com/dotnet/)
- [Nginx Configuration](https://nginx.org/en/docs/)
- [IIS Configuration](https://docs.microsoft.com/iis/)

# FastFood API - RESTful API với ASP.NET Core 8.0

## Mô tả

FastFood API là một RESTful API được xây dựng bằng ASP.NET Core 8.0, cung cấp các chức năng quản lý hệ thống fast food với các tính năng bảo mật tiên tiến.

## Tính năng

### Core Features
- ✅ **Dependency Injection** - Sử dụng DI pattern cho tất cả services
- ✅ **JWT Authentication** - Xác thực và phân quyền với JWT tokens
- ✅ **Rate Limiting** - Bảo vệ API khỏi abuse (100 requests/phút)
- ✅ **Input Validation & Sanitization** - Validate và sanitize tất cả input
- ✅ **HTTPS Support** - Hỗ trợ HTTPS với security headers
- ✅ **Swagger Documentation** - API documentation tự động

### Business Features
- Quản lý món ăn (Food Items)
- Quản lý combo
- Quản lý đơn hàng (Orders)
- Quản lý người dùng (Users)
- Tìm kiếm và lọc món ăn
- Phân quyền Admin/Customer

### Frontend Features
- Vue.js 3 với Composition API
- Lifecycle Hooks (onMounted, onBeforeUnmount, watch)
- Form Validation
- Responsive UI
- Real-time order status updates

## Công nghệ sử dụng

### Backend
- ASP.NET Core 8.0
- Entity Framework Core 8.0
- SQL Server
- JWT Authentication
- FluentValidation
- Swagger/OpenAPI

### Frontend
- Vue.js 3
- Axios
- HTML5/CSS3

## Cài đặt

### Prerequisites
- .NET 8.0 SDK
- SQL Server hoặc SQL Server Express
- Visual Studio 2022 hoặc VS Code

### Steps

1. **Clone repository:**
   ```bash
   git clone <repository-url>
   cd FastFoodApi
   ```

2. **Cấu hình database:**
   - Cập nhật connection string trong `appsettings.json`
   - Chạy script `database.sql` để tạo database và tables

3. **Restore packages:**
   ```bash
   dotnet restore
   ```

4. **Run application:**
   ```bash
   dotnet run
   ```

5. **Truy cập:**
   - API: `https://localhost:5001` hoặc `http://localhost:5000`
   - Swagger UI: `https://localhost:5001/swagger`
   - Frontend: `https://localhost:5001`

## Cấu trúc Project

```
FastFoodApi/
├── Data/
│   └── AppDbContext.cs          # Database context
├── DTOs/
│   └── Requests.cs              # Request DTOs
├── Middleware/
│   ├── InputSanitizationMiddleware.cs
│   └── RateLimitingMiddleware.cs
├── Models/
│   ├── User.cs
│   ├── FoodItem.cs
│   ├── Order.cs
│   └── ...
├── Services/
│   ├── IAuthService.cs
│   ├── AuthService.cs
│   ├── IFoodService.cs
│   ├── FoodService.cs
│   └── ...
├── Validators/
│   ├── RegisterRequestValidator.cs
│   ├── LoginRequestValidator.cs
│   └── ...
├── wwwroot/
│   ├── app.js                   # Vue.js application
│   ├── index.html
│   └── styles.css
├── Program.cs                   # Main entry point
└── appsettings.json            # Configuration
```

## Dependency Injection

Tất cả services được đăng ký trong `Program.cs`:

```csharp
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IFoodService, FoodService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IComboService, ComboService>();
```

## API Endpoints

### Authentication
- `POST /api/auth/register` - Đăng ký
- `POST /api/auth/login` - Đăng nhập

### Foods (Public)
- `GET /api/foods` - Lấy danh sách món ăn
- `GET /api/foods/{id}` - Lấy món ăn theo ID
- `GET /api/search?q={query}` - Tìm kiếm
- `GET /api/search/advanced` - Tìm kiếm nâng cao

### Orders (Authenticated)
- `POST /api/orders` - Tạo đơn hàng
- `GET /api/orders/my` - Lấy đơn hàng của tôi
- `GET /api/orders/{id}` - Lấy chi tiết đơn hàng

### Admin Endpoints
- `POST /api/admin/fooditems` - Tạo món ăn
- `PUT /api/admin/fooditems/{id}` - Cập nhật món ăn
- `DELETE /api/admin/fooditems/{id}` - Xóa món ăn
- `GET /api/admin/users` - Lấy danh sách users
- `GET /api/admin/orders` - Lấy danh sách đơn hàng

Xem chi tiết tại [API_DOCUMENTATION.md](./API_DOCUMENTATION.md)

## Security Features

### 1. JWT Authentication
- Token-based authentication
- Configurable expiration time
- Role-based authorization

### 2. Rate Limiting
- 100 requests per minute per IP
- Token bucket algorithm
- HTTP 429 response when exceeded

### 3. Input Validation
- FluentValidation cho tất cả requests
- Sanitization middleware
- Email, URL, username validation

### 4. HTTPS & Security Headers
- HTTPS enforcement
- X-Content-Type-Options
- X-Frame-Options
- X-XSS-Protection
- Referrer-Policy

## Frontend - Vue.js

### Lifecycle Hooks
- `onMounted` - Khởi tạo data khi component mount
- `onBeforeUnmount` - Cleanup khi component unmount
- `watch` - Theo dõi thay đổi của reactive data

### Form Handling
- Client-side validation
- Error messages
- Real-time validation feedback

### Example:
```javascript
// Lifecycle hook
onMounted(async () => {
    await checkAuth();
    await loadFoods();
});

// Form validation
const validateLoginForm = () => {
    const errors = {};
    if (!loginForm.value.username.trim()) {
        errors.username = 'Username is required';
    }
    return Object.keys(errors).length === 0;
};
```

## Testing

### Test với Swagger
1. Truy cập `/swagger`
2. Click "Authorize" và nhập JWT token
3. Test các endpoints trực tiếp

### Test với Postman/cURL
```bash
# Login
curl -X POST https://localhost:5001/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"username":"admin","password":"admin"}'

# Get foods (with token)
curl -X GET https://localhost:5001/api/foods \
  -H "Authorization: Bearer YOUR_TOKEN"
```

## Deployment

Xem hướng dẫn chi tiết tại [DEPLOYMENT_GUIDE.md](./DEPLOYMENT_GUIDE.md)

### Quick Deploy
```bash
# Build
dotnet publish -c Release -o ./publish

# Deploy to server
# Copy publish folder to server
# Configure IIS/Nginx
# Setup database
```

## Configuration

### appsettings.json
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=...;Database=FastFoodDb;..."
  },
  "Jwt": {
    "Key": "YOUR_SECRET_KEY",
    "Issuer": "FastFoodApi",
    "Audience": "FastFoodApiUsers",
    "ExpireMinutes": 1440
  }
}
```

## Troubleshooting

### Lỗi Database Connection
- Kiểm tra connection string
- Đảm bảo SQL Server đang chạy
- Check firewall rules

### Lỗi JWT Authentication
- Kiểm tra JWT Key trong appsettings.json
- Verify token format trong request header
- Check token expiration

### Rate Limiting Issues
- Kiểm tra IP address
- Verify rate limit configuration
- Check middleware order

## Contributing

1. Fork the project
2. Create feature branch
3. Commit changes
4. Push to branch
5. Create Pull Request

## License

This project is licensed under the MIT License.

## Author

FastFood API Team

## Support

- Email: support@fastfoodapi.com
- Documentation: [API_DOCUMENTATION.md](./API_DOCUMENTATION.md)
- Deployment: [DEPLOYMENT_GUIDE.md](./DEPLOYMENT_GUIDE.md)
# ChickenFastFood

# So Sánh Code Trước và Sau Khi Thêm Các Tính Năng

## 📋 Tổng Quan

Tài liệu này giải thích sự khác biệt giữa code **TRƯỚC** và **SAU** khi thêm các tính năng:
1. Dependency Injection
2. Lifecycle Hooks & Form Handling
3. Bảo mật REST API (JWT, Rate Limiting, HTTPS, Input Validation & Sanitization)

---

## 1. 🔧 DEPENDENCY INJECTION (DI)

### ❌ TRƯỚC (Không có DI):

```csharp
// Program.cs - Code cũ
app.MapPost("/api/auth/login", async (AppDbContext db, JwtService jwtService, LoginRequest req) =>
{
    // Logic trực tiếp trong endpoint
    var user = await db.Users.FirstOrDefaultAsync(u => u.Username == req.Username);
    if (user == null) return Results.Unauthorized();
    
    // Kiểm tra password trực tiếp
    var isValidPassword = req.Password == req.Username || 
                         user.PasswordHash == req.Username + "_hashed_password_placeholder";
    
    if (!isValidPassword) return Results.Unauthorized();
    
    // Tạo token trực tiếp
    var token = jwtService.GenerateToken(user);
    return Results.Ok(new { token, user });
});
```

**Vấn đề:**
- ❌ Logic business nằm trong endpoint → khó test, khó maintain
- ❌ Code lặp lại nhiều nơi
- ❌ Khó thay đổi implementation (ví dụ: đổi cách hash password)
- ❌ Không có abstraction → tight coupling

### ✅ SAU (Có DI):

```csharp
// Program.cs - Code mới
// 1. Đăng ký services với DI Container
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IPasswordHasher, PasswordHasher>();
builder.Services.AddScoped<IFoodService, FoodService>();
builder.Services.AddScoped<IOrderService, OrderService>();

// 2. Endpoint chỉ gọi service
app.MapPost("/api/auth/login", async (IAuthService authService, LoginRequest req) =>
{
    var result = await authService.LoginAsync(req);
    if (!result.Success) return Results.Unauthorized();
    return Results.Ok(new { token = result.Token, user = result.User });
});
```

**Lợi ích:**
- ✅ **Separation of Concerns**: Logic business tách riêng trong services
- ✅ **Testability**: Dễ dàng mock services để test
- ✅ **Maintainability**: Thay đổi logic chỉ cần sửa 1 chỗ
- ✅ **Flexibility**: Dễ thay đổi implementation (ví dụ: đổi PasswordHasher)
- ✅ **Reusability**: Services có thể dùng lại ở nhiều nơi

**Cấu trúc mới:**
```
Services/
├── IAuthService.cs          ← Interface (contract)
├── AuthService.cs           ← Implementation
├── IFoodService.cs
├── FoodService.cs
├── IOrderService.cs
├── OrderService.cs
└── ...
```

---

## 2. 🎯 LIFECYCLE HOOKS & FORM HANDLING

### ❌ TRƯỚC (Vue.js cơ bản):

```javascript
// app.js - Code cũ
const { createApp, ref, computed, onMounted } = Vue;

createApp({
    setup() {
        const loginForm = ref({ username: '', password: '' });
        
        async function handleLogin() {
            // Không có validation
            loading.value = true;
            try {
                await apiService.login(loginForm.value);
                // ...
            } catch (err) {
                error.value = err.message;
            } finally {
                loading.value = false;
            }
        }
        
        // Chỉ có onMounted cơ bản
        onMounted(async () => {
            await loadFoods();
        });
        
        return { loginForm, handleLogin, ... };
    }
}).mount('#app');
```

**Vấn đề:**
- ❌ Không có form validation
- ❌ Không có cleanup khi component unmount
- ❌ Không theo dõi thay đổi form để clear errors
- ❌ Memory leaks (timers, event listeners không được cleanup)

### ✅ SAU (Vue.js nâng cao):

```javascript
// app.js - Code mới
const { createApp, ref, computed, onMounted, onBeforeUnmount, watch } = Vue;

createApp({
    setup() {
        const loginForm = ref({ username: '', password: '' });
        const formErrors = ref({ login: {} });
        
        // ✅ Form Validation
        const validateLoginForm = () => {
            const errors = {};
            if (!loginForm.value.username.trim()) {
                errors.username = 'Tên đăng nhập là bắt buộc';
            }
            if (!loginForm.value.password) {
                errors.password = 'Mật khẩu là bắt buộc';
            }
            formErrors.value.login = errors;
            return Object.keys(errors).length === 0;
        };
        
        // ✅ Watch form changes để clear errors
        watch(() => loginForm.value.username, () => {
            if (formErrors.value.login.username) 
                delete formErrors.value.login.username;
        });
        
        async function handleLogin() {
            // ✅ Validate trước khi submit
            if (!validateLoginForm()) {
                showToast('Vui lòng kiểm tra lại thông tin', 'error');
                return;
            }
            // ...
        }
        
        // ✅ Lifecycle Hooks đầy đủ
        let clickOutsideHandler = null;
        let orderUpdateInterval = null;
        
        onMounted(async () => {
            console.log('App mounted - initializing...');
            await checkAuth();
            await loadFoods();
            
            // Setup event listeners
            clickOutsideHandler = (e) => { /* ... */ };
            document.addEventListener('click', clickOutsideHandler);
            
            // Setup periodic updates
            orderUpdateInterval = setInterval(async () => {
                await loadMyOrders();
            }, 30000);
        });
        
        // ✅ Cleanup khi unmount
        onBeforeUnmount(() => {
            console.log('App unmounting - cleaning up...');
            if (clickOutsideHandler) {
                document.removeEventListener('click', clickOutsideHandler);
            }
            if (orderUpdateInterval) {
                clearInterval(orderUpdateInterval);
            }
        });
        
        return { loginForm, formErrors, handleLogin, ... };
    }
}).mount('#app');
```

**Lợi ích:**
- ✅ **Form Validation**: Validate input trước khi submit
- ✅ **Real-time Error Clearing**: Tự động clear errors khi user nhập
- ✅ **Lifecycle Management**: Proper cleanup để tránh memory leaks
- ✅ **Better UX**: User biết lỗi ngay lập tức
- ✅ **Resource Management**: Cleanup timers, event listeners

---

## 3. 🔒 BẢO MẬT REST API

### ❌ TRƯỚC (Bảo mật cơ bản):

```csharp
// Program.cs - Code cũ
var app = builder.Build();

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();

// Endpoints không có validation
app.MapPost("/api/auth/register", async (AppDbContext db, RegisterRequest req) =>
{
    // Không validate input
    if (await db.Users.AnyAsync(u => u.Username == req.Username))
        return Results.Conflict();
    
    // Không sanitize input
    var user = new User
    {
        Username = req.Username,  // Có thể chứa XSS
        Email = req.Email,        // Không validate format
        PasswordHash = req.Password + "_hash"  // Không hash đúng cách
    };
    
    db.Users.Add(user);
    await db.SaveChangesAsync();
    return Results.Created($"/api/users/{user.Id}", user);
});
```

**Vấn đề:**
- ❌ Không có Rate Limiting → dễ bị DDoS
- ❌ Không có Input Validation → SQL Injection, XSS risk
- ❌ Không có Input Sanitization → XSS attacks
- ❌ HTTPS không được enforce
- ❌ Không có Security Headers

### ✅ SAU (Bảo mật đầy đủ):

```csharp
// Program.cs - Code mới

// 1. ✅ FluentValidation
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<RegisterRequestValidator>();

// 2. ✅ Register Services với DI
builder.Services.AddScoped<IInputValidationService, InputValidationService>();

var app = builder.Build();

// 3. ✅ Security Headers Middleware
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["X-XSS-Protection"] = "1; mode=block";
    context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    
    // ✅ Enforce HTTPS trong production
    if (!context.Request.IsHttps && !app.Environment.IsDevelopment())
    {
        context.Response.Redirect($"https://{context.Request.Host}...", permanent: true);
        return;
    }
    await next();
});

// 4. ✅ Rate Limiting Middleware
app.UseMiddleware<RateLimitingMiddleware>();  // 100 requests/phút

// 5. ✅ Input Sanitization Middleware
app.UseMiddleware<InputSanitizationMiddleware>();

// 6. ✅ Endpoints với Validation
app.MapPost("/api/auth/register", async (IAuthService authService, RegisterRequest req) =>
{
    // FluentValidation tự động validate req
    // Nếu không hợp lệ → trả về 400 Bad Request
    
    var result = await authService.RegisterAsync(req);
    // AuthService sử dụng IInputValidationService để sanitize
    if (!result.Success)
        return Results.BadRequest(new { message = result.ErrorMessage });
    
    return Results.Created($"/api/users/{result.User!.Id}", new { 
        token = result.Token, 
        user = result.User 
    });
});
```

**Các lớp bảo mật mới:**

#### A. Rate Limiting & Throttling
```csharp
// Middleware/RateLimitingMiddleware.cs
public class RateLimitingMiddleware
{
    // Token Bucket Algorithm
    // Giới hạn: 100 requests/phút mỗi IP
    // Trả về HTTP 429 nếu vượt quá
}
```

**Lợi ích:**
- ✅ Bảo vệ khỏi DDoS attacks
- ✅ Bảo vệ khỏi brute force attacks
- ✅ Đảm bảo fair usage

#### B. Input Validation
```csharp
// Validators/RegisterRequestValidator.cs
public class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.Username)
            .NotEmpty()
            .MinimumLength(3)
            .MaximumLength(20)
            .Matches(@"^[a-zA-Z0-9_]+$");  // Chỉ cho phép chữ, số, underscore
        
        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress();  // Validate email format
        
        RuleFor(x => x.Password)
            .NotEmpty()
            .MinimumLength(6);
    }
}
```

**Lợi ích:**
- ✅ Ngăn chặn invalid data vào database
- ✅ Ngăn chặn SQL Injection (với parameterized queries)
- ✅ Ngăn chặn XSS (validate format)

#### C. Input Sanitization
```csharp
// Services/InputValidationService.cs
public class InputValidationService : IInputValidationService
{
    public string SanitizeString(string? input)
    {
        // Remove HTML tags
        var sanitized = Regex.Replace(input, @"<[^>]*>", string.Empty);
        // Remove dangerous characters
        sanitized = Regex.Replace(sanitized, @"[<>""'&]", string.Empty);
        return sanitized.Trim();
    }
}
```

**Lợi ích:**
- ✅ Loại bỏ HTML tags (ngăn XSS)
- ✅ Loại bỏ ký tự đặc biệt nguy hiểm
- ✅ Clean data trước khi lưu database

#### D. HTTPS Enforcement
```csharp
// Tự động redirect HTTP → HTTPS trong production
if (!context.Request.IsHttps && !app.Environment.IsDevelopment())
{
    context.Response.Redirect($"https://{context.Request.Host}...", permanent: true);
}
```

**Lợi ích:**
- ✅ Encrypt data trong transit
- ✅ Bảo vệ credentials
- ✅ Ngăn man-in-the-middle attacks

#### E. Security Headers
```csharp
context.Response.Headers["X-Content-Type-Options"] = "nosniff";      // Ngăn MIME sniffing
context.Response.Headers["X-Frame-Options"] = "DENY";               // Ngăn clickjacking
context.Response.Headers["X-XSS-Protection"] = "1; mode=block";     // XSS protection
context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
```

**Lợi ích:**
- ✅ Ngăn MIME type confusion attacks
- ✅ Ngăn clickjacking
- ✅ Tăng cường XSS protection
- ✅ Bảo vệ privacy (referrer policy)

---

## 📊 BẢNG SO SÁNH TỔNG QUAN

| Tính Năng | TRƯỚC | SAU |
|-----------|-------|-----|
| **Dependency Injection** | ❌ Logic trong endpoints | ✅ Services với interfaces |
| **Code Organization** | ❌ Monolithic | ✅ Layered architecture |
| **Testability** | ❌ Khó test | ✅ Dễ test với mocks |
| **Form Validation** | ❌ Không có | ✅ Client-side + Server-side |
| **Lifecycle Management** | ❌ Chỉ onMounted | ✅ onMounted + onBeforeUnmount + watch |
| **Rate Limiting** | ❌ Không có | ✅ 100 req/min per IP |
| **Input Validation** | ❌ Không có | ✅ FluentValidation |
| **Input Sanitization** | ❌ Không có | ✅ Sanitize HTML, special chars |
| **HTTPS Enforcement** | ❌ Optional | ✅ Enforced in production |
| **Security Headers** | ❌ Không có | ✅ X-Content-Type-Options, X-Frame-Options, etc. |
| **Error Handling** | ❌ Cơ bản | ✅ Chi tiết với logging |
| **Password Hashing** | ❌ Plain text/demo | ✅ SHA256 hashing |

---

## 🎯 LỢI ÍCH TỔNG THỂ

### 1. **Maintainability (Dễ bảo trì)**
- Code được tổ chức rõ ràng, dễ tìm và sửa
- Thay đổi logic chỉ cần sửa 1 chỗ (service layer)

### 2. **Security (Bảo mật)**
- Bảo vệ khỏi các attacks phổ biến (XSS, SQL Injection, DDoS)
- Input được validate và sanitize
- HTTPS được enforce

### 3. **Performance (Hiệu năng)**
- Rate limiting ngăn abuse
- Proper resource cleanup (không memory leaks)

### 4. **User Experience (Trải nghiệm)**
- Form validation real-time
- Error messages rõ ràng
- Loading states được quản lý tốt

### 5. **Scalability (Khả năng mở rộng)**
- Dễ thêm features mới (chỉ cần implement interface)
- Dễ thay đổi implementation (DI)
- Code có thể tái sử dụng

---

## 📝 VÍ DỤ CỤ THỂ

### Ví dụ 1: Thêm tính năng mới

**TRƯỚC:**
```csharp
// Phải sửa nhiều endpoints
app.MapPost("/api/orders", async (AppDbContext db, ...) => {
    // Logic tạo order
});
app.MapGet("/api/orders/my", async (AppDbContext db, ...) => {
    // Logic lấy orders
});
// ... phải sửa ở nhiều nơi
```

**SAU:**
```csharp
// Chỉ cần implement IOrderService
public class OrderService : IOrderService
{
    // Tất cả logic ở đây
}

// Endpoints chỉ gọi service
app.MapPost("/api/orders", async (IOrderService orderService, ...) => {
    return await orderService.CreateOrderAsync(...);
});
```

### Ví dụ 2: Test

**TRƯỚC:**
```csharp
// Khó test vì phải setup database, HTTP context
[Test]
public void TestLogin() {
    // Phải tạo AppDbContext, JwtService, ...
    // Phải setup HTTP request
    // Rất phức tạp!
}
```

**SAU:**
```csharp
// Dễ test với mocks
[Test]
public void TestLogin() {
    var mockAuthService = new Mock<IAuthService>();
    mockAuthService.Setup(x => x.LoginAsync(It.IsAny<LoginRequest>()))
        .ReturnsAsync((true, "token", user, null));
    
    // Test endpoint với mock service
    // Đơn giản và nhanh!
}
```

---

## 🚀 KẾT LUẬN

Sau khi thêm các tính năng, code đã trở nên:
- ✅ **An toàn hơn**: Bảo vệ khỏi attacks
- ✅ **Tổ chức tốt hơn**: Clean architecture với DI
- ✅ **Dễ maintain hơn**: Separation of concerns
- ✅ **Dễ test hơn**: Mockable services
- ✅ **User-friendly hơn**: Form validation, error handling
- ✅ **Production-ready**: Rate limiting, HTTPS, security headers

Code hiện tại đã sẵn sàng cho production với các best practices!

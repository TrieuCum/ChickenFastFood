# FastFood API Documentation

## Tổng quan

FastFood API là một RESTful API được xây dựng bằng ASP.NET Core 8.0, cung cấp các chức năng quản lý hệ thống fast food với các tính năng bảo mật tiên tiến.

## Base URL

```
Production: https://your-domain.com
Development: https://localhost:5001 hoặc http://localhost:5000
```

## Xác thực (Authentication)

API sử dụng JWT (JSON Web Token) để xác thực. Để sử dụng các endpoint được bảo vệ, bạn cần:

1. Đăng nhập để nhận token
2. Gửi token trong header `Authorization` với format: `Bearer {token}`

### Ví dụ:

```http
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

## Rate Limiting

API áp dụng rate limiting để bảo vệ khỏi abuse:
- **Giới hạn**: 100 requests/phút cho mỗi IP
- **Response khi vượt quá**: HTTP 429 (Too Many Requests)

## Input Validation

Tất cả các input đều được validate và sanitize:
- Username: 3-20 ký tự, chỉ chữ cái, số và dấu gạch dưới
- Email: Format email hợp lệ
- Password: Tối thiểu 6 ký tự
- Price: Phải > 0 và <= 999999.99
- URL: Phải là URL hợp lệ (http/https)

## Endpoints

### Authentication

#### 1. Đăng ký (Register)

```http
POST /api/auth/register
Content-Type: application/json
```

**Request Body:**
```json
{
  "username": "john_doe",
  "password": "password123",
  "fullName": "John Doe",
  "email": "john@example.com"
}
```

**Response (201 Created):**
```json
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "user": {
    "id": 1,
    "username": "john_doe",
    "role": "Customer",
    "fullName": "John Doe"
  }
}
```

**Validation Errors (400 Bad Request):**
- Username đã tồn tại
- Email đã tồn tại
- Username không hợp lệ (quá ngắn, chứa ký tự đặc biệt)
- Email không hợp lệ
- Password quá ngắn

---

#### 2. Đăng nhập (Login)

```http
POST /api/auth/login
Content-Type: application/json
```

**Request Body:**
```json
{
  "username": "john_doe",
  "password": "password123"
}
```

**Response (200 OK):**
```json
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "user": {
    "id": 1,
    "username": "john_doe",
    "role": "Customer",
    "fullName": "John Doe"
  }
}
```

**Error (401 Unauthorized):**
```json
{
  "message": "Invalid username or password"
}
```

---

### Foods (Public)

#### 3. Lấy danh sách món ăn

```http
GET /api/foods
```

**Response (200 OK):**
```json
[
  {
    "id": 1,
    "name": "Burger",
    "description": "Delicious burger",
    "price": 10.99,
    "foodTypeId": 1,
    "imageUrl": "https://example.com/burger.jpg",
    "foodType": {
      "id": 1,
      "name": "Fast Food"
    }
  }
]
```

---

#### 4. Lấy món ăn theo ID

```http
GET /api/foods/{id}
```

**Response (200 OK):**
```json
{
  "id": 1,
  "name": "Burger",
  "description": "Delicious burger",
  "price": 10.99,
  "foodTypeId": 1,
  "imageUrl": "https://example.com/burger.jpg"
}
```

---

#### 5. Tìm kiếm món ăn

```http
GET /api/search?q=burger
```

**Response (200 OK):**
```json
[
  {
    "id": 1,
    "name": "Burger",
    "price": 10.99
  }
]
```

---

#### 6. Tìm kiếm nâng cao

```http
GET /api/search/advanced?name=burger&minPrice=5&maxPrice=20&foodTypeId=1
```

**Query Parameters:**
- `name` (optional): Tên món ăn
- `minPrice` (optional): Giá tối thiểu
- `maxPrice` (optional): Giá tối đa
- `foodTypeId` (optional): ID loại món ăn
- `description` (optional): Mô tả

---

### Combos (Public)

#### 7. Lấy danh sách combo

```http
GET /api/combos
```

---

#### 8. Lấy combo theo ID

```http
GET /api/combos/{id}
```

---

### User (Authenticated)

#### 9. Lấy thông tin user hiện tại

```http
GET /api/me
Authorization: Bearer {token}
```

**Response (200 OK):**
```json
{
  "id": 1,
  "username": "john_doe",
  "fullName": "John Doe",
  "email": "john@example.com",
  "role": "Customer",
  "avatarUrl": "https://example.com/avatar.jpg",
  "createdAt": "2024-01-01T00:00:00Z"
}
```

---

#### 10. Cập nhật profile

```http
PUT /api/me
Authorization: Bearer {token}
Content-Type: application/json
```

**Request Body:**
```json
{
  "fullName": "John Doe Updated",
  "email": "john.updated@example.com",
  "avatarUrl": "https://example.com/new-avatar.jpg"
}
```

---

### Orders (Authenticated - Customer)

#### 11. Tạo đơn hàng

```http
POST /api/orders
Authorization: Bearer {token}
Content-Type: application/json
```

**Request Body:**
```json
{
  "total": 25.99,
  "items": [
    {
      "foodItemId": 1,
      "quantity": 2,
      "unitPrice": 10.99
    },
    {
      "foodItemId": 2,
      "quantity": 1,
      "unitPrice": 4.01
    }
  ]
}
```

**Validation:**
- `total` phải > 0
- `items` không được rỗng
- Mỗi item phải có `foodItemId` > 0, `quantity` > 0 và <= 100, `unitPrice` > 0

---

#### 12. Lấy danh sách đơn hàng của tôi

```http
GET /api/orders/my
Authorization: Bearer {token}
```

---

#### 13. Lấy chi tiết đơn hàng

```http
GET /api/orders/{id}
Authorization: Bearer {token}
```

**Response (200 OK):**
```json
{
  "order": {
    "id": 1,
    "userId": 1,
    "total": 25.99,
    "status": "Preparing",
    "createdAt": "2024-01-01T00:00:00Z"
  },
  "items": [
    {
      "id": 1,
      "orderId": 1,
      "foodItemId": 1,
      "quantity": 2,
      "unitPrice": 10.99
    }
  ]
}
```

---

#### 14. Cập nhật trạng thái đơn hàng (tự động)

```http
PUT /api/orders/{id}/status?status=Delivering
Authorization: Bearer {token}
```

**Status transitions allowed:**
- `Preparing` → `Delivering`
- `Delivering` → `Delivered`

---

### Admin - Foods

#### 15. Tạo món ăn (Admin only)

```http
POST /api/admin/fooditems
Authorization: Bearer {token}
Content-Type: application/json
```

**Request Body:**
```json
{
  "name": "New Burger",
  "description": "A new burger",
  "price": 12.99,
  "foodTypeId": 1,
  "imageUrl": "https://example.com/new-burger.jpg"
}
```

---

#### 16. Cập nhật món ăn (Admin only)

```http
PUT /api/admin/fooditems/{id}
Authorization: Bearer {token}
Content-Type: application/json
```

---

#### 17. Xóa món ăn (Admin only)

```http
DELETE /api/admin/fooditems/{id}
Authorization: Bearer {token}
```

---

### Admin - Users

#### 18. Lấy danh sách users (Admin only)

```http
GET /api/admin/users
Authorization: Bearer {token}
```

---

#### 19. Lấy user theo ID (Admin only)

```http
GET /api/admin/users/{id}
Authorization: Bearer {token}
```

---

#### 20. Cập nhật user (Admin only)

```http
PUT /api/admin/users/{id}
Authorization: Bearer {token}
Content-Type: application/json
```

---

#### 21. Xóa user (Admin only)

```http
DELETE /api/admin/users/{id}
Authorization: Bearer {token}
```

**Lưu ý:** Không thể xóa Admin đang đăng nhập

---

### Admin - Combos

#### 22. Lấy danh sách combos (Admin only)

```http
GET /api/admin/combos
Authorization: Bearer {token}
```

---

#### 23. Tạo combo (Admin only)

```http
POST /api/admin/combos
Authorization: Bearer {token}
Content-Type: application/json
```

---

#### 24. Cập nhật combo (Admin only)

```http
PUT /api/admin/combos/{id}
Authorization: Bearer {token}
Content-Type: application/json
```

---

#### 25. Xóa combo (Admin only)

```http
DELETE /api/admin/combos/{id}
Authorization: Bearer {token}
```

---

### Admin - Orders

#### 26. Lấy danh sách đơn hàng (Admin only)

```http
GET /api/admin/orders?status=Preparing
Authorization: Bearer {token}
```

**Query Parameters:**
- `status` (optional): Lọc theo trạng thái

---

#### 27. Lấy chi tiết đơn hàng (Admin only)

```http
GET /api/admin/orders/{id}
Authorization: Bearer {token}
```

---

#### 28. Cập nhật trạng thái đơn hàng (Admin only)

```http
PUT /api/admin/orders/{id}/status?status=Delivered
Authorization: Bearer {token}
```

**Status values:**
- `Preparing`
- `Delivering`
- `Delivered`
- `Cancelled`

---

#### 29. Xóa đơn hàng (Admin only)

```http
DELETE /api/admin/orders/{id}
Authorization: Bearer {token}
```

---

## Error Responses

### 400 Bad Request
```json
{
  "message": "Validation error message"
}
```

### 401 Unauthorized
```json
{
  "message": "Unauthorized"
}
```

### 403 Forbidden
```json
{
  "message": "You don't have permission to perform this action"
}
```

### 404 Not Found
```json
{
  "message": "Resource not found"
}
```

### 429 Too Many Requests
```json
{
  "message": "Rate limit exceeded. Please try again later."
}
```

### 500 Internal Server Error
```json
{
  "message": "An error occurred while processing your request"
}
```

---

## Swagger Documentation

API có tích hợp Swagger UI để xem và test các endpoints:

```
https://your-domain.com/swagger
```

Swagger cung cấp:
- Danh sách đầy đủ các endpoints
- Schema của request/response
- Khả năng test trực tiếp từ browser
- Authentication với JWT token

---

## Security Features

### 1. JWT Authentication
- Token có thời gian hết hạn (mặc định: 1440 phút)
- Token được validate với issuer, audience, và signing key

### 2. Rate Limiting
- 100 requests/phút mỗi IP
- Tự động reset sau mỗi phút

### 3. Input Validation & Sanitization
- Tất cả input được validate
- HTML tags và ký tự đặc biệt được sanitize
- Email và URL format được kiểm tra

### 4. HTTPS
- HTTPS được enforce trong production
- Security headers được thêm vào response:
  - `X-Content-Type-Options: nosniff`
  - `X-Frame-Options: DENY`
  - `X-XSS-Protection: 1; mode=block`
  - `Referrer-Policy: strict-origin-when-cross-origin`

### 5. Password Hashing
- Passwords được hash bằng SHA256
- Không lưu plain text password

---

## Best Practices

1. **Luôn sử dụng HTTPS** trong production
2. **Lưu token an toàn** - không commit vào code
3. **Xử lý errors** - luôn check status code và error messages
4. **Validate input** phía client trước khi gửi request
5. **Handle rate limiting** - implement retry logic với exponential backoff
6. **Refresh token** - implement token refresh mechanism cho production

---

## Examples

### JavaScript/TypeScript

```javascript
// Login
const response = await fetch('https://api.example.com/api/auth/login', {
  method: 'POST',
  headers: {
    'Content-Type': 'application/json'
  },
  body: JSON.stringify({
    username: 'john_doe',
    password: 'password123'
  })
});

const data = await response.json();
const token = data.token;

// Get foods
const foodsResponse = await fetch('https://api.example.com/api/foods', {
  headers: {
    'Authorization': `Bearer ${token}`
  }
});

const foods = await foodsResponse.json();
```

### cURL

```bash
# Login
curl -X POST https://api.example.com/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"username":"john_doe","password":"password123"}'

# Get foods (with token)
curl -X GET https://api.example.com/api/foods \
  -H "Authorization: Bearer YOUR_TOKEN_HERE"
```

---

## Support

Nếu có vấn đề hoặc câu hỏi, vui lòng liên hệ:
- Email: support@fastfoodapi.com
- Swagger UI: https://your-domain.com/swagger

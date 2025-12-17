using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Security.Claims;
using System.Text;
using FastFoodApi.Data;
using FastFoodApi.Models;
using FastFoodApi.Services;
using FastFoodApi.Middleware;
using FastFoodApi.Validators;
using System.Threading.RateLimiting;
using FluentValidation;
using FluentValidation.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// ===== Add Services =====
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "FastFood API",
        Version = "v1",
        Description = "RESTful API for FastFood Management System with JWT Authentication, Rate Limiting, and Input Validation",
        Contact = new OpenApiContact
        {
            Name = "FastFood API Support",
            Email = "support@fastfoodapi.com"
        }
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter 'Bearer' [space] and your JWT token. Example: 'Bearer {token}'"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            new string[] {}
        }
    });
});

// DbContext
var conn = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlServer(conn));

// JWT Settings
var jwtSettings = builder.Configuration.GetSection("Jwt").Get<JwtSettings>() 
    ?? throw new InvalidOperationException("JWT settings not found in configuration");
builder.Services.AddSingleton(jwtSettings);

// ===== Dependency Injection: Register Services =====
builder.Services.AddScoped<JwtService>();
builder.Services.AddScoped<IPasswordHasher, PasswordHasher>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IFoodService, FoodService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IComboService, ComboService>();
builder.Services.AddScoped<IInputValidationService, InputValidationService>();

// FluentValidation
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<RegisterRequestValidator>();

// Authentication & Authorization
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings.Issuer,
        ValidAudience = jwtSettings.Audience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings?.Key ?? throw new InvalidOperationException("JWT Key not configured"))),
        NameClaimType = ClaimTypes.Name,
        RoleClaimType = ClaimTypes.Role
    };
    
    options.Events = new Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerEvents
    {
        OnAuthenticationFailed = context =>
        {
            Console.WriteLine($"JWT Authentication Failed: {context.Exception.Message}");
            return Task.CompletedTask;
        },
        OnTokenValidated = context =>
        {
            var claims = context.Principal?.Claims.Select(c => $"{c.Type}={c.Value}").ToList();
            Console.WriteLine($"JWT Token Validated. Claims: {string.Join(", ", claims ?? new List<string>())}");
            return Task.CompletedTask;
        }
    };
});

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Admin", policy => policy.RequireRole("Admin"));
});

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// ===== Middleware Pipeline =====
// Security Headers
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["X-XSS-Protection"] = "1; mode=block";
    context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    
    if (!context.Request.IsHttps && !app.Environment.IsDevelopment())
    {
        context.Response.Redirect($"https://{context.Request.Host}{context.Request.Path}{context.Request.QueryString}", permanent: true);
        return;
    }
    
    await next();
});

// Rate Limiting
app.UseMiddleware<RateLimitingMiddleware>();

// Input Sanitization
app.UseMiddleware<InputSanitizationMiddleware>();

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "FastFood API v1");
    c.RoutePrefix = "swagger";
});

app.UseHttpsRedirection();
app.UseCors("AllowAll");

// Serve static files (wwwroot)
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

// ===== Minimal API Endpoints with Dependency Injection =====

// Register
app.MapPost("/api/auth/register", async (IAuthService authService, RegisterRequest req) =>
{
    try
    {
        // Validate request
        if (req == null || string.IsNullOrWhiteSpace(req.Username) || string.IsNullOrWhiteSpace(req.Password))
        {
            return Results.BadRequest(new { message = "Username and password are required" });
        }

        var result = await authService.RegisterAsync(req);
        if (!result.Success)
            return Results.BadRequest(new { message = result.ErrorMessage ?? "Registration failed" });

        if (result.User == null || result.Token == null)
        {
            Console.WriteLine("Register failed: User or Token is null");
            return Results.BadRequest(new { message = "Failed to create user account" });
        }

        return Results.Created($"/api/users/{result.User.Id}", new 
        { 
            token = result.Token, 
            user = new { id = result.User.Id, username = result.User.Username, role = result.User.Role, fullName = result.User.FullName } 
        });
    }
    catch (Exception ex)
    {
        Console.WriteLine($"=== REGISTER ERROR ===");
        Console.WriteLine($"Message: {ex.Message}");
        Console.WriteLine($"Type: {ex.GetType().Name}");
        Console.WriteLine($"Stack trace: {ex.StackTrace}");
        if (ex.InnerException != null)
        {
            Console.WriteLine($"Inner exception: {ex.InnerException.Message}");
        }
        Console.WriteLine($"=====================");
        
        return Results.Problem(
            detail: ex.Message,
            statusCode: 500,
            title: "Internal Server Error"
        );
    }
})
.WithName("Register")
.WithTags("Authentication")
.Produces(201)
.Produces(400);

// Login
app.MapPost("/api/auth/login", async (IAuthService authService, LoginRequest req) =>
{
    try
    {
        // Validate request
        if (req == null || string.IsNullOrWhiteSpace(req.Username) || string.IsNullOrWhiteSpace(req.Password))
        {
            return Results.BadRequest(new { message = "Username and password are required" });
        }

        var result = await authService.LoginAsync(req);
        if (!result.Success)
        {
            return Results.Unauthorized();
        }

        if (result.User == null || result.Token == null)
        {
            Console.WriteLine("Login failed: User or Token is null");
            return Results.BadRequest(new { message = "Failed to generate token" });
        }

        return Results.Ok(new { token = result.Token, user = new { id = result.User.Id, username = result.User.Username, role = result.User.Role, fullName = result.User.FullName } });
    }
    catch (Exception ex)
    {
        Console.WriteLine($"=== LOGIN ERROR ===");
        Console.WriteLine($"Message: {ex.Message}");
        Console.WriteLine($"Type: {ex.GetType().Name}");
        Console.WriteLine($"Stack trace: {ex.StackTrace}");
        if (ex.InnerException != null)
        {
            Console.WriteLine($"Inner exception: {ex.InnerException.Message}");
        }
        Console.WriteLine($"===================");
        
        return Results.Problem(
            detail: ex.Message,
            statusCode: 500,
            title: "Internal Server Error"
        );
    }
})
.WithName("Login")
.WithTags("Authentication")
.Produces(200)
.Produces(401);

// Public: FoodItems
app.MapGet("/api/foods", async (IFoodService foodService) => 
{
    var foods = await foodService.GetAllFoodsAsync();
    return Results.Ok(foods);
})
.WithName("GetAllFoods")
.WithTags("Foods")
.Produces<List<FoodItem>>();

app.MapGet("/api/foods/{id}", async (IFoodService foodService, int id) =>
{
    var item = await foodService.GetFoodByIdAsync(id);
    return item != null ? Results.Ok(item) : Results.NotFound();
})
.WithName("GetFoodById")
.WithTags("Foods")
.Produces<FoodItem>()
.Produces(404);

app.MapGet("/api/foodtypes", async (AppDbContext db) => await db.FoodTypes.ToListAsync())
.WithName("GetFoodTypes")
.WithTags("Foods");

// Search
app.MapGet("/api/search", async (IFoodService foodService, string q) =>
{
    var list = await foodService.SearchFoodsAsync(q);
    return Results.Ok(list);
})
.WithName("SearchFoods")
.WithTags("Foods");

app.MapGet("/api/search/advanced", async (IFoodService foodService, string? name = null, decimal? minPrice = null, decimal? maxPrice = null, int? foodTypeId = null, string? description = null) =>
{
    var list = await foodService.AdvancedSearchAsync(name, minPrice, maxPrice, foodTypeId, description);
    return Results.Ok(list);
})
.WithName("AdvancedSearch")
.WithTags("Foods");

// Public: Combos
app.MapGet("/api/combos", async (IComboService comboService) =>
{
    var combos = await comboService.GetAllCombosAsync();
    return Results.Ok(combos);
})
.WithName("GetAllCombos")
.WithTags("Combos");

app.MapGet("/api/combos/{id}", async (IComboService comboService, int id) =>
{
    var combo = await comboService.GetComboByIdAsync(id);
    return combo != null ? Results.Ok(combo) : Results.NotFound();
})
.WithName("GetComboById")
.WithTags("Combos");

// Authenticated: get current user
app.MapGet("/api/me", async (IUserService userService, ClaimsPrincipal userPrincipal) =>
{
    var username = userPrincipal.Identity?.Name;
    if (username == null) return Results.Unauthorized();

    var user = await userService.GetUserByUsernameAsync(username);
    return user != null ? Results.Ok(user) : Results.NotFound();
})
.WithName("GetCurrentUser")
.WithTags("User")
.RequireAuthorization();

// Customer: Update profile
app.MapPut("/api/me", async (IUserService userService, ClaimsPrincipal userPrincipal, UpdateUserRequest req) =>
{
    var username = userPrincipal.Identity?.Name;
    if (username == null) return Results.Unauthorized();

    var user = await userService.GetUserByUsernameAsync(username);
    if (user == null) return Results.NotFound();

    var updated = await userService.UpdateUserAsync(user.Id, req);
    return updated != null ? Results.Ok(updated) : Results.BadRequest();
})
.WithName("UpdateCurrentUser")
.WithTags("User")
.RequireAuthorization();

// Customer: Create order
app.MapPost("/api/orders", async (IOrderService orderService, ClaimsPrincipal userPrincipal, OrderRequest req) =>
{
    var userIdClaim = userPrincipal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    if (userIdClaim == null || !int.TryParse(userIdClaim, out int userId))
        return Results.Unauthorized();

    var order = await orderService.CreateOrderAsync(userId, req);
    return Results.Created($"/api/orders/{order.Id}", order);
})
.WithName("CreateOrder")
.WithTags("Orders")
.RequireAuthorization();

// Customer: Get my orders
app.MapGet("/api/orders/my", async (IOrderService orderService, ClaimsPrincipal userPrincipal) =>
{
    var userIdClaim = userPrincipal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    if (userIdClaim == null || !int.TryParse(userIdClaim, out int userId))
        return Results.Unauthorized();

    var orders = await orderService.GetUserOrdersAsync(userId);
    return Results.Ok(orders);
})
.WithName("GetMyOrders")
.WithTags("Orders")
.RequireAuthorization();

// Customer: Get order details
app.MapGet("/api/orders/{id}", async (IOrderService orderService, ClaimsPrincipal userPrincipal, int id) =>
{
    var userIdClaim = userPrincipal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    if (userIdClaim == null || !int.TryParse(userIdClaim, out int userId))
        return Results.Unauthorized();

    var (order, items) = await orderService.GetOrderDetailsAsync(id, userId);
    if (order == null) return Results.NotFound();

    return Results.Ok(new { order, items });
})
.WithName("GetOrderDetails")
.WithTags("Orders")
.RequireAuthorization();

// Customer: Update own order status
app.MapPut("/api/orders/{id}/status", async (IOrderService orderService, ClaimsPrincipal userPrincipal, int id, [Microsoft.AspNetCore.Mvc.FromQuery] string status) =>
{
    var userIdClaim = userPrincipal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    if (userIdClaim == null || !int.TryParse(userIdClaim, out int userId))
        return Results.Unauthorized();

    var success = await orderService.UpdateOrderStatusAsync(id, userId, status);
    if (!success) return Results.BadRequest("Invalid status transition");

    var (order, _) = await orderService.GetOrderDetailsAsync(id, userId);
    return Results.Ok(order);
})
.WithName("UpdateOrderStatus")
.WithTags("Orders")
.RequireAuthorization();

// Admin-only endpoints
app.MapPost("/api/admin/fooditems", async (IFoodService foodService, ClaimsPrincipal userPrincipal, FoodItem item) =>
{
    if (!userPrincipal.IsInRole("Admin"))
        return Results.Forbid();
    
    var created = await foodService.CreateFoodItemAsync(item);
    return Results.Created($"/api/foods/{created.Id}", created);
})
.WithName("CreateFoodItem")
.WithTags("Admin - Foods")
.RequireAuthorization();

app.MapPut("/api/admin/fooditems/{id}", async (IFoodService foodService, ClaimsPrincipal userPrincipal, int id, FoodItem update) =>
{
    if (!userPrincipal.IsInRole("Admin"))
        return Results.Forbid();
    
    var item = await foodService.UpdateFoodItemAsync(id, update);
    return item != null ? Results.Ok(item) : Results.NotFound();
})
.WithName("UpdateFoodItem")
.WithTags("Admin - Foods")
.RequireAuthorization();

app.MapDelete("/api/admin/fooditems/{id}", async (IFoodService foodService, ClaimsPrincipal userPrincipal, int id) =>
{
    if (!userPrincipal.IsInRole("Admin"))
        return Results.Forbid();
    
    var success = await foodService.DeleteFoodItemAsync(id);
    return success ? Results.NoContent() : Results.NotFound();
})
.WithName("DeleteFoodItem")
.WithTags("Admin - Foods")
.RequireAuthorization();

// Admin: User Management
app.MapGet("/api/admin/users", async (IUserService userService, ClaimsPrincipal userPrincipal) =>
{
    try
    {
        if (!userPrincipal.IsInRole("Admin"))
            return Results.Forbid();
            
        var users = await userService.GetAllUsersAsync();
        return Results.Ok(users);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"GetAllUsers error: {ex.Message}");
        Console.WriteLine($"Stack trace: {ex.StackTrace}");
        return Results.Problem(
            detail: ex.Message,
            statusCode: 500,
            title: "Internal Server Error"
        );
    }
})
.WithName("GetAllUsers")
.WithTags("Admin - Users")
.RequireAuthorization();

app.MapGet("/api/admin/users/{id}", async (IUserService userService, ClaimsPrincipal userPrincipal, int id) =>
{
    if (!userPrincipal.IsInRole("Admin"))
        return Results.Forbid();
        
    var user = await userService.GetUserByIdAsync(id);
    return user != null ? Results.Ok(user) : Results.NotFound();
})
.WithName("GetUserById")
.WithTags("Admin - Users")
.RequireAuthorization();

app.MapPut("/api/admin/users/{id}", async (IUserService userService, ClaimsPrincipal currentUser, int id, UpdateUserRequest req) =>
{
    if (!currentUser.IsInRole("Admin"))
        return Results.Forbid();
        
    var user = await userService.UpdateUserAsync(id, req);
    return user != null ? Results.Ok(user) : Results.NotFound();
})
.WithName("UpdateUser")
.WithTags("Admin - Users")
.RequireAuthorization();

app.MapDelete("/api/admin/users/{id}", async (IUserService userService, ClaimsPrincipal currentUser, int id) =>
{
    if (!currentUser.IsInRole("Admin"))
        return Results.Forbid();
        
    var currentUsername = currentUser.Identity?.Name ?? "";
    var success = await userService.DeleteUserAsync(id, currentUsername);
    if (!success) return Results.BadRequest("Không thể xóa tài khoản Admin đang sử dụng");
    
    return Results.NoContent();
})
.WithName("DeleteUser")
.WithTags("Admin - Users")
.RequireAuthorization();

// Admin: Combo Management
app.MapGet("/api/admin/combos", async (IComboService comboService, ClaimsPrincipal userPrincipal) =>
{
    if (!userPrincipal.IsInRole("Admin"))
        return Results.Forbid();
        
    var combos = await comboService.GetAllCombosAsync();
    return Results.Ok(combos);
})
.WithName("GetAllCombosAdmin")
.WithTags("Admin - Combos")
.RequireAuthorization();

app.MapPost("/api/admin/combos", async (IComboService comboService, ClaimsPrincipal userPrincipal, Combo combo) =>
{
    if (!userPrincipal.IsInRole("Admin"))
        return Results.Forbid();
        
    var created = await comboService.CreateComboAsync(combo);
    return Results.Created($"/api/combos/{created.Id}", created);
})
.WithName("CreateCombo")
.WithTags("Admin - Combos")
.RequireAuthorization();

app.MapPut("/api/admin/combos/{id}", async (IComboService comboService, ClaimsPrincipal userPrincipal, int id, Combo update) =>
{
    if (!userPrincipal.IsInRole("Admin"))
        return Results.Forbid();
        
    var combo = await comboService.UpdateComboAsync(id, update);
    return combo != null ? Results.Ok(combo) : Results.NotFound();
})
.WithName("UpdateCombo")
.WithTags("Admin - Combos")
.RequireAuthorization();

app.MapDelete("/api/admin/combos/{id}", async (IComboService comboService, ClaimsPrincipal userPrincipal, int id) =>
{
    if (!userPrincipal.IsInRole("Admin"))
        return Results.Forbid();
        
    var success = await comboService.DeleteComboAsync(id);
    return success ? Results.NoContent() : Results.NotFound();
})
.WithName("DeleteCombo")
.WithTags("Admin - Combos")
.RequireAuthorization();

// Admin: Order Management
app.MapGet("/api/admin/orders", async (IOrderService orderService, ClaimsPrincipal userPrincipal, string? status = null) =>
{
    try
    {
        if (!userPrincipal.IsInRole("Admin"))
            return Results.Forbid();
            
        var orders = await orderService.GetAllOrdersAsync(status);
        return Results.Ok(orders);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"GetAllOrders error: {ex.Message}");
        Console.WriteLine($"Stack trace: {ex.StackTrace}");
        return Results.Problem(
            detail: ex.Message,
            statusCode: 500,
            title: "Internal Server Error"
        );
    }
})
.WithName("GetAllOrders")
.WithTags("Admin - Orders")
.RequireAuthorization();

app.MapGet("/api/admin/orders/{id}", async (IOrderService orderService, ClaimsPrincipal userPrincipal, int id) =>
{
    if (!userPrincipal.IsInRole("Admin"))
        return Results.Forbid();
        
    var (order, items) = await orderService.GetOrderByIdAsync(id);
    if (order == null) return Results.NotFound();

    return Results.Ok(new { order, items });
})
.WithName("GetOrderByIdAdmin")
.WithTags("Admin - Orders")
.RequireAuthorization();

app.MapPut("/api/admin/orders/{id}/status", async (IOrderService orderService, ClaimsPrincipal userPrincipal, int id, [Microsoft.AspNetCore.Mvc.FromQuery] string status) =>
{
    if (!userPrincipal.IsInRole("Admin"))
        return Results.Forbid();
        
    var success = await orderService.UpdateOrderStatusAdminAsync(id, status);
    if (!success) return Results.NotFound();

    var (order, _) = await orderService.GetOrderByIdAsync(id);
    return Results.Ok(order);
})
.WithName("UpdateOrderStatusAdmin")
.WithTags("Admin - Orders")
.RequireAuthorization();

app.MapDelete("/api/admin/orders/{id}", async (IOrderService orderService, ClaimsPrincipal userPrincipal, int id) =>
{
    if (!userPrincipal.IsInRole("Admin"))
        return Results.Forbid();
        
    var success = await orderService.DeleteOrderAsync(id);
    return success ? Results.NoContent() : Results.NotFound();
})
.WithName("DeleteOrder")
.WithTags("Admin - Orders")
.RequireAuthorization();

// Serve index.html for root
app.MapGet("/", () =>
{
    var filePath = Path.Combine(builder.Environment.ContentRootPath, "wwwroot", "index.html");
    return Results.File(filePath, "text/html");
});

app.Run();

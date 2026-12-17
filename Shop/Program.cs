using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Shop;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<Store>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o =>
{
    o.Cookie.SameSite = SameSiteMode.Strict;
    o.Events.OnRedirectToLogin = c => { c.Response.StatusCode = 401; return Task.CompletedTask; };
    o.Events.OnRedirectToAccessDenied = c => { c.Response.StatusCode = 403; return Task.CompletedTask; };
});
builder.Services.AddAuthorization();

var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();

static IResult Error(string message) => Results.BadRequest(new { error = message });
static string Email(ClaimsPrincipal u) => u.FindFirstValue(ClaimTypes.Email)!;
static bool Valid(ProductInput p) => !string.IsNullOrWhiteSpace(p.Name) && !string.IsNullOrWhiteSpace(p.Category) && p.Price > 0 && p.Stock >= 0;

var api = app.MapGroup("/api");

api.MapPost("/register", (Credentials c, Store s) =>
    string.IsNullOrWhiteSpace(c.Email) || !c.Email.Contains('@') || (c.Password?.Length ?? 0) < 8
        ? Error("Valid email and a password of 8+ characters required")
        : s.Register(c) ? Results.Ok() : Error("Email already registered"));

api.MapPost("/login", async (Credentials c, Store s, HttpContext http) =>
{
    if (c.Email is null || c.Password is null || s.Login(c) is not { } user) return Results.Unauthorized();
    var identity = new ClaimsIdentity(
        [new Claim(ClaimTypes.Email, user.Email), new Claim(ClaimTypes.Role, user.Role)],
        CookieAuthenticationDefaults.AuthenticationScheme);
    await http.SignInAsync(new ClaimsPrincipal(identity));
    return Results.Ok(new { user.Email, user.Role });
});

api.MapPost("/logout", async (HttpContext http) => { await http.SignOutAsync(); return Results.Ok(); });

api.MapGet("/products", (string? search, string? category, Store s) => s.Products(search, category));

var customer = api.MapGroup("").RequireAuthorization();
customer.MapGet("/cart", (ClaimsPrincipal u, Store s) => s.Cart(Email(u)));
customer.MapPost("/cart", (CartInput i, ClaimsPrincipal u, Store s) =>
    s.AddToCart(Email(u), i) is { } err ? Error(err) : Results.Ok(s.Cart(Email(u))));
customer.MapPost("/checkout", (ClaimsPrincipal u, Store s) =>
{
    var (order, error) = s.Checkout(Email(u));
    return order is null ? Error(error!) : Results.Ok(order);
});
customer.MapGet("/orders", (ClaimsPrincipal u, Store s) => s.Orders(Email(u)));

var admin = api.MapGroup("/admin").RequireAuthorization(p => p.RequireRole("Admin"));
admin.MapPost("/products", (ProductInput p, Store s) => Valid(p) ? Results.Ok(s.SaveProduct(null, p)) : Error("Invalid product"));
admin.MapPut("/products/{id:int}", (int id, ProductInput p, Store s) =>
    !Valid(p) ? Error("Invalid product") : s.SaveProduct(id, p) is { } x ? Results.Ok(x) : Results.NotFound());
admin.MapDelete("/products/{id:int}", (int id, Store s) => s.DeleteProduct(id) ? Results.NoContent() : Results.NotFound());
admin.MapGet("/orders", (Store s) => s.Orders(null));
admin.MapPut("/orders/{id:int}", (int id, StatusInput i, Store s) =>
    i.Status is not ("Paid" or "Shipped" or "Delivered" or "Cancelled") ? Error("Unknown status")
    : s.SetStatus(id, i.Status) is { } o ? Results.Ok(o) : Results.NotFound());

app.Run();

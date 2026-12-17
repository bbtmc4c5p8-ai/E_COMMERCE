# My Shop: E-Commerce Demo (.NET 10)

A small online store built with ASP.NET Core Minimal API and a simple HTML page.
No external NuGet packages are needed.

## Features
- Register, login and logout (cookie authentication, hashed passwords)
- Browse products (the API also supports search and category filters)
- Cart, checkout with stock checking, and order history
- Admin API to manage products and order status

## Requirements
[.NET 10 SDK](https://dotnet.microsoft.com/download)

## Run
```bash
cd Shop
dotnet run --urls http://localhost:5000
```
Then open http://localhost:5000

Demo admin account: `admin@shop.com` / `Admin123!`

## Project structure
| File | Purpose |
|---|---|
| `Program.cs` | Setup, authentication and API endpoints |
| `Store.cs` | Business logic and in-memory data |
| `Models.cs` | Data types |
| `wwwroot/index.html` | Customer page |

## API endpoints
| Method | URL | Access |
|---|---|---|
| POST | `/api/register`, `/api/login`, `/api/logout` | Everyone |
| GET | `/api/products?search=&category=` | Everyone |
| GET, POST | `/api/cart` | Logged in |
| POST | `/api/checkout` | Logged in |
| GET | `/api/orders` | Logged in |
| POST | `/api/admin/products` | Admin |
| PUT, DELETE | `/api/admin/products/{id}` | Admin |
| GET | `/api/admin/orders` | Admin |
| PUT | `/api/admin/orders/{id}` | Admin |

Order status values: `Paid`, `Shipped`, `Delivered`, `Cancelled`.

## Limitations
- Data is stored in memory and resets when the app restarts.
- Payment is simulated.
- The admin has no web page, only the API.
- This is a demo: change the admin password and add a real database before any real use.

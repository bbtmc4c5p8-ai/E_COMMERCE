using Microsoft.AspNetCore.Identity;

namespace Shop;

// In-memory data store: everything resets when the app stops.
public class Store
{
    private readonly object _lock = new();
    private readonly PasswordHasher<string> _hasher = new();
    private readonly Dictionary<string, User> _users = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<int, Product> _products = new();
    private readonly Dictionary<string, Dictionary<int, int>> _carts = new();
    private readonly List<Order> _orders = new();
    private int _nextProductId = 1, _nextOrderId = 1;

    public Store()
    {
        AddUser("admin@shop.com", "Admin123!", "Admin");
        SaveProduct(null, new("Laptop", "Electronics", 25000, 5));
        SaveProduct(null, new("Headphones", "Electronics", 900, 20));
        SaveProduct(null, new("T-Shirt", "Clothes", 250, 50));
    }

    private bool AddUser(string email, string password, string role) =>
        _users.TryAdd(email, new User(email.ToLowerInvariant(), _hasher.HashPassword(email.ToLowerInvariant(), password), role));

    public bool Register(Credentials c) { lock (_lock) return AddUser(c.Email, c.Password, "Customer"); }

    public User? Login(Credentials c)
    {
        lock (_lock)
        {
            if (!_users.TryGetValue(c.Email, out var u)) return null;
            return _hasher.VerifyHashedPassword(u.Email, u.PasswordHash, c.Password) == PasswordVerificationResult.Failed ? null : u;
        }
    }

    public List<Product> Products(string? search, string? category)
    {
        lock (_lock)
            return _products.Values
                .Where(p => search is null || p.Name.Contains(search, StringComparison.OrdinalIgnoreCase))
                .Where(p => category is null || p.Category.Equals(category, StringComparison.OrdinalIgnoreCase))
                .ToList();
    }

    public Product? SaveProduct(int? id, ProductInput i)
    {
        lock (_lock)
        {
            if (id is not null && !_products.ContainsKey(id.Value)) return null;
            var p = new Product(id ?? _nextProductId++, i.Name, i.Category, i.Price, i.Stock);
            return _products[p.Id] = p;
        }
    }

    public bool DeleteProduct(int id) { lock (_lock) return _products.Remove(id); }

    public string? AddToCart(string email, CartInput i)
    {
        lock (_lock)
        {
            if (i.Quantity <= 0) return "Quantity must be positive";
            if (!_products.TryGetValue(i.ProductId, out var p)) return "Product not found";
            var cart = _carts.TryGetValue(email, out var c) ? c : _carts[email] = new();
            var current = cart.GetValueOrDefault(p.Id);
            if (i.Quantity > p.Stock - current) return "Not enough stock";
            cart[p.Id] = current + i.Quantity;
            return null;
        }
    }

    public List<OrderItem> Cart(string email)
    {
        lock (_lock)
            return _carts.GetValueOrDefault(email)?
                .Where(x => _products.ContainsKey(x.Key))
                .Select(x => new OrderItem(x.Key, _products[x.Key].Name, _products[x.Key].Price, x.Value))
                .ToList() ?? new();
    }

    // Stock check and update happen inside one lock, so the last item can't be sold twice.
    public (Order? order, string? error) Checkout(string email)
    {
        lock (_lock)
        {
            var items = Cart(email);
            if (items.Count == 0) return (null, "Cart is empty");
            if (items.Any(i => i.Quantity > _products[i.ProductId].Stock)) return (null, "Not enough stock");
            foreach (var i in items)
                _products[i.ProductId] = _products[i.ProductId] with { Stock = _products[i.ProductId].Stock - i.Quantity };
            // Payment is simulated here; a real gateway would confirm it first.
            var order = new Order(_nextOrderId++, email, items, items.Sum(i => i.UnitPrice * i.Quantity), "Paid", DateTime.UtcNow);
            _orders.Add(order);
            _carts.Remove(email);
            return (order, null);
        }
    }

    public List<Order> Orders(string? email) { lock (_lock) return _orders.Where(o => email is null || o.Email == email).ToList(); }

    public Order? SetStatus(int id, string status)
    {
        lock (_lock)
        {
            var n = _orders.FindIndex(o => o.Id == id);
            return n < 0 ? null : _orders[n] = _orders[n] with { Status = status };
        }
    }
}

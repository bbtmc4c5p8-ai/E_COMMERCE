namespace Shop;

public record Product(int Id, string Name, string Category, decimal Price, int Stock);
public record User(string Email, string PasswordHash, string Role);
public record OrderItem(int ProductId, string Name, decimal UnitPrice, int Quantity);
public record Order(int Id, string Email, List<OrderItem> Items, decimal Total, string Status, DateTime CreatedAt);

public record Credentials(string Email, string Password);
public record ProductInput(string Name, string Category, decimal Price, int Stock);
public record CartInput(int ProductId, int Quantity);
public record StatusInput(string Status);

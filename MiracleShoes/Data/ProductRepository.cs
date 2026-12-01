using MiracleShoes.Models;

namespace MiracleShoes.Data;

/// <summary>Каталог товаров с товарными позициями (размер + количество).</summary>
public sealed class ProductRepository
{
    private readonly Database _db;

    public ProductRepository(Database db) => _db = db;

    public async Task<List<Product>> GetCatalogAsync()
    {
        var products = await _db.QueryAsync<Product>("""
            SELECT id, name, category, subcategory, manufacturer, image_file, composition, description, price
              FROM v_catalog
             ORDER BY id
            """,
            r => new Product
            {
                Id = r.GetInt32(0),
                Name = r.GetString(1),
                Category = r.GetString(2),
                Subcategory = r.GetString(3),
                Manufacturer = r.GetString(4),
                ImageFile = r.IsDBNull(5) ? null : r.GetString(5),
                Composition = r.GetString(6),
                Description = r.GetString(7),
                Price = r.GetDecimal(8)
            });

        var stock = await _db.QueryAsync<StockItem>("""
            SELECT si.id, si.product_id, si.size_id, s.size_value, si.quantity
              FROM stock_items si
              JOIN sizes s ON s.id = si.size_id
             ORDER BY si.product_id, s.size_value
            """,
            r => new StockItem
            {
                Id = r.GetInt32(0),
                ProductId = r.GetInt32(1),
                SizeId = r.GetInt32(2),
                Size = r.GetDecimal(3),
                Quantity = r.GetInt32(4)
            });

        var byId = products.ToDictionary(p => p.Id);
        foreach (var item in stock)
        {
            if (byId.TryGetValue(item.ProductId, out var product))
                product.Stock.Add(item);
        }

        return products;
    }
}

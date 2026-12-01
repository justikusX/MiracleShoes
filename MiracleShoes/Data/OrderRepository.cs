using MiracleShoes.Models;
using Npgsql;

namespace MiracleShoes.Data;

/// <summary>
/// Заказы. Остатки на складе меняет триггер базы данных trg_order_items_stock:
/// при добавлении позиции товар списывается, при удалении — возвращается.
/// </summary>
public sealed class OrderRepository
{
    private const string SelectOrdersSql = """
        SELECT id, order_date, client_id, client_full_name, positions_count, total_quantity, total_sum
          FROM v_orders
        """;

    private readonly Database _db;

    public OrderRepository(Database db) => _db = db;

    public Task<List<OrderSummary>> GetOrdersAsync() =>
        _db.QueryAsync<OrderSummary>(SelectOrdersSql + " ORDER BY order_date DESC, id DESC", MapOrder);

    public async Task<OrderSummary?> GetOrderAsync(int orderId)
    {
        var orders = await _db.QueryAsync<OrderSummary>(SelectOrdersSql + " WHERE id = @id", MapOrder, ("id", orderId));
        return orders.FirstOrDefault();
    }

    public Task<List<OrderLine>> GetOrderLinesAsync(int orderId) =>
        _db.QueryAsync<OrderLine>("""
            SELECT id, order_id, stock_item_id, product_id, product_name, manufacturer,
                   size_value, quantity, unit_price, in_stock
              FROM v_order_lines
             WHERE order_id = @id
             ORDER BY id
            """,
            r => new OrderLine
            {
                Id = r.GetInt32(0),
                OrderId = r.GetInt32(1),
                StockItemId = r.GetInt32(2),
                ProductId = r.GetInt32(3),
                ProductName = r.GetString(4),
                Manufacturer = r.GetString(5),
                Size = r.GetDecimal(6),
                Quantity = r.GetInt32(7),
                UnitPrice = r.GetDecimal(8),
                InStock = r.GetInt32(9)
            },
            ("id", orderId));

    /// <summary>Оформляет заказ одной транзакцией и возвращает его номер.</summary>
    public Task<int> CreateOrderAsync(int clientId, DateTime orderDate, IReadOnlyList<NewOrderLine> lines) =>
        _db.InTransactionAsync(async (connection, transaction) =>
        {
            int orderId;
            await using (var header = Database.CreateCommand(connection, transaction,
                             "INSERT INTO orders (order_date, client_id) VALUES (@date, @client) RETURNING id",
                             ("date", DateOnly.FromDateTime(orderDate)), ("client", clientId)))
            {
                orderId = Convert.ToInt32(await header.ExecuteScalarAsync());
            }

            foreach (var line in lines)
                await InsertLineAsync(connection, transaction, orderId, line.StockItemId, line.Quantity, line.UnitPrice);

            return orderId;
        });

    /// <summary>
    /// Сохраняет изменения заказа (администратор): дату, клиента и состав.
    /// Сначала удаляются убранные позиции (товар возвращается на склад),
    /// затем меняется количество и добавляются новые позиции.
    /// </summary>
    public Task<int> UpdateOrderAsync(int orderId, int clientId, DateTime orderDate, IReadOnlyList<EditedOrderLine> lines) =>
        _db.InTransactionAsync(async (connection, transaction) =>
        {
            await using (var header = Database.CreateCommand(connection, transaction,
                             "UPDATE orders SET order_date = @date, client_id = @client WHERE id = @id",
                             ("date", DateOnly.FromDateTime(orderDate)), ("client", clientId), ("id", orderId)))
            {
                if (await header.ExecuteNonQueryAsync() == 0)
                    throw new InvalidOperationException($"Заказ № {orderId} не найден — возможно, его уже удалили.");
            }

            var existingIds = new List<int>();
            await using (var select = Database.CreateCommand(connection, transaction,
                             "SELECT id FROM order_items WHERE order_id = @id", ("id", orderId)))
            await using (var reader = await select.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                    existingIds.Add(reader.GetInt32(0));
            }

            var keptIds = lines.Where(l => l.Id != 0).Select(l => l.Id).ToHashSet();

            foreach (var removedId in existingIds.Where(id => !keptIds.Contains(id)))
            {
                await using var delete = Database.CreateCommand(connection, transaction,
                    "DELETE FROM order_items WHERE id = @id AND order_id = @order",
                    ("id", removedId), ("order", orderId));
                await delete.ExecuteNonQueryAsync();
            }

            foreach (var line in lines.Where(l => l.Id != 0))
            {
                await using var update = Database.CreateCommand(connection, transaction,
                    "UPDATE order_items SET quantity = @qty WHERE id = @id AND order_id = @order AND quantity <> @qty",
                    ("qty", line.Quantity), ("id", line.Id), ("order", orderId));
                await update.ExecuteNonQueryAsync();
            }

            foreach (var line in lines.Where(l => l.Id == 0))
                await InsertLineAsync(connection, transaction, orderId, line.StockItemId, line.Quantity, line.UnitPrice);

            return orderId;
        });

    /// <summary>Удаляет заказ. Состав удаляется каскадно, товар возвращается на склад.</summary>
    public Task<int> DeleteOrderAsync(int orderId) =>
        _db.ExecuteAsync("DELETE FROM orders WHERE id = @id", ("id", orderId));

    private static async Task InsertLineAsync(NpgsqlConnection connection, NpgsqlTransaction transaction,
                                              int orderId, int stockItemId, int quantity, decimal unitPrice)
    {
        await using var insert = Database.CreateCommand(connection, transaction, """
            INSERT INTO order_items (order_id, stock_item_id, quantity, unit_price)
            VALUES (@order, @stock, @qty, @price)
            """,
            ("order", orderId), ("stock", stockItemId), ("qty", quantity), ("price", unitPrice));
        await insert.ExecuteNonQueryAsync();
    }

    private static OrderSummary MapOrder(NpgsqlDataReader r) => new()
    {
        Id = r.GetInt32(0),
        OrderDate = r.GetDateTime(1),
        ClientId = r.GetInt32(2),
        ClientFullName = r.GetString(3),
        PositionsCount = r.GetInt32(4),
        TotalQuantity = r.GetInt32(5),
        TotalSum = r.GetDecimal(6)
    };
}

using MySqlConnector;

namespace inventoryweb.Services
{
    public static class ReservationChecker
    {
        private static string? _connStr;

        public static Task Start(string connStr)
        {
            _connStr = connStr;
            return Task.Run(async () =>
            {
                while (true)
                {
                    try
                    {
                        await CancelExpiredReservations();
                    }
                    catch (Exception ex)
                    {
                        File.WriteAllText("reservation_error.txt", ex.ToString());
                    }

                    await Task.Delay(TimeSpan.FromHours(1));
                }
            });
        }

        private static async Task CancelExpiredReservations()
        {
            if (string.IsNullOrEmpty(_connStr)) return;

            using var conn = new MySqlConnection(_connStr);
            await conn.OpenAsync();

            var findCmd = new MySqlCommand(@"
                SELECT b.id, b.item_id, b.quantity 
                FROM borrow b
                WHERE b.borrowstatus = 3
                AND b.datecreated < DATE_SUB(NOW(), INTERVAL 7 DAY)", conn);

            var expired = new List<(int id, int itemId, int qty)>();
            using var reader = await findCmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                expired.Add((
                    Convert.ToInt32(reader["id"]),
                    Convert.ToInt32(reader["item_id"]),
                    Convert.ToInt32(reader["quantity"])
                ));
            }
            reader.Close();

            foreach (var (id, itemId, qty) in expired)
            {
                var restore = new MySqlCommand(
                    "UPDATE borrowlist SET quantity = quantity + @qty WHERE id = @id", conn);
                restore.Parameters.AddWithValue("@qty", qty);
                restore.Parameters.AddWithValue("@id", itemId);
                await restore.ExecuteNonQueryAsync();

                var delete = new MySqlCommand(
                    "DELETE FROM borrow WHERE id = @id", conn);
                delete.Parameters.AddWithValue("@id", id);
                await delete.ExecuteNonQueryAsync();
            }

            if (expired.Count > 0)
                Console.WriteLine($"[{DateTime.Now}] Cancelled {expired.Count} expired reservation(s).");
        }
    }
}

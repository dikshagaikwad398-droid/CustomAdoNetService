using System.Data;
using Microsoft.Data.SqlClient;
using CustomAdoNetService.DTOs;
using CustomAdoNetService.Models;

namespace CustomAdoNetService.Repositories
{
    public class ProductRepository : IProductRepository
    {
        private readonly string _connectionString;

        public ProductRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Database connection string 'DefaultConnection' is missing.");
        }

        // 1. DISCONNECTED MODEL: SqlDataAdapter & DataSet
        public List<Product> GetAllDisconnected()
        {
            const string query = "SELECT Id, Name, Price, Stock, UpdatedAt FROM Products ORDER BY Id DESC;";
            var products = new List<Product>();

            using var connection = new SqlConnection(_connectionString);
            using var adapter = new SqlDataAdapter(query, connection);

            var dataSet = new DataSet();
            adapter.Fill(dataSet, "Products");

            DataTable? table = dataSet.Tables["Products"];
            if (table == null) return products;

            foreach (DataRow row in table.Rows)
            {
                products.Add(new Product
                {
                    Id = Convert.ToInt32(row["Id"]),
                    Name = row["Name"].ToString() ?? string.Empty,
                    Price = Convert.ToDecimal(row["Price"]),
                    Stock = Convert.ToInt32(row["Stock"]),
                    UpdatedAt = Convert.ToDateTime(row["UpdatedAt"])
                });
            }

            return products;
        }

        // 2. CONNECTED MODEL: Parameterized SqlCommand
        public async Task<Product?> GetByIdAsync(int id)
        {
            const string query = "SELECT Id, Name, Price, Stock, UpdatedAt FROM Products WHERE Id = @Id;";

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(query, connection);
            command.Parameters.Add("@Id", SqlDbType.Int).Value = id;

            await connection.OpenAsync();
            using var reader = await command.ExecuteReaderAsync(CommandBehavior.SingleRow);

            if (await reader.ReadAsync())
            {
                return new Product
                {
                    Id = reader.GetInt32(0),
                    Name = reader.GetString(1),
                    Price = reader.GetDecimal(2),
                    Stock = reader.GetInt32(3),
                    UpdatedAt = reader.GetDateTime(4)
                };
            }

            return null;
        }

        // 3. TRANSACTION HANDLING: Atomic Multi-Table Insert
        public async Task<Product> CreateWithTransactionAsync(CreateProductDto dto)
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();
            using var transaction = connection.BeginTransaction();

            try
            {
                const string insertProductSql = @"
                    INSERT INTO Products (Name, Price, Stock, UpdatedAt)
                    OUTPUT INSERTED.Id, INSERTED.UpdatedAt
                    VALUES (@Name, @Price, @Stock, GETUTCDATE());";

                int newId;
                DateTime updatedAt;

                using (var cmd = new SqlCommand(insertProductSql, connection, transaction))
                {
                    cmd.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = dto.Name;

                    var priceParam = cmd.Parameters.Add("@Price", SqlDbType.Decimal);
                    priceParam.Precision = 18;
                    priceParam.Scale = 2;
                    priceParam.Value = dto.Price;

                    cmd.Parameters.Add("@Stock", SqlDbType.Int).Value = dto.Stock;

                    using var reader = await cmd.ExecuteReaderAsync();
                    await reader.ReadAsync();
                    newId = reader.GetInt32(0);
                    updatedAt = reader.GetDateTime(1);
                }

                await LogAuditAsync(connection, transaction, "Product", "CREATE", $"Created '{dto.Name}' (ID: {newId})");

                await transaction.CommitAsync();

                return new Product
                {
                    Id = newId,
                    Name = dto.Name,
                    Price = dto.Price,
                    Stock = dto.Stock,
                    UpdatedAt = updatedAt
                };
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        // 4. TRANSACTION HANDLING: Atomic Multi-Table Update
        public async Task<bool> UpdateWithTransactionAsync(int id, UpdateProductDto dto)
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();
            using var transaction = connection.BeginTransaction();

            try
            {
                const string updateSql = @"
                    UPDATE Products 
                    SET Name = @Name, Price = @Price, Stock = @Stock, UpdatedAt = GETUTCDATE()
                    WHERE Id = @Id;";

                int rowsAffected;
                using (var cmd = new SqlCommand(updateSql, connection, transaction))
                {
                    cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                    cmd.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = dto.Name;

                    var priceParam = cmd.Parameters.Add("@Price", SqlDbType.Decimal);
                    priceParam.Precision = 18;
                    priceParam.Scale = 2;
                    priceParam.Value = dto.Price;

                    cmd.Parameters.Add("@Stock", SqlDbType.Int).Value = dto.Stock;

                    rowsAffected = await cmd.ExecuteNonQueryAsync();
                }

                if (rowsAffected == 0)
                {
                    await transaction.RollbackAsync();
                    return false;
                }

                await LogAuditAsync(connection, transaction, "Product", "UPDATE", $"Updated ID {id} to '{dto.Name}'");

                await transaction.CommitAsync();
                return true;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        // 5. TRANSACTION HANDLING: Atomic Multi-Table Delete
        public async Task<bool> DeleteWithTransactionAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();
            using var transaction = connection.BeginTransaction();

            try
            {
                const string deleteSql = "DELETE FROM Products WHERE Id = @Id;";
                int rowsAffected;

                using (var cmd = new SqlCommand(deleteSql, connection, transaction))
                {
                    cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                    rowsAffected = await cmd.ExecuteNonQueryAsync();
                }

                if (rowsAffected == 0)
                {
                    await transaction.RollbackAsync();
                    return false;
                }

                await LogAuditAsync(connection, transaction, "Product", "DELETE", $"Deleted Product ID {id}");

                await transaction.CommitAsync();
                return true;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        // Reusable private helper for transaction audit logging (DRY principle)
        private static async Task LogAuditAsync(
            SqlConnection connection,
            SqlTransaction transaction,
            string entityName,
            string actionType,
            string description)
        {
            const string auditSql = @"
                INSERT INTO AuditLogs (EntityName, ActionType, Description) 
                VALUES (@EntityName, @ActionType, @Description);";

            using var auditCmd = new SqlCommand(auditSql, connection, transaction);
            auditCmd.Parameters.Add("@EntityName", SqlDbType.NVarChar, 50).Value = entityName;
            auditCmd.Parameters.Add("@ActionType", SqlDbType.NVarChar, 20).Value = actionType;
            auditCmd.Parameters.Add("@Description", SqlDbType.NVarChar, 255).Value = description;

            await auditCmd.ExecuteNonQueryAsync();
        }
    }
}

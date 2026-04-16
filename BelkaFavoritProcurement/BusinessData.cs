// BusinessData.cs - ИСПРАВЛЕННАЯ ВЕРСИЯ
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;


namespace BelkaFavoritProcurement
{
    public static class BusinessData
    {
        private static string connectionString = "Server=localhost;Database=BelkaFavoritProcurement;Integrated Security=true;";

        private static SqlConnection CreateConnection()
        {
            return new SqlConnection(connectionString);
        }

        public static User Login(string login, string password)
        {
            string query = @"
                SELECT u.Id, u.Login, u.FullName, u.RoleId, r.Name as RoleName
                FROM Users u
                JOIN Roles r ON u.RoleId = r.Id
                WHERE u.Login = @Login AND u.Password = @Password AND u.IsActive = 1";

            using (var conn = new SqlConnection(connectionString))
            using (var cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@Login", login);
                cmd.Parameters.AddWithValue("@Password", password);

                conn.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return new User
                        {
                            Id = reader.GetInt32(0),
                            Login = reader.GetString(1),
                            FullName = reader.GetString(2),
                            RoleId = reader.GetInt32(3),
                            RoleName = reader.GetString(4)
                        };
                    }
                }
            }
            return null;
        }

        // ==================== СКЛАД И НОМЕНКЛАТУРА ====================
        public static List<Nomenclature> GetLowStockMaterials()
        {
            var list = new List<Nomenclature>();
            string query = @"
                SELECT n.Id, n.Name, n.Article, c.Name as CategoryName, 
                       u.Name as UnitName, u.ShortName as UnitShortName,
                       n.MinStock, n.OptimalStock,
                       ISNULL(sb.Quantity, 0) as CurrentStock
                FROM Nomenclature n
                JOIN MaterialCategories c ON n.CategoryId = c.Id
                JOIN Units u ON n.UnitId = u.Id
                LEFT JOIN StockBalances sb ON n.Id = sb.NomenclatureId AND sb.WarehouseId = 1
                WHERE n.IsActive = 1 
                  AND ISNULL(sb.Quantity, 0) <= ISNULL(n.MinStock, 0)
                ORDER BY n.Name";

            using (var conn = new SqlConnection(connectionString))
            using (var cmd = new SqlCommand(query, conn))
            {
                conn.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        list.Add(MapNomenclature(reader));
                    }
                }
            }
            return list;
        }

        public static List<Nomenclature> GetAllMaterials()
        {
            var list = new List<Nomenclature>();
            string query = @"
                SELECT n.Id, n.Name, n.Article, c.Name as CategoryName, 
                       u.Name as UnitName, u.ShortName as UnitShortName,
                       n.MinStock, n.OptimalStock,
                       ISNULL(sb.Quantity, 0) as CurrentStock
                FROM Nomenclature n
                JOIN MaterialCategories c ON n.CategoryId = c.Id
                JOIN Units u ON n.UnitId = u.Id
                LEFT JOIN StockBalances sb ON n.Id = sb.NomenclatureId AND sb.WarehouseId = 1
                WHERE n.IsActive = 1
                ORDER BY n.Name";

            using (var conn = new SqlConnection(connectionString))
            using (var cmd = new SqlCommand(query, conn))
            {
                conn.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        list.Add(MapNomenclature(reader));
                    }
                }
            }
            return list;
        }

        private static Nomenclature MapNomenclature(SqlDataReader reader)
        {
            return new Nomenclature
            {
                Id = reader.GetInt32(0),
                Name = reader.GetString(1),
                Article = reader.IsDBNull(2) ? null : reader.GetString(2),
                CategoryName = reader.GetString(3),
                UnitName = reader.GetString(4),
                UnitShortName = reader.GetString(5),
                MinStock = reader.IsDBNull(6) ? (decimal?)null : reader.GetDecimal(6),
                OptimalStock = reader.IsDBNull(7) ? (decimal?)null : reader.GetDecimal(7),
                CurrentStock = reader.GetDecimal(8)
            };
        }

        // ==================== ЗАЯВКИ ====================
        public static int CreateRequest(PurchaseRequest request)
        {
            using (var conn = new SqlConnection(connectionString))
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction())
                {
                    try
                    {
                        string reqQuery = @"
                            INSERT INTO PurchaseRequests 
                            (RequestNumber, RequestDate, CreatedBy, WarehouseId, Status, Notes, SubmittedAt)
                            VALUES (@Number, @Date, @CreatedBy, @WarehouseId, 'Submitted', @Notes, GETDATE());
                            SELECT SCOPE_IDENTITY();";

                        using (var cmd = new SqlCommand(reqQuery, conn, transaction))
                        {
                            cmd.Parameters.AddWithValue("@Number", request.RequestNumber);
                            cmd.Parameters.AddWithValue("@Date", request.RequestDate);
                            cmd.Parameters.AddWithValue("@CreatedBy", request.CreatedBy);
                            cmd.Parameters.AddWithValue("@WarehouseId", request.WarehouseId);
                            cmd.Parameters.AddWithValue("@Notes", (object)request.Notes ?? DBNull.Value);

                            int requestId = Convert.ToInt32(cmd.ExecuteScalar());

                            foreach (var item in request.Items)
                            {
                                string itemQuery = @"
                                    INSERT INTO PurchaseRequestItems 
                                    (RequestId, NomenclatureId, CurrentStock, RequiredQuantity, Notes)
                                    VALUES (@RequestId, @NomenclatureId, @CurrentStock, @RequiredQuantity, @Notes)";

                                using (var itemCmd = new SqlCommand(itemQuery, conn, transaction))
                                {
                                    itemCmd.Parameters.AddWithValue("@RequestId", requestId);
                                    itemCmd.Parameters.AddWithValue("@NomenclatureId", item.NomenclatureId);
                                    itemCmd.Parameters.AddWithValue("@CurrentStock", item.CurrentStock);
                                    itemCmd.Parameters.AddWithValue("@RequiredQuantity", item.RequiredQuantity);
                                    itemCmd.Parameters.AddWithValue("@Notes", (object)item.Notes ?? DBNull.Value);
                                    itemCmd.ExecuteNonQuery();
                                }
                            }

                            transaction.Commit();
                            return requestId;
                        }
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        public static List<PurchaseRequest> GetPendingRequests()
        {
            var list = new List<PurchaseRequest>();
            string query = @"
                SELECT pr.Id, pr.RequestNumber, pr.RequestDate, pr.CreatedBy, u.FullName as CreatedByName,
                       pr.WarehouseId, w.Name as WarehouseName, pr.Status, pr.Notes, pr.SubmittedAt
                FROM PurchaseRequests pr
                JOIN Users u ON pr.CreatedBy = u.Id
                JOIN Warehouses w ON pr.WarehouseId = w.Id
                WHERE pr.Status = 'Submitted'
                ORDER BY pr.RequestDate DESC";

            using (var conn = new SqlConnection(connectionString))
            using (var cmd = new SqlCommand(query, conn))
            {
                conn.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        list.Add(new PurchaseRequest
                        {
                            Id = reader.GetInt32(0),
                            RequestNumber = reader.GetString(1),
                            RequestDate = reader.GetDateTime(2),
                            CreatedBy = reader.GetInt32(3),
                            CreatedByName = reader.GetString(4),
                            WarehouseId = reader.GetInt32(5),
                            WarehouseName = reader.GetString(6),
                            Status = reader.GetString(7),
                            Notes = reader.IsDBNull(8) ? null : reader.GetString(8),
                            SubmittedAt = reader.IsDBNull(9) ? (DateTime?)null : reader.GetDateTime(9)
                        });
                    }
                }
            }
            return list;
        }

        public static PurchaseRequest GetRequestWithItems(int requestId)
        {
            PurchaseRequest request = null;

            using (var conn = new SqlConnection(connectionString))
            {
                conn.Open();

                // Заявка
                string reqQuery = @"
                    SELECT pr.Id, pr.RequestNumber, pr.RequestDate, pr.CreatedBy, u.FullName,
                           pr.WarehouseId, w.Name, pr.Status, pr.Notes
                    FROM PurchaseRequests pr
                    JOIN Users u ON pr.CreatedBy = u.Id
                    JOIN Warehouses w ON pr.WarehouseId = w.Id
                    WHERE pr.Id = @Id";

                using (var cmd = new SqlCommand(reqQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@Id", requestId);

                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            request = new PurchaseRequest
                            {
                                Id = reader.GetInt32(0),
                                RequestNumber = reader.GetString(1),
                                RequestDate = reader.GetDateTime(2),
                                CreatedBy = reader.GetInt32(3),
                                CreatedByName = reader.GetString(4),
                                WarehouseId = reader.GetInt32(5),
                                WarehouseName = reader.GetString(6),
                                Status = reader.GetString(7),
                                Notes = reader.IsDBNull(8) ? null : reader.GetString(8),
                                Items = new List<PurchaseRequestItem>()
                            };
                        }
                    }
                }

                if (request != null)
                {
                    // Позиции
                    string itemsQuery = @"
                        SELECT pri.Id, pri.NomenclatureId, n.Name, u.ShortName,
                               pri.CurrentStock, pri.RequiredQuantity, pri.Notes
                        FROM PurchaseRequestItems pri
                        JOIN Nomenclature n ON pri.NomenclatureId = n.Id
                        JOIN Units u ON n.UnitId = u.Id
                        WHERE pri.RequestId = @Id";

                    using (var itemsCmd = new SqlCommand(itemsQuery, conn))
                    {
                        itemsCmd.Parameters.AddWithValue("@Id", requestId);

                        using (var reader = itemsCmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                request.Items.Add(new PurchaseRequestItem
                                {
                                    Id = reader.GetInt32(0),
                                    NomenclatureId = reader.GetInt32(1),
                                    NomenclatureName = reader.GetString(2),
                                    UnitShortName = reader.GetString(3),
                                    CurrentStock = reader.GetDecimal(4),
                                    RequiredQuantity = reader.GetDecimal(5),
                                    Notes = reader.IsDBNull(6) ? null : reader.GetString(6)
                                });
                            }
                        }
                    }
                }
            }
            return request;
        }

        // ==================== ПОСТАВЩИКИ ====================
        public static List<Supplier> GetAllSuppliers()
        {
            var list = new List<Supplier>();
            string query = "SELECT Id, Name, INN, ContactPerson, Phone, Email, Rating FROM Suppliers WHERE IsActive = 1 ORDER BY Name";

            using (var conn = new SqlConnection(connectionString))
            using (var cmd = new SqlCommand(query, conn))
            {
                conn.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        list.Add(new Supplier
                        {
                            Id = reader.GetInt32(0),
                            Name = reader.GetString(1),
                            INN = reader.IsDBNull(2) ? null : reader.GetString(2),
                            ContactPerson = reader.IsDBNull(3) ? null : reader.GetString(3),
                            Phone = reader.IsDBNull(4) ? null : reader.GetString(4),
                            Email = reader.IsDBNull(5) ? null : reader.GetString(5),
                            Rating = reader.GetInt32(6)
                        });
                    }
                }
            }
            return list;
        }

        public static List<Supplier> GetSuppliersForMaterial(int materialId)
        {
            var list = new List<Supplier>();
            string query = @"
                SELECT s.Id, s.Name, s.INN, s.ContactPerson, s.Phone, s.Email, s.Rating,
                       sm.Price, sm.DeliveryDays, sm.IsPreferred
                FROM Suppliers s
                JOIN SupplierMaterials sm ON s.Id = sm.SupplierId
                WHERE sm.NomenclatureId = @MaterialId AND s.IsActive = 1
                ORDER BY sm.IsPreferred DESC, sm.Price ASC";

            using (var conn = new SqlConnection(connectionString))
            using (var cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@MaterialId", materialId);
                conn.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        list.Add(new Supplier
                        {
                            Id = reader.GetInt32(0),
                            Name = reader.GetString(1),
                            INN = reader.IsDBNull(2) ? null : reader.GetString(2),
                            ContactPerson = reader.IsDBNull(3) ? null : reader.GetString(3),
                            Phone = reader.IsDBNull(4) ? null : reader.GetString(4),
                            Email = reader.IsDBNull(5) ? null : reader.GetString(5),
                            Rating = reader.GetInt32(6)
                        });
                    }
                }
            }
            return list;
        }

        // ==================== ДОГОВОРЫ ====================
        public static int CreateContract(Contract contract)
        {
            using (var conn = new SqlConnection(connectionString))
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction())
                {
                    try
                    {
                        string query = @"
                    INSERT INTO Contracts 
                    (ContractNumber, ContractDate, RequestId, SupplierId, CreatedBy, 
                     TotalAmount, DeliveryTerms, PaymentTerms, Status, Notes)
                    VALUES (@Number, @Date, @RequestId, @SupplierId, @CreatedBy,
                            @TotalAmount, @DeliveryTerms, @PaymentTerms, @Status, @Notes);
                    SELECT SCOPE_IDENTITY();";

                        using (var cmd = new SqlCommand(query, conn, transaction))
                        {
                            cmd.Parameters.AddWithValue("@Number", contract.ContractNumber);
                            cmd.Parameters.AddWithValue("@Date", contract.ContractDate);
                            cmd.Parameters.AddWithValue("@RequestId", (object)contract.RequestId ?? DBNull.Value);
                            cmd.Parameters.AddWithValue("@SupplierId", contract.SupplierId);
                            cmd.Parameters.AddWithValue("@CreatedBy", contract.CreatedBy);
                            cmd.Parameters.AddWithValue("@TotalAmount", (object)contract.TotalAmount ?? DBNull.Value);
                            cmd.Parameters.AddWithValue("@DeliveryTerms", (object)contract.DeliveryTerms ?? DBNull.Value);
                            cmd.Parameters.AddWithValue("@PaymentTerms", (object)contract.PaymentTerms ?? DBNull.Value);
                            cmd.Parameters.AddWithValue("@Status", contract.Status ?? "PendingSign");
                            cmd.Parameters.AddWithValue("@Notes", (object)contract.Notes ?? DBNull.Value);

                            int contractId = Convert.ToInt32(cmd.ExecuteScalar());

                            // Добавляем позиции
                            if (contract.Items != null)
                            {
                                foreach (var item in contract.Items)
                                {
                                    string itemQuery = @"
                                INSERT INTO ContractItems (ContractId, NomenclatureId, Quantity, Price)
                                VALUES (@ContractId, @NomenclatureId, @Quantity, @Price)";

                                    using (var itemCmd = new SqlCommand(itemQuery, conn, transaction))
                                    {
                                        itemCmd.Parameters.AddWithValue("@ContractId", contractId);
                                        itemCmd.Parameters.AddWithValue("@NomenclatureId", item.NomenclatureId);
                                        itemCmd.Parameters.AddWithValue("@Quantity", item.Quantity);
                                        itemCmd.Parameters.AddWithValue("@Price", item.Price);
                                        itemCmd.ExecuteNonQuery();
                                    }
                                }
                            }

                            // Обновляем статус заявки
                            if (contract.RequestId.HasValue)
                            {
                                string updateRequestQuery = "UPDATE PurchaseRequests SET Status = 'Processed' WHERE Id = @RequestId";
                                using (var reqCmd = new SqlCommand(updateRequestQuery, conn, transaction))
                                {
                                    reqCmd.Parameters.AddWithValue("@RequestId", contract.RequestId.Value);
                                    reqCmd.ExecuteNonQuery();
                                }
                            }

                            transaction.Commit();
                            return contractId;
                        }
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        System.Diagnostics.Debug.WriteLine($"Error in CreateContract: {ex.Message}");
                        throw;
                    }
                }
            }
        }

        public static void SendContractForSignature(int contractId)
        {
            string query = "UPDATE Contracts SET Status = 'PendingSign' WHERE Id = @Id";
            using (var conn = new SqlConnection(connectionString))
            using (var cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@Id", contractId);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        public static List<Contract> GetContractsForSignature()
        {
            var list = new List<Contract>();
            string query = @"
        SELECT c.Id, c.ContractNumber, c.ContractDate, c.SupplierId, s.Name as SupplierName,
               c.TotalAmount, c.DeliveryTerms, c.PaymentTerms, c.Status,
               c.CreatedBy, u.FullName as CreatedByName
        FROM Contracts c
        JOIN Suppliers s ON c.SupplierId = s.Id
        JOIN Users u ON c.CreatedBy = u.Id
        WHERE c.Status = 'PendingSign'
        ORDER BY c.ContractDate DESC";

            try
            {
                using (var conn = new SqlConnection(connectionString))
                using (var cmd = new SqlCommand(query, conn))
                {
                    conn.Open();
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new Contract
                            {
                                Id = reader.GetInt32(0),
                                ContractNumber = reader.GetString(1),
                                ContractDate = reader.GetDateTime(2),
                                SupplierId = reader.GetInt32(3),
                                SupplierName = reader.GetString(4),
                                TotalAmount = reader.IsDBNull(5) ? (decimal?)null : reader.GetDecimal(5),
                                DeliveryTerms = reader.IsDBNull(6) ? null : reader.GetString(6),
                                PaymentTerms = reader.IsDBNull(7) ? null : reader.GetString(7),
                                Status = reader.GetString(8),
                                CreatedBy = reader.GetInt32(9),
                                CreatedByName = reader.GetString(10)
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in GetContractsForSignature: {ex.Message}");
            }
            return list;
        }

        public static void SignContract(int contractId, int directorId)
        {
            string query = @"
        UPDATE Contracts 
        SET Status = 'Signed', SignedBy = @DirectorId, SignedAt = GETDATE()
        WHERE Id = @Id AND Status = 'PendingSign'";

            using (var conn = new SqlConnection(connectionString))
            using (var cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@Id", contractId);
                cmd.Parameters.AddWithValue("@DirectorId", directorId);
                conn.Open();
                cmd.ExecuteNonQuery();

                System.Diagnostics.Debug.WriteLine($"Contract {contractId} signed by director {directorId}");
            }
        }

        public static void RejectContract(int contractId, string reason)
        {
            string query = "UPDATE Contracts SET Status = 'Rejected', RejectReason = @Reason WHERE Id = @Id";
            using (var conn = new SqlConnection(connectionString))
            using (var cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@Id", contractId);
                cmd.Parameters.AddWithValue("@Reason", reason);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        // ==================== ЗАКАЗЫ ====================
        public static List<Order> GetOrdersForDelivery()
        {
            var list = new List<Order>();
            string query = @"
        SELECT o.Id, o.OrderNumber, o.OrderDate, o.SupplierId, s.Name as SupplierName,
               o.ExpectedDeliveryDate, o.Status, o.ContractId, c.ContractNumber,
               ISNULL((SELECT SUM(oi.Quantity * oi.Price) FROM OrderItems oi WHERE oi.OrderId = o.Id), 0) as TotalAmount
        FROM Orders o
        JOIN Suppliers s ON o.SupplierId = s.Id
        LEFT JOIN Contracts c ON o.ContractId = c.Id
        ORDER BY o.OrderDate DESC";

            try
            {
                using (var conn = new SqlConnection(connectionString))
                using (var cmd = new SqlCommand(query, conn))
                {
                    conn.Open();
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new Order
                            {
                                Id = reader.GetInt32(0),
                                OrderNumber = reader.GetString(1),
                                OrderDate = reader.GetDateTime(2),
                                SupplierId = reader.GetInt32(3),
                                SupplierName = reader.GetString(4),
                                ExpectedDeliveryDate = reader.IsDBNull(5) ? (DateTime?)null : reader.GetDateTime(5),
                                Status = reader.GetString(6),
                                ContractId = reader.IsDBNull(7) ? (int?)null : reader.GetInt32(7),
                                ContractNumber = reader.IsDBNull(8) ? null : reader.GetString(8),
                                TotalAmount = reader.GetDecimal(9)
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in GetOrdersForDelivery: {ex.Message}");
            }
            return list;
        }

        public static Order GetOrderWithItems(int orderId)
        {
            Order order = null;

            using (var conn = new SqlConnection(connectionString))
            {
                conn.Open();

                string orderQuery = @"
                    SELECT o.Id, o.OrderNumber, o.OrderDate, o.SupplierId, s.Name,
                           o.ExpectedDeliveryDate, o.Status
                    FROM Orders o
                    JOIN Suppliers s ON o.SupplierId = s.Id
                    WHERE o.Id = @Id";

                using (var cmd = new SqlCommand(orderQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@Id", orderId);

                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            order = new Order
                            {
                                Id = reader.GetInt32(0),
                                OrderNumber = reader.GetString(1),
                                OrderDate = reader.GetDateTime(2),
                                SupplierId = reader.GetInt32(3),
                                SupplierName = reader.GetString(4),
                                ExpectedDeliveryDate = reader.IsDBNull(5) ? (DateTime?)null : reader.GetDateTime(5),
                                Status = reader.GetString(6),
                                Items = new List<OrderItem>()
                            };
                        }
                    }
                }

                if (order != null)
                {
                    string itemsQuery = @"
                        SELECT oi.Id, oi.NomenclatureId, n.Name, u.ShortName,
                               oi.Quantity, oi.Price,
                               ISNULL((SELECT SUM(AcceptedQuantity) FROM DeliveryItems di 
                                       JOIN Deliveries d ON di.DeliveryId = d.Id 
                                       WHERE d.OrderId = @Id AND di.NomenclatureId = oi.NomenclatureId), 0) as Received
                        FROM OrderItems oi
                        JOIN Nomenclature n ON oi.NomenclatureId = n.Id
                        JOIN Units u ON n.UnitId = u.Id
                        WHERE oi.OrderId = @Id";

                    using (var itemsCmd = new SqlCommand(itemsQuery, conn))
                    {
                        itemsCmd.Parameters.AddWithValue("@Id", orderId);

                        using (var reader = itemsCmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                order.Items.Add(new OrderItem
                                {
                                    Id = reader.GetInt32(0),
                                    NomenclatureId = reader.GetInt32(1),
                                    NomenclatureName = reader.GetString(2),
                                    UnitShortName = reader.GetString(3),
                                    Quantity = reader.GetDecimal(4),
                                    Price = reader.GetDecimal(5),
                                    ReceivedQuantity = reader.GetDecimal(6)
                                });
                            }
                        }
                    }
                }
            }
            return order;
        }

        // ==================== ПОСТАВКИ ====================
        public static int CreateDelivery(Delivery delivery)
        {
            using (var conn = new SqlConnection(connectionString))
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction())
                {
                    try
                    {
                        string query = @"
                            INSERT INTO Deliveries 
                            (DeliveryNumber, DeliveryDate, OrderId, SupplierId, WarehouseId, 
                             ReceivedBy, InvoiceNumber, Status, Notes)
                            VALUES (@Number, @Date, @OrderId, @SupplierId, @WarehouseId,
                                    @ReceivedBy, @InvoiceNumber, 'Draft', @Notes);
                            SELECT SCOPE_IDENTITY();";

                        using (var cmd = new SqlCommand(query, conn, transaction))
                        {
                            cmd.Parameters.AddWithValue("@Number", delivery.DeliveryNumber);
                            cmd.Parameters.AddWithValue("@Date", delivery.DeliveryDate);
                            cmd.Parameters.AddWithValue("@OrderId", delivery.OrderId);
                            cmd.Parameters.AddWithValue("@SupplierId", delivery.SupplierId);
                            cmd.Parameters.AddWithValue("@WarehouseId", delivery.WarehouseId);
                            cmd.Parameters.AddWithValue("@ReceivedBy", delivery.ReceivedBy);
                            cmd.Parameters.AddWithValue("@InvoiceNumber", (object)delivery.InvoiceNumber ?? DBNull.Value);
                            cmd.Parameters.AddWithValue("@Notes", (object)delivery.Notes ?? DBNull.Value);

                            int deliveryId = Convert.ToInt32(cmd.ExecuteScalar());

                            foreach (var item in delivery.Items)
                            {
                                string itemQuery = @"
                                    INSERT INTO DeliveryItems 
                                    (DeliveryId, NomenclatureId, OrderedQuantity, ReceivedQuantity, 
                                     AcceptedQuantity, RejectedQuantity, Price, QualityStatus, 
                                     RejectReason, BatchNumber, CertificateNumber)
                                    VALUES (@DeliveryId, @NomenclatureId, @OrderedQuantity, @ReceivedQuantity,
                                            @AcceptedQuantity, @RejectedQuantity, @Price, @QualityStatus,
                                            @RejectReason, @BatchNumber, @CertificateNumber)";

                                using (var itemCmd = new SqlCommand(itemQuery, conn, transaction))
                                {
                                    itemCmd.Parameters.AddWithValue("@DeliveryId", deliveryId);
                                    itemCmd.Parameters.AddWithValue("@NomenclatureId", item.NomenclatureId);
                                    itemCmd.Parameters.AddWithValue("@OrderedQuantity", item.OrderedQuantity);
                                    itemCmd.Parameters.AddWithValue("@ReceivedQuantity", item.ReceivedQuantity);
                                    itemCmd.Parameters.AddWithValue("@AcceptedQuantity", item.AcceptedQuantity);
                                    itemCmd.Parameters.AddWithValue("@RejectedQuantity", item.RejectedQuantity);
                                    itemCmd.Parameters.AddWithValue("@Price", item.Price);
                                    itemCmd.Parameters.AddWithValue("@QualityStatus", item.QualityStatus);
                                    itemCmd.Parameters.AddWithValue("@RejectReason", (object)item.RejectReason ?? DBNull.Value);
                                    itemCmd.Parameters.AddWithValue("@BatchNumber", (object)item.BatchNumber ?? DBNull.Value);
                                    itemCmd.Parameters.AddWithValue("@CertificateNumber", (object)item.CertificateNumber ?? DBNull.Value);
                                    itemCmd.ExecuteNonQuery();
                                }
                            }

                            transaction.Commit();
                            return deliveryId;
                        }
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        public static void PostDelivery(int deliveryId)
        {
            using (var conn = new SqlConnection(connectionString))
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction())
                {
                    try
                    {
                        string getQuery = @"
                            SELECT d.WarehouseId, di.NomenclatureId, di.AcceptedQuantity
                            FROM Deliveries d
                            JOIN DeliveryItems di ON d.Id = di.DeliveryId
                            WHERE d.Id = @Id";

                        using (var getCmd = new SqlCommand(getQuery, conn, transaction))
                        {
                            getCmd.Parameters.AddWithValue("@Id", deliveryId);

                            var updates = new List<Tuple<int, decimal>>();
                            int warehouseId = 0;

                            using (var reader = getCmd.ExecuteReader())
                            {
                                while (reader.Read())
                                {
                                    warehouseId = reader.GetInt32(0);
                                    updates.Add(new Tuple<int, decimal>(reader.GetInt32(1), reader.GetDecimal(2)));
                                }
                            }

                            foreach (var update in updates)
                            {
                                string upsertQuery = @"
                                    IF EXISTS (SELECT 1 FROM StockBalances WHERE NomenclatureId = @NomenclatureId AND WarehouseId = @WarehouseId)
                                        UPDATE StockBalances SET Quantity = Quantity + @Quantity, LastUpdated = GETDATE()
                                        WHERE NomenclatureId = @NomenclatureId AND WarehouseId = @WarehouseId
                                    ELSE
                                        INSERT INTO StockBalances (NomenclatureId, WarehouseId, Quantity)
                                        VALUES (@NomenclatureId, @WarehouseId, @Quantity)";

                                using (var upsertCmd = new SqlCommand(upsertQuery, conn, transaction))
                                {
                                    upsertCmd.Parameters.AddWithValue("@NomenclatureId", update.Item1);
                                    upsertCmd.Parameters.AddWithValue("@WarehouseId", warehouseId);
                                    upsertCmd.Parameters.AddWithValue("@Quantity", update.Item2);
                                    upsertCmd.ExecuteNonQuery();
                                }
                            }

                            string updateQuery = "UPDATE Deliveries SET Status = 'Posted', PostedAt = GETDATE() WHERE Id = @Id";
                            using (var updateCmd = new SqlCommand(updateQuery, conn, transaction))
                            {
                                updateCmd.Parameters.AddWithValue("@Id", deliveryId);
                                updateCmd.ExecuteNonQuery();
                            }

                            string orderQuery = @"
                                UPDATE Orders 
                                SET Status = CASE 
                                    WHEN (SELECT SUM(AcceptedQuantity) FROM DeliveryItems di 
                                          JOIN Deliveries d ON di.DeliveryId = d.Id 
                                          WHERE d.OrderId = o.Id) >= (SELECT SUM(Quantity) FROM OrderItems WHERE OrderId = o.Id)
                                    THEN 'Completed'
                                    ELSE 'PartiallyReceived'
                                END
                                FROM Orders o
                                WHERE o.Id = (SELECT OrderId FROM Deliveries WHERE Id = @Id)";

                            using (var orderCmd = new SqlCommand(orderQuery, conn, transaction))
                            {
                                orderCmd.Parameters.AddWithValue("@Id", deliveryId);
                                orderCmd.ExecuteNonQuery();
                            }

                            transaction.Commit();
                        }
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        // ==================== СТАТИСТИКА ====================
        public static int GetActiveContractsCount()
        {
            string query = "SELECT COUNT(*) FROM Contracts WHERE Status = 'Signed'";
            using (var conn = new SqlConnection(connectionString))
            using (var cmd = new SqlCommand(query, conn))
            {
                conn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        public static int GetActiveOrdersCount()
        {
            string query = "SELECT COUNT(*) FROM Orders WHERE Status IN ('Sent', 'Confirmed', 'InTransit')";
            using (var conn = new SqlConnection(connectionString))
            using (var cmd = new SqlCommand(query, conn))
            {
                conn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }
        public static List<Contract> GetSignedContracts()
        {
            var list = new List<Contract>();
            string query = @"
        SELECT c.Id, c.ContractNumber, c.ContractDate, c.SupplierId, s.Name as SupplierName,
               c.TotalAmount, c.DeliveryTerms, c.PaymentTerms, c.Status, 
               c.SignedAt, c.SignedBy, u.FullName as SignedByName,
               c.RequestId, c.CreatedBy, cu.FullName as CreatedByName
        FROM Contracts c
        JOIN Suppliers s ON c.SupplierId = s.Id
        LEFT JOIN Users u ON c.SignedBy = u.Id
        LEFT JOIN Users cu ON c.CreatedBy = cu.Id
        WHERE c.Status = 'Signed'
        ORDER BY c.SignedAt DESC";

            try
            {
                using (var conn = new SqlConnection(connectionString))
                using (var cmd = new SqlCommand(query, conn))
                {
                    conn.Open();
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new Contract
                            {
                                Id = reader.GetInt32(0),
                                ContractNumber = reader.GetString(1),
                                ContractDate = reader.GetDateTime(2),
                                SupplierId = reader.GetInt32(3),
                                SupplierName = reader.GetString(4),
                                TotalAmount = reader.IsDBNull(5) ? (decimal?)null : reader.GetDecimal(5),
                                DeliveryTerms = reader.IsDBNull(6) ? null : reader.GetString(6),
                                PaymentTerms = reader.IsDBNull(7) ? null : reader.GetString(7),
                                Status = reader.GetString(8),
                                SignedAt = reader.IsDBNull(9) ? (DateTime?)null : reader.GetDateTime(9),
                                SignedBy = reader.IsDBNull(10) ? (int?)null : reader.GetInt32(10),
                                SignedByName = reader.IsDBNull(11) ? null : reader.GetString(11),
                                CreatedBy = reader.GetInt32(13),
                                CreatedByName = reader.IsDBNull(14) ? null : reader.GetString(14)
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in GetSignedContracts: {ex.Message}");
            }
            return list;
        }

        // Создать заказ из договора
        public static int CreateOrderFromContract(Order order)
        {
            using (var conn = new SqlConnection(connectionString))
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction())
                {
                    try
                    {
                        string query = @"
                    INSERT INTO Orders 
                    (OrderNumber, OrderDate, ContractId, SupplierId, CreatedBy, 
                     ExpectedDeliveryDate, Status, Notes)
                    VALUES (@Number, @Date, @ContractId, @SupplierId, @CreatedBy,
                            @ExpectedDate, @Status, @Notes);
                    SELECT SCOPE_IDENTITY();";

                        using (var cmd = new SqlCommand(query, conn, transaction))
                        {
                            cmd.Parameters.AddWithValue("@Number", order.OrderNumber);
                            cmd.Parameters.AddWithValue("@Date", order.OrderDate);
                            cmd.Parameters.AddWithValue("@ContractId", order.ContractId);
                            cmd.Parameters.AddWithValue("@SupplierId", order.SupplierId);
                            cmd.Parameters.AddWithValue("@CreatedBy", order.CreatedBy);
                            cmd.Parameters.AddWithValue("@ExpectedDate", (object)order.ExpectedDeliveryDate ?? DBNull.Value);
                            cmd.Parameters.AddWithValue("@Status", order.Status ?? "Draft");
                            cmd.Parameters.AddWithValue("@Notes", (object)order.Notes ?? DBNull.Value);

                            int orderId = Convert.ToInt32(cmd.ExecuteScalar());

                            // Копируем позиции из договора
                            string copyItemsQuery = @"
                        INSERT INTO OrderItems (OrderId, NomenclatureId, Quantity, Price)
                        SELECT @OrderId, NomenclatureId, Quantity, Price
                        FROM ContractItems
                        WHERE ContractId = @ContractId";

                            using (var itemCmd = new SqlCommand(copyItemsQuery, conn, transaction))
                            {
                                itemCmd.Parameters.AddWithValue("@OrderId", orderId);
                                itemCmd.Parameters.AddWithValue("@ContractId", order.ContractId);
                                itemCmd.ExecuteNonQuery();
                            }

                            transaction.Commit();
                            System.Diagnostics.Debug.WriteLine($"Order {order.OrderNumber} created from contract {order.ContractId}");
                            return orderId;
                        }
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        System.Diagnostics.Debug.WriteLine($"Error in CreateOrderFromContract: {ex.Message}");
                        throw;
                    }
                }
            }
        }

        // Отправить заказ поставщику (меняет статус)
        public static void SendOrderToSupplier(int orderId)
        {
            string query = "UPDATE Orders SET Status = 'Sent' WHERE Id = @Id AND Status = 'Draft'";
            using (var conn = new SqlConnection(connectionString))
            using (var cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@Id", orderId);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        // Подтвердить заказ (поставщик подтвердил)
        public static void ConfirmOrder(int orderId, DateTime expectedDeliveryDate)
        {
            string query = @"
        UPDATE Orders 
        SET Status = 'Confirmed', ExpectedDeliveryDate = @ExpectedDate 
        WHERE Id = @Id AND Status = 'Sent'";

            using (var conn = new SqlConnection(connectionString))
            using (var cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@Id", orderId);
                cmd.Parameters.AddWithValue("@ExpectedDate", expectedDeliveryDate);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        // Отправить заказ в путь
        public static void ShipOrder(int orderId)
        {
            string query = "UPDATE Orders SET Status = 'InTransit' WHERE Id = @Id AND Status = 'Confirmed'";
            using (var conn = new SqlConnection(connectionString))
            using (var cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@Id", orderId);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        // Получить заказы для кладовщика (подтвержденные и в пути)
        public static List<Order> GetOrdersForStorekeeper()
        {
            var list = new List<Order>();
            string query = @"
        SELECT o.Id, o.OrderNumber, o.OrderDate, o.SupplierId, s.Name as SupplierName,
               o.ExpectedDeliveryDate, o.Status, o.ContractId, c.ContractNumber
        FROM Orders o
        JOIN Suppliers s ON o.SupplierId = s.Id
        LEFT JOIN Contracts c ON o.ContractId = c.Id
        WHERE o.Status IN ('Confirmed', 'InTransit', 'Sent')
        ORDER BY o.ExpectedDeliveryDate";

            try
            {
                using (var conn = new SqlConnection(connectionString))
                using (var cmd = new SqlCommand(query, conn))
                {
                    conn.Open();
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new Order
                            {
                                Id = reader.GetInt32(0),
                                OrderNumber = reader.GetString(1),
                                OrderDate = reader.GetDateTime(2),
                                SupplierId = reader.GetInt32(3),
                                SupplierName = reader.GetString(4),
                                ExpectedDeliveryDate = reader.IsDBNull(5) ? (DateTime?)null : reader.GetDateTime(5),
                                Status = reader.GetString(6),
                                ContractId = reader.IsDBNull(7) ? (int?)null : reader.GetInt32(7),
                                ContractNumber = reader.IsDBNull(8) ? null : reader.GetString(8)
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in GetOrdersForStorekeeper: {ex.Message}");
            }
            return list;
        }
        public static List<Order> GetAllOrders()
        {
            var list = new List<Order>();
            string query = @"
        SELECT o.Id, o.OrderNumber, o.OrderDate, o.SupplierId, s.Name as SupplierName,
               o.ExpectedDeliveryDate, o.Status, o.ContractId, c.ContractNumber,
               ISNULL((SELECT SUM(oi.Quantity * oi.Price) FROM OrderItems oi WHERE oi.OrderId = o.Id), 0) as TotalAmount
        FROM Orders o
        JOIN Suppliers s ON o.SupplierId = s.Id
        LEFT JOIN Contracts c ON o.ContractId = c.Id
        ORDER BY o.OrderDate DESC";

            try
            {
                using (var conn = new SqlConnection(connectionString))
                using (var cmd = new SqlCommand(query, conn))
                {
                    conn.Open();
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new Order
                            {
                                Id = reader.GetInt32(0),
                                OrderNumber = reader.GetString(1),
                                OrderDate = reader.GetDateTime(2),
                                SupplierId = reader.GetInt32(3),
                                SupplierName = reader.GetString(4),
                                ExpectedDeliveryDate = reader.IsDBNull(5) ? (DateTime?)null : reader.GetDateTime(5),
                                Status = reader.GetString(6),
                                ContractId = reader.IsDBNull(7) ? (int?)null : reader.GetInt32(7),
                                ContractNumber = reader.IsDBNull(8) ? null : reader.GetString(8),
                                TotalAmount = reader.GetDecimal(9)
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in GetAllOrders: {ex.Message}");
            }
            return list;
        }

        // BusinessData.cs - добавить метод
        public static Order GetOrderById(int orderId)
        {
            Order order = null;
            string query = @"
        SELECT o.Id, o.OrderNumber, o.OrderDate, o.SupplierId, s.Name as SupplierName,
               o.ExpectedDeliveryDate, o.Status, o.ContractId, c.ContractNumber, o.Notes,
               ISNULL((SELECT SUM(oi.Quantity * oi.Price) FROM OrderItems oi WHERE oi.OrderId = o.Id), 0) as TotalAmount
        FROM Orders o
        JOIN Suppliers s ON o.SupplierId = s.Id
        LEFT JOIN Contracts c ON o.ContractId = c.Id
        WHERE o.Id = @Id";

            try
            {
                using (var conn = new SqlConnection(connectionString))
                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Id", orderId);
                    conn.Open();

                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            order = new Order
                            {
                                Id = reader.GetInt32(0),
                                OrderNumber = reader.GetString(1),
                                OrderDate = reader.GetDateTime(2),
                                SupplierId = reader.GetInt32(3),
                                SupplierName = reader.GetString(4),
                                ExpectedDeliveryDate = reader.IsDBNull(5) ? (DateTime?)null : reader.GetDateTime(5),
                                Status = reader.GetString(6),
                                ContractId = reader.IsDBNull(7) ? (int?)null : reader.GetInt32(7),
                                ContractNumber = reader.IsDBNull(8) ? null : reader.GetString(8),
                                Notes = reader.IsDBNull(9) ? null : reader.GetString(9),
                                TotalAmount = reader.GetDecimal(10),
                                Items = new List<OrderItem>()
                            };
                        }
                    }

                    if (order != null)
                    {
                        // Загружаем позиции
                        string itemsQuery = @"
                    SELECT oi.Id, oi.NomenclatureId, n.Name, u.ShortName, oi.Quantity, oi.Price
                    FROM OrderItems oi
                    JOIN Nomenclature n ON oi.NomenclatureId = n.Id
                    JOIN Units u ON n.UnitId = u.Id
                    WHERE oi.OrderId = @OrderId";

                        using (var itemsCmd = new SqlCommand(itemsQuery, conn))
                        {
                            itemsCmd.Parameters.AddWithValue("@OrderId", orderId);
                            using (var reader = itemsCmd.ExecuteReader())
                            {
                                while (reader.Read())
                                {
                                    order.Items.Add(new OrderItem
                                    {
                                        Id = reader.GetInt32(0),
                                        NomenclatureId = reader.GetInt32(1),
                                        NomenclatureName = reader.GetString(2),
                                        UnitShortName = reader.GetString(3),
                                        Quantity = reader.GetDecimal(4),
                                        Price = reader.GetDecimal(5)
                                    });
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in GetOrderById: {ex.Message}");
            }
            return order;
        }
    }
}
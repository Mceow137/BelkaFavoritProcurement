// Models/BusinessModels.cs
using System;
using System.Collections.Generic;

namespace BelkaFavoritProcurement
{
    // ==================== ПОЛЬЗОВАТЕЛИ ====================
    public class User
    {
        public int Id { get; set; }
        public string Login { get; set; }
        public string FullName { get; set; }
        public int RoleId { get; set; }
        public string RoleName { get; set; }
    }

    public static class UserRole
    {
        public const int Storekeeper = 1;
        public const int Purchaser = 2;
        public const int Director = 3;
        public const int Admin = 4;
    }

    // ==================== СПРАВОЧНИКИ ====================
    public class Warehouse
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }

    public class Supplier
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string INN { get; set; }
        public string ContactPerson { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public int Rating { get; set; }
        public bool IsActive { get; set; }
    }

    public class Nomenclature
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Article { get; set; }
        public int CategoryId { get; set; }
        public string CategoryName { get; set; }
        public int UnitId { get; set; }
        public string UnitName { get; set; }
        public string UnitShortName { get; set; }
        public decimal? MinStock { get; set; }
        public decimal? OptimalStock { get; set; }
        public decimal CurrentStock { get; set; }
        public decimal Shortage => (MinStock ?? 0) - CurrentStock;
        public bool IsLowStock => CurrentStock <= (MinStock ?? 0);
    }

    // ==================== ЗАЯВКИ НА ЗАКУПКУ ====================
    public class PurchaseRequest
    {
        public int Id { get; set; }
        public string RequestNumber { get; set; }
        public DateTime RequestDate { get; set; }
        public int CreatedBy { get; set; }
        public string CreatedByName { get; set; }
        public int WarehouseId { get; set; }
        public string WarehouseName { get; set; }
        public string Status { get; set; }
        public string Notes { get; set; }
        public DateTime? SubmittedAt { get; set; }
        public List<PurchaseRequestItem> Items { get; set; }
    }

    public class PurchaseRequestItem
    {
        public int Id { get; set; }
        public int RequestId { get; set; }
        public int NomenclatureId { get; set; }
        public string NomenclatureName { get; set; }
        public string UnitShortName { get; set; }
        public decimal CurrentStock { get; set; }
        public decimal RequiredQuantity { get; set; }
        public string Notes { get; set; }
    }

    // ==================== ДОГОВОРЫ ====================
    public class Contract
    {
        public int Id { get; set; }
        public string ContractNumber { get; set; }
        public DateTime ContractDate { get; set; }
        public int? RequestId { get; set; }
        public string RequestNumber { get; set; }
        public int SupplierId { get; set; }
        public string SupplierName { get; set; }
        public int CreatedBy { get; set; }
        public string CreatedByName { get; set; }
        public decimal? TotalAmount { get; set; }
        public string DeliveryTerms { get; set; }
        public string PaymentTerms { get; set; }
        public string Status { get; set; }
        public int? SignedBy { get; set; }
        public string SignedByName { get; set; }
        public DateTime? SignedAt { get; set; }
        public string RejectReason { get; set; }
        public string Notes { get; set; }
        public List<ContractItem> Items { get; set; }
        public bool CanCreateOrder => Status == "Signed";
        public string StatusText
        {
            get
            {
                switch (Status)
                {
                    case "Draft": return "Черновик";
                    case "PendingSign": return "На подписи";
                    case "Signed": return "Подписан";
                    case "Rejected": return "Отклонен";
                    case "Active": return "Активен";
                    case "Completed": return "Завершен";
                    default: return Status;
                }
            }
        }
    }

    public class ContractItem
    {
        public int Id { get; set; }
        public int ContractId { get; set; }
        public int NomenclatureId { get; set; }
        public string NomenclatureName { get; set; }
        public string UnitShortName { get; set; }
        public decimal Quantity { get; set; }
        public decimal Price { get; set; }
        public decimal Amount => Quantity * Price;
    }

    // ==================== ЗАКАЗЫ ====================
    public class Order
    {
        public int Id { get; set; }
        public string OrderNumber { get; set; }
        public DateTime OrderDate { get; set; }
        
        public int SupplierId { get; set; }
        public string SupplierName { get; set; }
        public int CreatedBy { get; set; }
        public string CreatedByName { get; set; }
        public DateTime? ExpectedDeliveryDate { get; set; }
        public string Status { get; set; }
        public string Notes { get; set; }
        public List<OrderItem> Items { get; set; }
        public decimal TotalAmount { get; set; }
        public int? ContractId { get; set; }
        public string ContractNumber { get; set; }
        public DateTime? ActualDeliveryDate { get; set; }
        public bool CanReceive => Status == "Confirmed" || Status == "InTransit";
    }

    public class OrderItem
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public int NomenclatureId { get; set; }
        public string NomenclatureName { get; set; }
        public string UnitShortName { get; set; }
        public decimal Quantity { get; set; }
        public decimal Price { get; set; }
        public decimal Amount => Quantity * Price;
        public decimal ReceivedQuantity { get; set; }
    }

    // ==================== ПОСТАВКИ ====================
    public class Delivery
    {
        public int Id { get; set; }
        public string DeliveryNumber { get; set; }
        public DateTime DeliveryDate { get; set; }
        public int OrderId { get; set; }
        public string OrderNumber { get; set; }
        public int SupplierId { get; set; }
        public string SupplierName { get; set; }
        public int WarehouseId { get; set; }
        public string WarehouseName { get; set; }
        public int ReceivedBy { get; set; }
        public string ReceivedByName { get; set; }
        public string InvoiceNumber { get; set; }
        public string Status { get; set; }
        public string Notes { get; set; }
        public List<DeliveryItem> Items { get; set; }
    }

    public class DeliveryItem
    {
        public int Id { get; set; }
        public int DeliveryId { get; set; }
        public int NomenclatureId { get; set; }
        public string NomenclatureName { get; set; }
        public string UnitShortName { get; set; }
        public decimal OrderedQuantity { get; set; }
        public decimal ReceivedQuantity { get; set; }
        public decimal AcceptedQuantity { get; set; }
        public decimal RejectedQuantity { get; set; }
        public decimal Price { get; set; }
        public string QualityStatus { get; set; }
        public string RejectReason { get; set; }
        public string BatchNumber { get; set; }
        public string CertificateNumber { get; set; }
        public decimal Amount => AcceptedQuantity * Price;
    }

}
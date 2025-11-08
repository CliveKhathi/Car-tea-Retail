using Azure;
using Azure.Data.Tables;
using System;

namespace Car_tea_Retail.Models
{
    public class CartItem : ITableEntity
    {
        public string PartitionKey { get; set; }  // customerEmail.ToLower()
        public string RowKey { get; set; }        // productId

        public string ProductName { get; set; }
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        public DateTime AddedOn { get; set; }

        public ETag ETag { get; set; }
        public DateTimeOffset? Timestamp { get; set; }

        // You can leave this empty constructor for Table SDK
        public CartItem() { }
    }
}

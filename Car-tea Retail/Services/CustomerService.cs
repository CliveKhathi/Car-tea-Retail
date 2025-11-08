using Azure;
using Azure.Data.Tables;
using Car_tea_Retail.Models;

namespace Car_tea_Retail.Services
{
    public class CustomerService
    {
        private readonly TableClient _table;
        public CustomerService(TableServiceClient tableService) {

            _table = tableService.GetTableClient("Customers");
            _table.CreateIfNotExists();

        }

        // Register a new customer
        public async Task<bool> RegisterCustomerAsync(Customer customer)
        {
            var existing = await _table.GetEntityIfExistsAsync<Customer>(
                customer.PartitionKey, customer.RowKey);

            if (existing.HasValue) return false;

            customer.PasswordHash = HashPassword(customer.PasswordHash.Trim());
            customer.RegisteredOn = DateTime.UtcNow;
            customer.IsActive = true;

            await _table.AddEntityAsync(customer);
            return true;
        }

        public async Task<Customer?> LoginCustomerAsync(string rowKey, string password)
        {
            try
            {
                var response = await _table.GetEntityAsync<Customer>("Customer", rowKey);
                var customer = response.Value;

                bool isValid = VerifyPassword(password.Trim(), customer.PasswordHash);

                if (isValid && customer.IsActive)
                    return customer;

                return null;
            }
            catch (RequestFailedException ex) when (ex.Status == 404)
            {
                return null;
            }
        }


        private string HashPassword(string password)
        {
            var passwordHash = BCrypt.Net.BCrypt.EnhancedHashPassword(password, 13);
            return passwordHash;
        }

        private bool VerifyPassword(string input, string storedHash)
        {

            bool check = BCrypt.Net.BCrypt.EnhancedVerify(input, storedHash);

            if (check==false)return false;

            return true;
        }

        public async Task<List<Customer>> GetActiveCustomersAsync()
        {
            var customers = new List<Customer>();

            await foreach (var customer in _table.QueryAsync<Customer>(c => c.PartitionKey == "Customer" && c.IsActive))
            {
                customers.Add(customer);
            }

            return customers;
        }
    }
}

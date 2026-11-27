using System.Collections.Generic;
namespace Animal_Spa.Common
{
    // Temporary mock status only; do not use as authorization or persistent storage.
    public static class ProfileStatusDemo
    {
        private static readonly HashSet<int> Customers = new();
        private static readonly HashSet<int> Pets = new();
        public static bool IsCustomerInactive(int id) => Customers.Contains(id);
        public static bool IsPetInactive(int id) => Pets.Contains(id);
        public static void DeactivateCustomer(int id) => Customers.Add(id);
        public static void DeactivatePet(int id) => Pets.Add(id);
    }
}

using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Animal_Spa.Models;
using Animal_Spa.Common;

namespace Animal_Spa.Components
{
    public partial class SELECT_PET : UserControl
    {
        private int _customerId;
        private bool remoteMode; public void UseRemoteMode()=>remoteMode=true;
        public event Action? CancelRequested; public event Action? SelectionChanged;
        public event Action<PetDetailItem>? ConfirmRequested;
        public void RestoreSelection(int id) { PetList.SelectedItem = PetList.Items.OfType<PetDetailItem>().FirstOrDefault(p=>p.Id==id); UpdateSelection(); }
        public SELECT_PET() { InitializeComponent(); }
        public void ClearCustomer()
        {
            _customerId = 0; PetList.ItemsSource = null; PetList.SelectedIndex = -1;
            EmptyText.Text = "Select a customer first."; EmptyText.Visibility = Visibility.Visible;
            UpdateSelection();
        }
        public void LoadCustomer(CustomerDetailItem customer)
        {
            _customerId = customer.Id;
            EmptyText.Text = "No active registered pets. Please contact the receptionist to add a pet.";
            var pets = customer.Pets.Where(p => !p.IsInactive && (remoteMode || (!ProfileStatusDemo.IsPetInactive(p.Id) && !ProfileStatusDemo.IsCustomerInactive(customer.Id)))).ToList();
            PetList.ItemsSource = pets;
            PetList.SelectedIndex = -1;
            EmptyText.Visibility = pets.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            UpdateSelection();
        }
        private void PetList_SelectionChanged(object sender, SelectionChangedEventArgs e) { UpdateSelection(); SelectionChanged?.Invoke(); }
        private void UpdateSelection()
        {
            if (SelectedText == null || ConfirmButton == null) return;
            var pet = PetList.SelectedItem as PetDetailItem;
            SelectedText.Text = pet == null ? "Selected pet: —" : $"Selected pet: {pet.Name} · {pet.Type}";
            ConfirmButton.IsEnabled = pet != null;
        }
        private void Cancel_Click(object sender, RoutedEventArgs e) => CancelRequested?.Invoke();
        private void Confirm_Click(object sender, RoutedEventArgs e)
        {
            if (PetList.SelectedItem is PetDetailItem pet && !pet.IsInactive && (remoteMode || (!ProfileStatusDemo.IsPetInactive(pet.Id) && !ProfileStatusDemo.IsCustomerInactive(_customerId)))) ConfirmRequested?.Invoke(pet);
        }
    }
}

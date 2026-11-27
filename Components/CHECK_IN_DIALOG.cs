using System;
using System.Windows;
using System.Windows.Controls;

namespace Animal_Spa.Components
{
    public partial class CHECK_IN_DIALOG : UserControl
    {
        public event Action? ConfirmRequested;
        public event Action? CancelRequested;
        public CHECK_IN_DIALOG() { InitializeComponent(); }
        public void LoadBooking(Animal_Spa.Models.ReceptionistBooking booking) { BookingLabel.Text = "Booking #" + booking.BookingCode; CustomerPet.Text = booking.CustomerPetLabel; }
        private void Cancel_Click(object sender, RoutedEventArgs e) => CancelRequested?.Invoke();
        private void Confirm_Click(object sender, RoutedEventArgs e) => ConfirmRequested?.Invoke();
    }
}

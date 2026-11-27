using System;
using System.Windows;
using System.Windows.Controls;

namespace Animal_Spa.Components
{
    public partial class CANCEL_BOOKING_DIALOG : UserControl
    {
        public event Action? ConfirmRequested;
        public event Action? CancelRequested;
        public CANCEL_BOOKING_DIALOG() { InitializeComponent(); }
        public void LoadBooking(Animal_Spa.Models.ReceptionistBooking booking) { BookingLabel.Text = "Booking #" + booking.BookingCode; CustomerPet.Text = booking.CustomerPetLabel; }
        public void SetGroupPreview() { TransitionLabel.Text = "CONFIRMED → CANCELLED"; ConfirmButton.IsEnabled = false; ConfirmButton.ToolTip = "Requires full service-line handover validation."; ToolTipService.SetShowOnDisabled(ConfirmButton, true); }
        private void Cancel_Click(object sender, RoutedEventArgs e) => CancelRequested?.Invoke();
        private void Confirm_Click(object sender, RoutedEventArgs e) => ConfirmRequested?.Invoke();
    }
}

using System;
using System.Windows;
using System.Windows.Controls;

namespace Animal_Spa.Components
{
    public partial class DISCARD_BOOKING_DIALOG : UserControl
    {
        public event Action? ConfirmRequested;
        public event Action? CancelRequested;
        public DISCARD_BOOKING_DIALOG() { InitializeComponent(); }

        public void LoadDraft(string question, string customer, string pet, int count)
        {
            QuestionText.Text = question;
            CustomerText.Text = customer;
            PetText.Text = pet;
            string services = count == 1 ? "1 selected service" : $"{count} selected services";
            WarningText.Text = $"You will lose {services} and the appointment details.";
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) => CancelRequested?.Invoke();
        private void Confirm_Click(object sender, RoutedEventArgs e) => ConfirmRequested?.Invoke();
    }
}

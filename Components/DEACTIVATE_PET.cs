using System;
using System.Windows;
using System.Windows.Controls;

namespace Animal_Spa.Components
{
    public partial class DEACTIVATE_PET : UserControl
    {
        public event Action? ConfirmRequested;
        public event Action? CancelRequested;
        public DEACTIVATE_PET() { InitializeComponent(); }
        public void LoadProfile(string name) => QuestionText.Text = $"Deactivate {name}?";
        private void Cancel_Click(object sender, RoutedEventArgs e) => CancelRequested?.Invoke();
        private void Confirm_Click(object sender, RoutedEventArgs e) => ConfirmRequested?.Invoke();
    }
}

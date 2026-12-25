using System.Windows;
using System.Windows.Controls;
namespace Animal_Spa.Components
{
    public partial class SAVE_CUSTOMER : UserControl
    {
        public string Choice { get; private set; } = "Cancel";
        public SAVE_CUSTOMER() : this(false) { }
        public SAVE_CUSTOMER(bool leaving) { InitializeComponent(); DiscardButton.Visibility = leaving ? Visibility.Visible : Visibility.Collapsed; CancelButton.Visibility = leaving ? Visibility.Collapsed : Visibility.Visible; }
        private void Choose(string choice) { Choice=choice; Window.GetWindow(this)?.Close(); }
        private void Cancel_Click(object sender, RoutedEventArgs e) => Choose("Cancel");
        private void Confirm_Click(object sender, RoutedEventArgs e) => Choose("Save");
        private void Discard_Click(object sender, RoutedEventArgs e) => Choose("Discard");
    }
}

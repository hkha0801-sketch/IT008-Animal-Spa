using System;
using System.Windows;
using System.Windows.Controls;
namespace Animal_Spa.Components
{
 public partial class STAFF_PROFILE_CARD : UserControl
 {
  public event Action? LogoutRequested;
  public STAFF_PROFILE_CARD(){InitializeComponent();}
  public void LoadProfile(long? verifiedId, string? name, string? shift = null)
  {
   bool valid = verifiedId.HasValue && verifiedId.Value > 0 && !string.IsNullOrWhiteSpace(name);
   StaffName.Text = valid ? name! : "Staff identity unverified";
   StaffCode.Text = valid ? $"STAFF #ST{verifiedId.GetValueOrDefault():000}" : "STAFF —";
   ShiftLabel.Text = "Working shift: " + (valid && !string.IsNullOrWhiteSpace(shift) ? shift : "not available");
  }
  public void LoadOfflineDemo(string? hours) { StaffName.Text = "Offline demo staff"; StaffCode.Text = "STAFF — DEMO"; ShiftLabel.Text = "Working shift: " + (hours ?? "not available"); }
  private void Logout_Click(object sender, RoutedEventArgs e) => LogoutRequested?.Invoke();
 }
}

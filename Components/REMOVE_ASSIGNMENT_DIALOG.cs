using System;
using System.Windows;
using System.Windows.Controls;
namespace Animal_Spa.Components
{
 public partial class REMOVE_ASSIGNMENT_DIALOG : UserControl
 {
  public event Action? ConfirmRequested;
  public event Action? CancelRequested;
  public REMOVE_ASSIGNMENT_DIALOG() { InitializeComponent(); }
  public void LoadContext(string primary, string secondary, bool canConfirm = false, string? reason = null)
  {
   PrimaryLabel.Text = primary; SecondaryLabel.Text = secondary;
   ConfirmButton.IsEnabled = canConfirm;
   ConfirmButton.ToolTip = canConfirm ? null : reason ?? "Operation not supported by the current offline store.";
   ToolTipService.SetShowOnDisabled(ConfirmButton, true);
  }
  private void Cancel_Click(object sender, RoutedEventArgs e) => CancelRequested?.Invoke();
  private void Confirm_Click(object sender, RoutedEventArgs e) { if (ConfirmButton.IsEnabled) ConfirmRequested?.Invoke(); }
 }
}

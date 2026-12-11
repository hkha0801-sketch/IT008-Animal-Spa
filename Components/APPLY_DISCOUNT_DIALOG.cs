using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using Animal_Spa.Models;
namespace Animal_Spa.Components;
public partial class APPLY_DISCOUNT_DIALOG : UserControl
{
    public event Action? CancelRequested;
    public event Action<decimal>? ConfirmRequested;
    private decimal _subtotal;
    public APPLY_DISCOUNT_DIALOG() { InitializeComponent(); }
    public void LoadInvoice(ApiInvoice invoice) { _subtotal=invoice.Subtotal; Subtitle.Text=$"Invoice #INV{invoice.Id:000} · Manager only"; Subtotal.Text=BillingRules.Money(_subtotal); DiscountInput.Text=invoice.DiscountAmount.ToString("0.############################", CultureInfo.InvariantCulture); Validate(); }
    private bool Validate() { if(NewTotal==null||ApplyButton==null||ErrorText==null)return false; var valid=BillingRules.TryAmount(DiscountInput.Text,out var amount)&&amount<=_subtotal; NewTotal.Text=valid?BillingRules.Money(_subtotal-amount):"—"; ErrorText.Text=valid?"":"Invalid discount amount."; ApplyButton.IsEnabled=valid; return valid; }
    private void Discount_Changed(object sender,TextChangedEventArgs e)=>Validate();
    private void Apply_Click(object sender,RoutedEventArgs e) { if(Validate()&&BillingRules.TryAmount(DiscountInput.Text,out var amount)) ConfirmRequested?.Invoke(amount); }
    private void Cancel_Click(object sender,RoutedEventArgs e)=>CancelRequested?.Invoke();
}

using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using Animal_Spa.Models;
namespace Animal_Spa.Components;
public partial class PAYMENT_DIALOG : UserControl
{
    public event Action? CancelRequested;
    public event Action<decimal,string,string?>? ConfirmRequested;
    private decimal _due;
    public PAYMENT_DIALOG() { InitializeComponent(); }
    public void LoadInvoice(ApiInvoice invoice, PaymentAttempt? pending)
    {
        _due=invoice.TotalAmount; Subtitle.Text=$"Invoice #INV{invoice.Id:000}"; TotalDue.Text=BillingRules.Money(_due);
        AmountInput.Text=(pending?.Amount ?? _due).ToString("0.############################",CultureInfo.InvariantCulture);
        Cash.IsChecked=pending?.PaymentMethod != "BANK_TRANSFER"; Transfer.IsChecked=Cash.IsChecked!=true; ReferenceInput.Text=pending?.TransactionReference ?? "";
        AmountInput.IsReadOnly=pending!=null; ReferenceInput.IsReadOnly=pending!=null; Cash.IsEnabled=Transfer.IsEnabled=pending==null;
        Notice.Text=pending==null?"Confirm only after receiving full payment.":"Retry the same payment record only. Do not collect money again.";
        ConfirmButton.Content=pending==null?"Confirm Payment":"Retry Recording";
        ErrorText.Text="";
    }
    private void Cancel_Click(object sender,RoutedEventArgs e)=>CancelRequested?.Invoke();
    private void Confirm_Click(object sender,RoutedEventArgs e)
    {
        if(!BillingRules.TryAmount(AmountInput.Text,out var amount)||amount!=_due) { ErrorText.Text="Payment amount must equal the total amount due (whole VND)."; return; }
        ErrorText.Text=""; ConfirmRequested?.Invoke(amount,Transfer.IsChecked==true?"BANK_TRANSFER":"CASH",string.IsNullOrWhiteSpace(ReferenceInput.Text)?null:ReferenceInput.Text.Trim());
    }
}

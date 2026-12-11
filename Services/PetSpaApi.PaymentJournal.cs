using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Animal_Spa.Models;
namespace Animal_Spa.Services;
public sealed partial class PetSpaApi
{
    private string PaymentAttemptPath(long invoiceId)
    {
        RequireBillingRole();
        var scope=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(_http.BaseAddress!.AbsoluteUri)));
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Animal-Spa","Billing",scope,$"{invoiceId}.json");
    }
    public PaymentAttempt? FindPaymentAttempt(long invoiceId)
    {
        var path=PaymentAttemptPath(invoiceId);
        if(!File.Exists(path))return null;
        return JsonSerializer.Deserialize<PaymentAttempt>(File.ReadAllText(path)) ?? throw new InvalidOperationException("Unreadable pending payment record. Reconcile before taking payment.");
    }
    public void SavePaymentAttempt(long invoiceId, PaymentAttempt attempt)
    {
        var path=PaymentAttemptPath(invoiceId); Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var existing=FindPaymentAttempt(invoiceId);
        if(existing!=null){if(existing!=attempt)throw new InvalidOperationException("A different payment attempt is pending.");return;}
        var temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try { File.WriteAllText(temp,JsonSerializer.Serialize(attempt)); File.Move(temp,path,false); } finally { if(File.Exists(temp))File.Delete(temp); }
    }
    public void ClearPaymentAttempt(long invoiceId)
    {
        var path=PaymentAttemptPath(invoiceId); if(File.Exists(path))File.Delete(path);
    }
}

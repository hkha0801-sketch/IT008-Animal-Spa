using Animal_Spa.Models;
using System.Text.Json;
static void Check(bool value,string label){if(!value)throw new Exception(label);}
static void Reject(Action action,string label){try{action();}catch(InvalidOperationException){return;}throw new Exception(label);}
var items=new[]{new ApiInvoiceItem(1,1,"Basic Bath",null,100000,null),new ApiInvoiceItem(2,2,"Hair Trimming",null,150000,null)};
var unpaid=new ApiInvoice(3,3,"UNPAID",250000,20000,230000,null,null,"Customer","Pet",items,Array.Empty<ApiPayment>());
BillingRules.ValidateInvoice(unpaid);
Check(BillingRules.TryAmount("230000",out var amount)&&amount==230000,"VND input");
Check(!BillingRules.TryAmount("-1",out _)&&!BillingRules.TryAmount("1.2",out _)&&!BillingRules.TryAmount("",out _),"Reject invalid amount");
Reject(()=>BillingRules.ValidateInvoice(unpaid with { DiscountAmount=250001 }),"Reject oversized discount");
Reject(()=>BillingRules.ValidateInvoice(unpaid with { TotalAmount=250000 }),"Reject inconsistent total");
Reject(()=>BillingRules.ValidateInvoice(unpaid with { Items=Array.Empty<ApiInvoiceItem>() }),"Reject missing items");
Reject(()=>BillingRules.ValidateInvoice(unpaid with { Status="PAID" }),"Reject PAID without payment");
var payment=new ApiPayment(1,230000,"CASH","SUCCESS",null,DateTimeOffset.UtcNow);
BillingRules.ValidateInvoice(unpaid with { Status="PAID", Payments=new[]{payment} });
Reject(()=>BillingRules.ValidateInvoice(unpaid with { Payments=new[]{payment} }),"Reject UNPAID with successful payment");
Reject(()=>BillingRules.ValidateInvoice(unpaid with { Status="PAID", Payments=new[]{payment with { Amount=1 }} }),"Reject wrong paid amount");
var attempt=new PaymentAttempt(230000,"CASH",null,"key-1");
Check(JsonSerializer.Deserialize<PaymentAttempt>(JsonSerializer.Serialize(attempt))==attempt,"Payment attempt round trip");
Console.WriteLine("PASS BillingRulesSmoke");

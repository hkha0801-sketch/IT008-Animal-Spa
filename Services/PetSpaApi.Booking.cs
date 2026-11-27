using System.Net.Http;
using Animal_Spa.Models;
using System.Globalization;
namespace Animal_Spa.Services;
public sealed record ApiBookingLine(long Id,long ServiceOptionId,decimal UnitPrice,string Status);
public sealed record ApiBooking(long Id,long CustomerId,long PetId,DateTimeOffset? BookingTime,string? Note,string Status,DateTimeOffset CreatedAt,DateTimeOffset UpdatedAt,ApiBookingLine[] Services,string? ContactName,string? ContactPhone,DateTimeOffset? SessionsCreatedAt);
public sealed record ApiBookingPage(ApiBooking[] Items,string? NextCursor);
public sealed partial class PetSpaApi {
 public Task<ApiBooking> CreateBookingAsync(long customerId,long petId,DateTimeOffset time,string note,long[] ids) => WriteAsync<ApiBooking>(HttpMethod.Post,"api/bookings",new {customerId,petId,bookingTime=time.UtcDateTime,note=Optional(note),serviceOptionIds=ids});
 public Task<ApiBooking> UpdateBookingAsync(long id, object changes)=>WriteAsync<ApiBooking>(HttpMethod.Put,$"api/bookings/{id}",changes);
 public Task<ApiBooking> ReplaceBookingServicesAsync(long id,long[] ids)=>WriteAsync<ApiBooking>(HttpMethod.Put,$"api/bookings/{id}/services",new {serviceOptionIds=ids});
 public Task<ApiBooking> GetBookingAsync(long id)=>GetAsync<ApiBooking>($"api/bookings/{id}");
 public Task<ApiBooking> ConfirmBookingAsync(long id)=>WriteAsync<ApiBooking>(HttpMethod.Patch,$"api/booking/{id}",new {status="confirmed"});
 public async Task CancelBookingAsync(long id){using var r=await SendAsync(HttpMethod.Delete,$"api/bookings/{id}");await Ensure(r);}
 public async Task<ApiBooking[]> GetBookingsAsync(){var rows=new List<ApiBooking>();var seen=new HashSet<string>();string? cursor=null;do {var page=await GetAsync<ApiBookingPage>("api/bookings?pageSize=50"+(cursor==null?"":"&cursor="+Uri.EscapeDataString(cursor)));rows.AddRange(page.Items);cursor=page.NextCursor;if(cursor!=null&&!seen.Add(cursor))throw new InvalidOperationException("Repeated booking cursor.");}while(!string.IsNullOrEmpty(cursor));return rows.ToArray();}
 public async Task<ReceptionistBooking> MapBookingAsync(ApiBooking b){var result=new ReceptionistBooking{Id=b.Id,CustomerId=b.CustomerId,CustomerName=b.ContactName??$"Customer #{b.CustomerId}",PetName=$"Pet #{b.PetId}",PetId=checked((int)b.PetId),ContactPhone=b.ContactPhone??"",BookingTime=b.BookingTime??throw new InvalidOperationException("Booking time missing."),Note=b.Note??"",Status=b.Status,CreatedAt=b.CreatedAt,UpdatedAt=b.UpdatedAt};
 try {var customer=await GetCustomerAsync(b.CustomerId);result.CustomerName=b.ContactName??customer.Name;var pet=customer.Pets.FirstOrDefault(p=>p.Id==b.PetId);if(pet!=null){result.PetName=pet.Name;result.PetSpecies=pet.Type;}} catch(ApiFailure e) when(e.Status==System.Net.HttpStatusCode.NotFound){}
 foreach(var line in b.Services){var row=new BookingLine{BookingDetailId=line.Id,ServiceOptionId=line.ServiceOptionId,ServiceName=$"Option #{line.ServiceOptionId}",UnitPrice=line.UnitPrice};try{var opt=await GetAsync<ApiServiceOption>($"api/service-options/{line.ServiceOptionId}");var service=await GetServiceAsync(opt.ServiceId);row.ServiceName=service.ServiceName;row.AnimalType=opt.Species;row.WeightRange=Animal_Spa.Components.CatalogVisuals.Range(opt);row.DurationMinutes=opt.DurationMinutes;row.ServiceId=opt.ServiceId;}catch(ApiFailure e) when(e.Status==System.Net.HttpStatusCode.NotFound){}result.Services.Add(row);}result.DurationMinutes=result.Services.Sum(x=>x.DurationMinutes);return result;}
}

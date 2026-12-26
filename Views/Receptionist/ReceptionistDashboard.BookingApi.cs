using System.Windows;
using System.Windows.Controls;
using Animal_Spa.Components;
using Animal_Spa.Models;
using Animal_Spa.Services;
namespace Animal_Spa.Views.Receptionist;
public partial class ReceptionistDashboard {
 private bool remoteBookingBusy;
 private async Task RemoteBookingRun(Func<Task> action){if(remoteBookingBusy)return;remoteBookingBusy=true;var w=Window.GetWindow(this);if(w!=null)w.IsEnabled=false;try{await action();}catch(Exception ex){MessageBox.Show(ex.Message,"Booking API");}finally{if(w!=null)w.IsEnabled=true;remoteBookingBusy=false;}}
 private void WireRemoteBooking(){
 Booking.UseRemoteBooking(); SelectPet.UseRemoteMode(); SelectPet.SelectionChanged += ()=>BookingServices.IsEnabled=false;
 SelectPet.CancelRequested += BackFromBookingServices;
 SelectPet.ConfirmRequested += async pet =>
 {
     var customer = _pickerCustomer;
     if (customer == null || customer.Id != CustomerList.SelectedCustomerId || pet.IsInactive) return;
     if (Booking.BookingItems.Count > 0 && _selectedPet?.Id != pet.Id &&
         !ConfirmDiscardDraft("Discard the draft and change pet?"))
     {
         SelectPet.RestoreSelection(_selectedPet!.Id);
         await RemoteBookingRun(LoadBookingServices);
         return;
     }
     if (_selectedPet?.Id != pet.Id || Booking.SelectedCustomerId != customer.Id)
     {
         Booking.ClearBooking();
         Booking.ClearSchedule();
         Booking.InitializeSchedule(customer.Phone);
     }
     Booking.SetCustomer(customer.Id, customer.Name);
     Booking.SetPet(pet);
     _selectedPet = pet;
     _selectedPetCustomerId = customer.Id;
     _bookingMode = true;
     await RemoteBookingRun(LoadBookingServices);
 };
 BookingServices.BackRequested+=BackFromBookingServices;
 BookingServices.RemoteServiceSelected += async service =>
     await RemoteBookingRun(() => AddRemoteBookingService(service));
 _catalog!.SelectForBooking = (service, options) =>
 {
     if (_editing == null || remoteEditPet == null) return false;
     SelectOption.LoadApiService(service, options, remoteEditPet);
     Category.Visibility = ServiceResults.Visibility = ServiceDetails.Visibility = Visibility.Collapsed;
     SelectOption.Visibility = Visibility.Visible;
     Navigate("services");
     return true;
 };
 SelectOption.BackRequested += () => { _editLine = null; ShowEditForm(); };
 SelectOption.ServiceChosen += item => { if (_editing != null) ApplyRemoteEditOption(item); };
 Booking.AddServiceRequested += async () =>
 {
     if (_selectedPet == null) { OpenBookingPicker(); return; }
     _bookingMode = true;
     SelectPet.RestoreSelection(_selectedPet.Id);
     await RemoteBookingRun(LoadBookingServices);
 };
 Booking.CancelRequested += CancelDraft;
 Booking.SaveRequested+=async()=>await RemoteBookingRun(async()=>{if(_selectedPet==null||_pickerCustomer==null||Booking.SelectedCustomerId!=_pickerCustomer.Id||CustomerList.SelectedCustomerId!=_pickerCustomer.Id)return;if(!Booking.TryGetSchedule(out _,out var time,out var note,out var error)){MessageBox.Show(error);return;}var ids=Booking.BookingItems.Select(x=>x.ServiceOptionId).ToArray();if(ids.Length==0||ids.Any(x=>x<=0)||ids.Distinct().Count()!=ids.Length)throw new InvalidOperationException("Select valid unique service options.");var b=await _api!.CreateBookingAsync(_pickerCustomer.Id,_selectedPet.Id,time,note,ids);var result=new ReceptionistBooking{Id=b.Id,CustomerName=b.ContactName??_pickerCustomer.Name,PetName=_selectedPet.Name,Status=b.Status};Booking.ClearBooking();Booking.ClearSchedule();_selectedPet=null;_pickerCustomer=null;_bookingMode=false;HideBookingChildren();BookingResult.LoadBooking(result);BookingResult.Visibility=Visibility.Visible;Navigate("bookings");});
 BookingResult.CloseRequested+=()=>Navigate("home");BookingResult.ViewRequested+=RemoteBookingDetail;BookingResult.CheckInRequested+=id=>RemoteBookingAction(id,"checkin");BookingList.ViewRequested+=RemoteBookingDetail;
 BookingList.ActionRequested += RemoteBookingAction;
 BookingDetail.BackRequested+=RemoteBookingList;BookingDetail.ActionRequested+=RemoteBookingAction;
 }
 private async Task AddRemoteBookingService(ApiService service)
 {
     var pet = _selectedPet;
     if (pet == null || _pickerCustomer?.Id != CustomerList.SelectedCustomerId || !_bookingMode) return;
     if (Booking.BookingItems.Any(item => item.ServiceId == service.Id))
     {
         MessageBox.Show("This service is already in the booking.");
         return;
     }

     var current = await _api!.GetServiceAsync(service.Id);
     if (current.Id != service.Id || current.Status != "ACTIVE")
         throw new InvalidOperationException("Service is no longer available.");
     var option = BookingPricing.Resolve(await _api.GetOptionsAsync(service.Id), pet);
     Booking.AddService(new BookingServiceItem
     {
         ServiceId = service.Id, ServiceOptionId = option.Id,
         ServiceName = current.ServiceName, Description = current.Description ?? "",
         Duration = $"{option.DurationMinutes} min", AnimalType = option.Species,
         Weight = CatalogVisuals.Range(option), PriceText = CatalogVisuals.Price(option),
         PriceValue = option.UnitPrice
     });
     OpenBookingDraft();
 }

 private async Task LoadBookingServices(){BookingServices.IsEnabled=false;var all=new List<ApiService>();foreach(var c in await _api!.GetCategoriesAsync())all.AddRange(await _api.GetServicesAsync(c.Id));var options=new Dictionary<long,ApiServiceOption[]>();foreach(var s in all.GroupBy(s=>s.Id).Select(g=>g.First()))options[s.Id]=(await _api.GetOptionsAsync(s.Id)).Where(o=>string.Equals(o.Species,_selectedPet!.Type,StringComparison.OrdinalIgnoreCase)).ToArray();BookingServices.SetDirectBrowse(true);BookingServices.LoadApiServiceCards("",all.GroupBy(s=>s.Id).Select(g=>g.First()).Where(s=>options[s.Id].Length>0).ToArray(),options);BookingServices.SetBookingMode();ShowBookingServices();}
 private async void RemoteBookingList() => await RemoteBookingRun(LoadRemoteBookingList);
 private async Task LoadRemoteBookingList()
 {
     var bookings = await _api!.GetBookingsAsync();
     var rows = new List<ReceptionistBooking>();
     foreach (var booking in bookings) rows.Add(await _api.MapBookingAsync(booking));
     var handedOver = bookings.Where(b => b.SessionsCreatedAt.HasValue).Select(b => b.Id).ToHashSet();
     HideBookingChildren();
     BookingList.LoadRemote(rows, handedOver);
     BookingList.Visibility = Visibility.Visible;
     Navigate("bookinglist");
 }
 private async void RemoteBookingDetail(long id)=>await RemoteBookingRun(()=>LoadRemoteBookingDetail(id));
 private async Task LoadRemoteBookingDetail(long id){var b=await _api!.GetBookingAsync(id);BookingDetail.LoadBooking(await _api.MapBookingAsync(b),b.SessionsCreatedAt.HasValue);BookingDetail.DisableRemotePendingActions(b.SessionsCreatedAt.HasValue,b.Status=="CONFIRMED");HideBookingChildren();BookingDetail.Visibility=Visibility.Visible;Navigate("bookinglist");}
 private async void RemoteBookingAction(long id,string action)=>await RemoteBookingRun(async()=>{if(action=="invoice"){await OpenInvoiceForBooking(id);return;}if(action=="assign"){await BeginRemoteHandoff(id);return;}if(action=="group"){await LoadRemoteGroup(id,true);return;}if(action=="edit"||action=="services"){await OpenRemoteEdit(id,action=="services");return;}if(action!="checkin"&&action!="cancel")return;var b=await _api!.GetBookingAsync(id);if(b.Status!="PENDING")throw new InvalidOperationException("Booking is no longer pending.");var model=await _api.MapBookingAsync(b);if(action=="checkin"){var d=new CHECK_IN_DIALOG();d.LoadBooking(model);HideBookingChildren();BookingDialogHost.Content=d;BookingDialogHost.Visibility=Visibility.Visible;d.CancelRequested+=()=>RemoteBookingDetail(id);d.ConfirmRequested+=async()=>await RemoteBookingRun(async()=>{await _api.ConfirmBookingAsync(id);await LoadRemoteBookingDetail(id);});}else{var d=new CANCEL_BOOKING_DIALOG();
     bool fromList = BookingList.IsVisible;
     d.LoadBooking(model);
     HideBookingChildren();
     BookingDialogHost.Content=d;
     BookingDialogHost.Visibility=Visibility.Visible;
     d.CancelRequested += () => {
         if (fromList) RemoteBookingList();
         else RemoteBookingDetail(id);
     };
     d.ConfirmRequested+=async()=>await RemoteBookingRun(async()=>{await _api.CancelBookingAsync(id);await LoadRemoteBookingDetail(id);});}});
}

using System.Windows;
using Animal_Spa.Components;
using Animal_Spa.Models;
namespace Animal_Spa.Views.Receptionist;
public partial class ReceptionistDashboard {
 private PetDetailItem? remoteEditPet;
 private static bool CanEditRemote(Animal_Spa.Services.ApiBooking b,bool services) => !b.SessionsCreatedAt.HasValue && (b.Status=="PENDING" || (services && b.Status=="CONFIRMED"));
 private async Task OpenRemoteEdit(long id,bool services){
  var b=await _api!.GetBookingAsync(id);
  if(!CanEditRemote(b,services))throw new InvalidOperationException("Booking can no longer be edited.");
  var model=await _api.MapBookingAsync(b);
  PetDetailItem? pet=null;
  if(services){var customer=await _api.GetCustomerAsync(b.CustomerId);pet=customer.Pets.FirstOrDefault(p=>p.Id==b.PetId && !p.IsInactive) ?? throw new InvalidOperationException("Active registered pet required.");}
  EndEdit();_editing=model;remoteEditPet=pet;_bookingMode=true;
  var form=new BOOKING();_editForm=form;form.LoadForEdit(model);form.ConfigureRemoteEdit(services);
  form.CancelRequested+=()=>{EndEdit();remoteEditPet=null;_bookingMode=false;RemoteBookingDetail(id);};
  form.AddServiceRequested+=()=>{if(services){_editLine=null;_catalog!.Open();}};
  form.EditOptionRequested+=async line=>await RemoteBookingRun(async()=>{
   if(!services||remoteEditPet==null||line.ServiceId<=0)throw new InvalidOperationException("Service information unavailable.");
   var s=await _api.GetServiceAsync(line.ServiceId);var options=await _api.GetOptionsAsync(s.Id);
   _editLine=line;SelectOption.LoadApiService(s,options,remoteEditPet,line.ServiceOptionId);
   Category.Visibility=ServiceResults.Visibility=ServiceDetails.Visibility=Visibility.Collapsed;SelectOption.Visibility=Visibility.Visible;Navigate("services");
  });
  form.SaveRequested+=async()=>await RemoteBookingRun(async()=>{
   if(_editForm!=form)return;
   var latest=await _api.GetBookingAsync(id);
   if(!CanEditRemote(latest,services)||latest.UpdatedAt!=b.UpdatedAt)throw new InvalidOperationException("Booking changed on the server. Cancel and reopen before saving.");
   if(services){var ids=form.BookingItems.Select(x=>x.ServiceOptionId).ToArray();if(ids.Length==0||ids.Any(x=>x<=0)||ids.Distinct().Count()!=ids.Length)throw new InvalidOperationException("Select valid unique service options.");if(!ids.ToHashSet().SetEquals(b.Services.Select(x=>x.ServiceOptionId)))await _api.ReplaceBookingServicesAsync(id,ids);}
   else {if(!form.TryGetSchedule(out _,out var time,out var note,out var error,true))throw new InvalidOperationException(error);var changes=new Dictionary<string,object?>();if(time.LocalDateTime.ToString("yyyy-MM-dd HH:mm")!=model.BookingTime.LocalDateTime.ToString("yyyy-MM-dd HH:mm"))changes["bookingTime"]=time.UtcDateTime;if(note!=model.Note)changes["note"]=note;if(changes.Count>0)await _api.UpdateBookingAsync(id,changes);}
   EndEdit();remoteEditPet=null;_bookingMode=false;HideBookingChildren();Navigate("home");
   try{await LoadRemoteBookingDetail(id);}catch(Exception ex){MessageBox.Show("Changes saved; reload Booking List to view the result. "+ex.Message,"Booking API");}
  });
  ShowEditForm();
 }
 private void ApplyRemoteEditOption(BookingServiceItem item){if(_editForm==null||item.ServiceOptionId<=0)return;if(_editForm.BookingItems.Any(x=>x!=_editLine&&x.ServiceOptionId==item.ServiceOptionId)){MessageBox.Show("This option is already in the booking.");return;}if(_editLine!=null){var index=_editForm.BookingItems.IndexOf(_editLine);if(index>=0 && _editLine.ServiceOptionId!=item.ServiceOptionId)_editForm.BookingItems[index]=item;}else _editForm.AddService(item);_editLine=null;ShowEditForm();}
}

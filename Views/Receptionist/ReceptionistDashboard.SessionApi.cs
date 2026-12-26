using System.Windows;
using Animal_Spa.Models;
using Animal_Spa.Services;
namespace Animal_Spa.Views.Receptionist;
public partial class ReceptionistDashboard {
 private Action? _remotePickerBack;
 private ApiBooking? _handoffBooking;
 private long? _scheduleSessionId;
 private readonly List<(ApiSessionPlan Plan,long Staff)> _handoffPlans=new();
 private (long DetailId,string Name,DateTimeOffset Start,DateTimeOffset End)[] _handoffLines=Array.Empty<(long,string,DateTimeOffset,DateTimeOffset)>();
 private void WireRemoteSessions(PetSpaApi api){
  SessionGroups.UseApi(api);
  SessionGroups.ReminderRequested += ShowGroupReminder;
  SessionGroups.ViewRequested+=id=>RemoteGroup(id,false);
  SessionGroupDetail.BackRequested+=()=>{if(_groupFromBooking)RemoteBookingDetail(_groupId);else OpenRemoteGroups();};
  SessionGroupDetail.SessionRequested+=id=>RemoteSession(id);
  SessionDetail.BackRequested+=()=>RemoteGroup(_groupId,_groupFromBooking);
  SessionDetail.DialogRequested+=ShowSessionDialog;SessionGroupDetail.DialogRequested+=ShowSessionDialog;
  RoomStaff.CancelRequested+=()=>_remotePickerBack?.Invoke();
 }
 private void ShowGroupReminder(long bookingId, ApiAssignment row)
 {
  var dialog = new Animal_Spa.Components.SEND_REMINDER_DIALOG();
  dialog.LoadContext(row.StaffName, $"Booking #BK-{bookingId:0000} · Session #S{row.ServiceSessionId:0000}", true);
  string key = Guid.NewGuid().ToString("N");
  dialog.ConfirmRequested += async () => await RemoteBookingRun(async () =>
  {
   var session = await _api!.GetSessionAsync(row.ServiceSessionId);
   if (session.Id != row.ServiceSessionId || session.Status != "WAITING" ||
       !session.AssignedStaffIds.Contains(row.StaffId) ||
       _api.KnownAssignment(session.Id, row.StaffId)?.Id != row.Id)
       throw new InvalidOperationException("Assignment changed. Go back and refresh the group.");
   await _api.SendReminderAsync(row, key);
   OpenRemoteGroups();
   MessageBox.Show("Reminder sent.");
  });
  ShowSessionDialog(dialog, back => dialog.CancelRequested += back);
 }

 private void OpenRemoteGroups(){ClearSessionDialog();_groupFromBooking=false;SessionGroupDetail.Visibility=SessionDetail.Visibility=Visibility.Collapsed;SessionGroups.Visibility=Visibility.Visible;Navigate("sessiongroups");SessionGroups.Refresh();}
 private async void RemoteGroup(long id,bool fromBooking)=>await RemoteBookingRun(()=>LoadRemoteGroup(id,fromBooking));
 private async Task LoadRemoteGroup(long id,bool fromBooking){
  var group=(await _api!.GetSessionGroupsAsync()).SingleOrDefault(x=>x.BookingId==id)??throw new InvalidOperationException("This booking is not in the current session groups.");
  var b=await _api.MapBookingAsync(await _api.GetBookingAsync(id));
  _groupId=id;_groupFromBooking=fromBooking;ClearSessionDialog();SessionGroupDetail.LoadRemoteGroup(b,group,complete=>CloseRemoteGroup(id,complete),()=>RunBilling(()=>OpenInvoiceForBooking(id)));SessionGroups.Visibility=SessionDetail.Visibility=Visibility.Collapsed;SessionGroupDetail.Visibility=Visibility.Visible;Navigate("sessiongroups");
 }
 private async void CloseRemoteGroup(long id,bool complete)=>await RemoteBookingRun(async()=>{
  var group=(await _api!.GetSessionGroupsAsync()).SingleOrDefault(x=>x.BookingId==id)??throw new InvalidOperationException("Group is no longer current.");
  if (complete)
  {
   if (!group.CanCompleteBooking) throw new InvalidOperationException("Backend no longer permits completion.");
   await _api.CompleteBookingAsync(id);
  }
  else
  {
   if (!group.CanCancelBookingNow)
   {
    OpenRemoteGroups();
    MessageBox.Show("This booking can only be cancelled after all sessions have been cancelled.");
    return;
   }
   await _api.CancelBookingAsync(id);
  }
  ClearSessionDialog();
  if(complete){try{await OpenInvoiceForBooking(id);return;}catch(Exception ex){MessageBox.Show("Booking completed. Invoice creation could not be confirmed. Use Create / View Invoice on Booking Detail to retry safely. "+ex.Message,"Billing API");}}
  try{await LoadRemoteBookingDetail(id);}catch(Exception ex){Navigate("home");MessageBox.Show("Booking status saved; reload the booking. "+ex.Message);}
 });
 private async void RemoteSession(long id)=>await RemoteBookingRun(()=>LoadRemoteSession(id));
 private async Task LoadRemoteSession(long id){
  var group=(await _api!.GetSessionGroupsAsync()).SingleOrDefault(x=>x.BookingId==_groupId)??throw new InvalidOperationException("Session group no longer current.");
  if(!group.Sessions.Any(x=>x.Id==id))throw new InvalidOperationException("Session does not belong to this booking.");
  var s=await _api.GetSessionAsync(id);if(s.Id!=id||!group.Sessions.Any(x=>x.Id==id&&x.BookingDetailId==s.BookingDetailId))throw new InvalidOperationException("Unexpected session.");
  var b=await _api.MapBookingAsync(await _api.GetBookingAsync(_groupId));ClearSessionDialog();SessionDetail.LoadRemoteSession(b,s,()=>CancelRemoteSession(id),()=>AddRemoteStaff(id),()=>EditRemoteSchedule(id),staff=>_api.KnownAssignment(id,staff),row=>AddRemoteStaff(id,row),row=>RemoveRemoteAssignment(row),(row,key)=>RemindRemoteAssignment(row,key));SessionGroupDetail.Visibility=SessionGroups.Visibility=Visibility.Collapsed;SessionDetail.Visibility=Visibility.Visible;Navigate("sessiongroups");
 }
 private async void CancelRemoteSession(long id) => await RemoteBookingRun(async () =>
 {
  var session = await _api!.GetSessionAsync(id);
  if (session.Id != id || !session.CanCancelSession)
  {
   ClearSessionDialog();
   OpenRemoteGroups();
   MessageBox.Show("Only waiting sessions that have not started can be cancelled.");
   return;
  }
  await _api.CancelSessionAsync(id);
  ClearSessionDialog();
  try { await LoadRemoteSession(id); }
  catch (Exception ex) { OpenRemoteGroups(); MessageBox.Show("Session cancelled; reload the group. " + ex.Message); }
 });
 private async void AddRemoteStaff(long id,ApiAssignment? old=null)=>await RemoteBookingRun(async()=>{
  var s=await _api!.GetSessionAsync(id);if(s.Status!="WAITING"||!s.ExpectedStartAt.HasValue||!s.ExpectedFinishAt.HasValue)throw new InvalidOperationException("Session is no longer assignable.");
  var resources=(await _api.GetAvailabilityAsync(s.ExpectedStartAt.Value,s.ExpectedFinishAt.Value,true)).Where(x=>!x.IsStaff||!s.AssignedStaffIds.Contains(x.Id)).ToArray();
  _remotePickerBack=()=>RemoteSession(id);
  RoomStaff.PrepareRemoteChoice($"Session #{id} · {s.ExpectedStartAt.Value.ToLocalTime():dd/MM HH:mm} – {s.ExpectedFinishAt.Value.ToLocalTime():HH:mm}",resources,(_,staff)=>CommitRemoteAssignment(id,staff,old),s.RoomId,s.RoomName);
  HideBookingChildren();RoomStaff.Visibility=Visibility.Visible;Navigate("bookinglist");
 });
 private async void CommitRemoteAssignment(long id,long staff,ApiAssignment? old)=>await RemoteBookingRun(async()=>{try{if(old==null)await _api!.AssignStaffAsync(id,staff);else await _api!.ReassignStaffAsync(old,staff);}catch{RoomStaff.ResumeRemoteChoice();throw;}try{await LoadRemoteSession(id);}catch(Exception ex){OpenRemoteGroups();MessageBox.Show("Assignment saved; reload the session. "+ex.Message);}});
 private async void RemoveRemoteAssignment(ApiAssignment row)=>await RemoteBookingRun(async()=>{await _api!.RevokeAssignmentAsync(row);ClearSessionDialog();try{await LoadRemoteSession(row.ServiceSessionId);}catch(Exception ex){OpenRemoteGroups();MessageBox.Show("Assignment removed; reload the group. "+ex.Message);}});
 private async void RemindRemoteAssignment(ApiAssignment row,string key)=>await RemoteBookingRun(async()=>{await _api!.SendReminderAsync(row,key);ClearSessionDialog();MessageBox.Show("Reminder sent.");try{await LoadRemoteSession(row.ServiceSessionId);}catch(Exception ex){OpenRemoteGroups();MessageBox.Show("Reload the group. "+ex.Message);}});
 private async void EditRemoteSchedule(long id)=>await RemoteBookingRun(async()=>{var s=await _api!.GetSessionAsync(id);if(s.Status!="WAITING")throw new InvalidOperationException("Session is no longer waiting.");_scheduleSessionId=id;BackToAvailability();Availability.BeginScheduleEdit(s.ExpectedStartAt,s.ExpectedFinishAt);});
 private async void ChooseRemoteSchedule(ResourceAvailabilityItem room)=>await RemoteBookingRun(async()=>{if(!_scheduleSessionId.HasValue||room.IsStaff||room.Status!="Available"||!Availability.IsRangeQuery(room)){MessageBox.Show("Check a time range and select an available room.");return;}var id=_scheduleSessionId.Value;if(MessageBox.Show($"Update session #{id} to {room.Name}, {room.Start.ToLocalTime():dd/MM/yyyy HH:mm} – {room.End.ToLocalTime():HH:mm}?","Confirm schedule",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;await _api!.UpdateSessionAsync(id,room.Id,room.Start,room.End);_scheduleSessionId=null;try{await LoadRemoteSession(id);}catch(Exception ex){OpenRemoteGroups();MessageBox.Show("Schedule saved; reload the group. "+ex.Message);}});
 private async Task BeginRemoteHandoff(long id){
  var b=await _api!.GetBookingAsync(id);if(b.Status!="CONFIRMED"||b.SessionsCreatedAt.HasValue)throw new InvalidOperationException("Booking is no longer eligible for handoff.");
  var model=await _api.MapBookingAsync(b);var lines=new List<(long,string,DateTimeOffset,DateTimeOffset)>();var start=b.BookingTime??throw new InvalidOperationException("Missing booking time.");
  foreach(var detail in b.Services.Where(x=>x.Status=="ASSIGNED").OrderBy(x=>x.Id)){var line=model.Services.Single(x=>x.BookingDetailId==detail.Id);if(line.DurationMinutes<=0)throw new InvalidOperationException("Missing duration for service line "+detail.Id);var end=start.AddMinutes(line.DurationMinutes);lines.Add((detail.Id,line.ServiceName,start,end));start=end;}
  if(lines.Count==0)throw new InvalidOperationException("No effective service lines.");
  var schedule=string.Join("\n",lines.Select(x=>$"{x.Item2}: {x.Item3.ToLocalTime():dd/MM HH:mm} – {x.Item4.ToLocalTime():dd/MM HH:mm}"));
  if(MessageBox.Show("Use consecutive service slots from the booking time?\n"+schedule,"Confirm handoff schedule",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
  bool fromList = BookingList.IsVisible;
  _remotePickerBack = () => {
      _handoffBooking = null;
      _handoffPlans.Clear();
      if (fromList) RemoteBookingList();
      else RemoteBookingDetail(b.Id);
  };
  _handoffBooking=b;_handoffLines=lines.ToArray();_handoffPlans.Clear();await ShowRemoteHandoffLine();
 }
 private async Task ShowRemoteHandoffLine(){
  var b=_handoffBooking??throw new InvalidOperationException("No handoff in progress.");var line=_handoffLines[_handoffPlans.Count];
  var resources=await _api!.GetAvailabilityAsync(line.Start,line.End,true);

  RoomStaff.PrepareRemoteChoice($"Booking #{b.Id} · {_handoffPlans.Count+1}/{_handoffLines.Length} · {line.Name} · {line.Start.ToLocalTime():dd/MM HH:mm} – {line.End.ToLocalTime():HH:mm}",resources,(room,staff)=>ChooseRemoteHandoffLine(room,staff));HideBookingChildren();RoomStaff.Visibility=Visibility.Visible;Navigate("bookinglist");
 }
 private async void ChooseRemoteHandoffLine(long room,long staff)=>await RemoteBookingRun(async()=>{
  var b=_handoffBooking??throw new InvalidOperationException("No handoff in progress.");var line=_handoffLines[_handoffPlans.Count];_handoffPlans.Add((new ApiSessionPlan(line.DetailId,room,line.Start.UtcDateTime,line.End.UtcDateTime),staff));
  if(_handoffPlans.Count<_handoffLines.Length){try{await ShowRemoteHandoffLine();}catch{_handoffPlans.RemoveAt(_handoffPlans.Count-1);RoomStaff.ResumeRemoteChoice();throw;}return;}
  if(MessageBox.Show("Create all service sessions and assign selected staff?","Confirm handoff",MessageBoxButton.YesNo)!=MessageBoxResult.Yes){_handoffPlans.RemoveAt(_handoffPlans.Count-1);RoomStaff.ResumeRemoteChoice();return;}
  ApiCreatedSessionGroup created;try{var latest=await _api!.GetBookingAsync(b.Id);if(latest.Status!="CONFIRMED"||latest.SessionsCreatedAt.HasValue||latest.UpdatedAt!=b.UpdatedAt)throw new InvalidOperationException("Booking changed. Reopen before handoff.");created=await _api.CreateSessionGroupAsync(b.Id,_handoffPlans.Select(x=>x.Plan).ToArray());}catch{_handoffPlans.RemoveAt(_handoffPlans.Count-1);RoomStaff.ResumeRemoteChoice();throw;}
  var errors=new List<string>();foreach(var plan in _handoffPlans){var session=created.Sessions.SingleOrDefault(x=>x.BookingDetailId==plan.Plan.BookingDetailId);if(created.BookingId!=b.Id||session==null||session.RoomId!=plan.Plan.RoomId||session.ExpectedStartAt?.UtcDateTime!=plan.Plan.ExpectedStartAt||session.ExpectedFinishAt?.UtcDateTime!=plan.Plan.ExpectedFinishAt){errors.Add($"Line #{plan.Plan.BookingDetailId}: unexpected session plan; assignment skipped.");continue;}try{await _api!.AssignStaffAsync(session.Id,plan.Staff);}catch(Exception ex){errors.Add($"Session #{session.Id}: {ex.Message}");}}
  _handoffBooking=null;_handoffPlans.Clear();MessageBox.Show(errors.Count==0?"Session group and staff assignments saved.":"Session group saved. Some assignments failed; open the group to retry Add Staff.\n"+string.Join("\n",errors));try{await LoadRemoteGroup(b.Id,true);}catch(Exception ex){OpenRemoteGroups();MessageBox.Show("Handoff saved; reload the group. "+ex.Message);}
 });
}

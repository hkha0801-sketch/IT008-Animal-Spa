using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Animal_Spa.Models;
using Animal_Spa.Services;
using static Animal_Spa.Components.SessionPresentation;
namespace Animal_Spa.Components
{
 public partial class SESSION_DETAIL : UserControl
 {
  public event Action? BackRequested;
  public event Action<long>? StaffSessionChanged;
  public event Action<UserControl, Action<Action>>? DialogRequested;
  private void OpenDialog(UserControl dialog, Action<Action> onBack) { if(DialogRequested != null) DialogRequested(dialog,onBack); else SessionDialogPreview.Open(this,dialog,onBack); }
  public SESSION_DETAIL(){InitializeComponent();}
  // Staff mode is a presentation mode, not authentication. Caller must supply verified staff ID.
  public void LoadSession(long id,long? staffId=null){
   Body.Children.Clear();Actions.Children.Clear();Hint.Text="";Subtitle.Text="";
   var store=BookingWorkflowStore.Current;var s=store.GetSessions().Single(x=>x.Id==id);var b=store.GetBooking(s.BookingId);bool staffMode=staffId.HasValue;
   if(staffMode&&(staffId!.Value<=0||s.StaffId!=staffId.Value||State(s)=="CANCELLED")){Hint.Text="Session no longer available to this staff member.";return;}
   var status=State(s);bool assigned=s.StaffId>0&&status!="CANCELLED";var room=store.GetRooms().FirstOrDefault(x=>x.Id==s.RoomId)?.Name;var staff=store.GetStaffMembers().FirstOrDefault(x=>x.Id==s.StaffId)?.Name;
   Subtitle.Text=$"Session #S{s.Id:0000} · Booking #{b.BookingCode}";
   var top=Card(Body,blue:true);var head=new DockPanel();Mascot(head,b.PetSpecies);var summary=new StackPanel();Heading(summary,Service(b),status);summary.Children.Add(Text(Pet(b)));head.Children.Add(summary);top.Children.Add(head);
   var info=Card(Body,staffMode?"SERVICE INFORMATION":"SESSION INFORMATION");var fields=new UniformGrid{Columns=staffMode?2:3};Field(fields,staffMode?"Assigned Room":"Room",room);if(staffMode)Field(fields,"Assigned Staff",staff);Field(fields,"Scheduled Start",s.StartTime.LocalDateTime.ToString("HH:mm"));Field(fields,"Scheduled End",s.EndTime.LocalDateTime.ToString("HH:mm"));info.Children.Add(fields);
   // Legacy store does not persist pet care notes or actual session timestamps.
   string note="Not recorded in current session data";
   if(!staffMode){Field(info,"Special Note",note);var controls=new WrapPanel();info.Children.Add(controls);Button(controls,"Edit Special Note",false);if(status=="WAITING")Button(controls,"Edit Room & Time",false);
    var assignment=Card(Body,"STAFF ASSIGNMENT");Field(assignment,assigned?staff??"Unknown staff":"No active assignment",assigned?"Assigned staff":"Assign an available staff member");if(status=="WAITING"){var buttons=new WrapPanel();assignment.Children.Add(buttons);Button(buttons,"Add Staff",false);if(assigned){Button(buttons,"Change Staff",false);Button(buttons,"Remove Staff",true,()=>{var d=new REMOVE_ASSIGNMENT_DIALOG();d.LoadContext(staff??"Unknown staff",$"Session #S{s.Id:0000} — {Service(b)}");OpenDialog(d,back=>d.CancelRequested+=back);},red:true);}}
   }else{var notes=Card(Body,"SPECIAL NOTE",true);notes.Children.Add(Text(note));}
   var stateCard=Card(Body,"SESSION STATUS");stateCard.Children.Add(Text(status switch {"WAITING"=>"Scheduled: "+Time(s),"IN_PROGRESS"=>"Actual start: "+Actual(s.ActualStart),"COMPLETED"=>"Actual start: "+Actual(s.ActualStart)+" • Actual end: "+Actual(s.ActualEnd),"CANCELLED"=>"Session cancelled; historical record retained.",_=>"Unknown status"}));
   if(staffId is long currentStaffId){
    bool canConfirm=store.GetStaffMembers().Any(x=>x.Id==currentStaffId&&x.IsActive)&&b.Status==BookingStatuses.Confirmed;
    void Advance(){try{store.AdvanceStaffSession(id,currentStaffId,status);StaffSessionChanged?.Invoke(id);}catch(Exception ex){MessageBox.Show(ex.Message,"Session",MessageBoxButton.OK,MessageBoxImage.Warning);}}
    if(status=="WAITING")Button(Actions,"Start Session",true,()=>{var d=new START_SESSION_DIALOG();d.LoadContext($"Session #S{s.Id:0000} — {Service(b)}",$"{b.PetName} / {room ?? "Unknown room"}",canConfirm);d.ConfirmRequested+=Advance;OpenDialog(d,back=>d.CancelRequested+=back);});
    if(status=="IN_PROGRESS")Button(Actions,"Complete Session",true,()=>{var d=new COMPLETE_SESSION_DIALOG();d.LoadContext($"Session #S{s.Id:0000} — {Service(b)}",$"{b.PetName} / {room ?? "Unknown room"}",canConfirm);d.ConfirmRequested+=Advance;OpenDialog(d,back=>d.CancelRequested+=back);},green:true);
    Hint.Text=status is "WAITING" or "IN_PROGRESS"?"Offline session actions record local time; server validation is pending.":"Read-only record.";
   }
   else{if(status=="WAITING" && s.ActualStart == null && s.ActualEnd == null)Button(Actions,"Cancel Session",true,()=>{var d=new CANCEL_SESSION_DIALOG();d.LoadContext($"Session #S{s.Id:0000} — {Service(b)}",$"{b.PetName} / Booking #{b.BookingCode}");OpenDialog(d,back=>d.CancelRequested+=back);},red:true);if(assigned&&(status is "WAITING" or "IN_PROGRESS"))ReminderButton(Actions,"Send Reminder",true,()=>{var d=new SEND_REMINDER_DIALOG();d.LoadContext(staff??"Unknown staff",$"Session #S{s.Id:0000} — {Service(b)}");OpenDialog(d,back=>d.CancelRequested+=back);});Hint.Text="Offline preview: session changes and assignment notifications are not implemented yet.";}
  }
  public void LoadRemoteSession(ReceptionistBooking b,ApiServiceSession s,Action cancel,Action addStaff,Action editSchedule,Func<long,ApiAssignment?> known,Action<ApiAssignment> change,Action<ApiAssignment> remove,Action<ApiAssignment,string> remind){
   Body.Children.Clear();Actions.Children.Clear();Subtitle.Text=$"Session #S{s.Id:0000} · Booking #{b.BookingCode}";
   var name=b.Services.FirstOrDefault(x=>x.BookingDetailId==s.BookingDetailId)?.ServiceName??$"Service line #{s.BookingDetailId}";
   var top=Card(Body,blue:true);var head=new DockPanel();Mascot(head,b.PetSpecies);var summary=new StackPanel();Heading(summary,name,s.Status);summary.Children.Add(Text(Pet(b)));head.Children.Add(summary);top.Children.Add(head);
   var info=Card(Body,"SESSION INFORMATION");var fields=new UniformGrid{Columns=3};Field(fields,"Room",s.RoomName);Field(fields,"Scheduled Start",Actual(s.ExpectedStartAt));Field(fields,"Scheduled End",Actual(s.ExpectedFinishAt));info.Children.Add(fields);Field(info,"Special Note","—");var controls=new WrapPanel();info.Children.Add(controls);Button(controls,"Edit Special Note",false,reason:"No session note API.");if(s.Status=="WAITING")Button(controls,"Edit Room & Time",true,editSchedule);
   var assignment=Card(Body,"STAFF ASSIGNMENT");foreach(var id in s.AssignedStaffIds){var row=known(id);Field(assignment,row?.StaffName??$"Staff #{id}","Assigned staff");if(s.Status=="WAITING"){var buttons=new WrapPanel();assignment.Children.Add(buttons);Button(buttons,"Change Staff",row!=null,()=>change(row!),reason:"Assignment ID not returned by Backend.");Button(buttons,"Remove Staff",row!=null,()=>{var d=new REMOVE_ASSIGNMENT_DIALOG();d.LoadContext(row!.StaffName,$"Session #S{s.Id:0000} — {name}",true);d.ConfirmRequested+=()=>remove(row);OpenDialog(d,back=>d.CancelRequested+=back);},red:true,reason:"Assignment ID not returned by Backend.");ReminderButton(buttons,"Send Reminder",row!=null,()=>{var d=new SEND_REMINDER_DIALOG();d.LoadContext(row!.StaffName,$"Session #S{s.Id:0000} — {name}",true);var key=Guid.NewGuid().ToString("N");d.ConfirmRequested+=()=>remind(row,key);OpenDialog(d,back=>d.CancelRequested+=back);},reason:"Assignment ID not returned by Backend.");}}
   if(s.AssignedStaffIds.Length==0)Field(assignment,"No active assignment","Assign an available staff member");if(s.Status=="WAITING")Button(assignment,"Add Staff",s.ExpectedStartAt.HasValue&&s.ExpectedFinishAt.HasValue,addStaff);
   var stateCard=Card(Body,"SESSION STATUS");stateCard.Children.Add(Text($"{s.Status} · Actual start: {Actual(s.StartedAt)} · Actual end: {Actual(s.FinishedAt)}"));
   if(s.CanCancelSession)Button(Actions,"Cancel Session",true,()=>{var d=new CANCEL_SESSION_DIALOG();d.LoadContext($"Session #S{s.Id:0000} — {name}",$"{b.PetName} / Booking #{b.BookingCode}",true);d.ConfirmRequested+=cancel;OpenDialog(d,back=>d.CancelRequested+=back);},red:true);
   Hint.Text="Server data. Unavailable actions are disabled.";
  }
  public void LoadRemoteStaffSession(ApiServiceSession s,string staffName,Action<bool> advance){
   Body.Children.Clear();Actions.Children.Clear();Subtitle.Text=$"Session #S{s.Id:0000}";
   var top=Card(Body,blue:true);var head=new DockPanel();Mascot(head,"Other");var summary=new StackPanel();Heading(summary,$"Service line #{s.BookingDetailId}",s.Status);summary.Children.Add(Text("Pet: —"));head.Children.Add(summary);top.Children.Add(head);
   var info=Card(Body,"SERVICE INFORMATION");var fields=new UniformGrid{Columns=2};Field(fields,"Assigned Room",s.RoomName);Field(fields,"Assigned Staff",staffName);Field(fields,"Scheduled Start",Actual(s.ExpectedStartAt));Field(fields,"Scheduled End",Actual(s.ExpectedFinishAt));info.Children.Add(fields);Card(Body,"SPECIAL NOTE",true).Children.Add(Text("—"));
   Card(Body,"SESSION STATUS").Children.Add(Text($"{s.Status} · Actual start: {Actual(s.StartedAt)} · Actual end: {Actual(s.FinishedAt)}"));
   if(s.Status=="WAITING")Button(Actions,"Start Session",true,()=>{var d=new START_SESSION_DIALOG();d.LoadContext($"Session #S{s.Id:0000}",s.RoomName,true);d.ConfirmRequested+=()=>advance(true);OpenDialog(d,back=>d.CancelRequested+=back);});
   if(s.Status=="IN_PROGRESS")Button(Actions,"Complete Session",true,()=>{var d=new COMPLETE_SESSION_DIALOG();d.LoadContext($"Session #S{s.Id:0000}",s.RoomName,true);d.ConfirmRequested+=()=>advance(false);OpenDialog(d,back=>d.CancelRequested+=back);},green:true);
   Hint.Text="Server data. Actual times are recorded by Backend.";
  }
  private static string Actual(DateTimeOffset? time)=>time?.ToLocalTime().ToString("dd/MM/yyyy HH:mm:ss")??"not recorded";
  private void Back_Click(object sender,RoutedEventArgs e)=>BackRequested?.Invoke();
 }
}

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
    var assignment=Card(Body,"STAFF ASSIGNMENT");Field(assignment,assigned?staff??"Unknown staff":"No active assignment",assigned?"Assigned staff":"Assign an available staff member");if(status=="WAITING"){var buttons=new WrapPanel();assignment.Children.Add(buttons);Button(buttons,"Add Staff",false);if(assigned){Button(buttons,"Change Staff",false);Button(buttons,"Remove Staff",true,()=>{var d=new REMOVE_ASSIGNMENT_DIALOG();d.LoadContext(staff??"Unknown staff",$"Session #S{s.Id:0000} — {Service(b)}");SessionDialogPreview.Open(this,d,back=>d.CancelRequested+=back);},red:true);}}
   }else{var notes=Card(Body,"SPECIAL NOTE",true);notes.Children.Add(Text(note));}
   var stateCard=Card(Body,"SESSION STATUS");stateCard.Children.Add(Text(status switch {"WAITING"=>"Scheduled: "+Time(s),"IN_PROGRESS"=>"Actual start: not recorded","COMPLETED"=>"Actual start / end: not recorded","CANCELLED"=>"Session cancelled; historical record retained.",_=>"Unknown status"}));
   if(staffMode){if(status=="WAITING")Button(Actions,"Start Session",true,()=>{var d=new START_SESSION_DIALOG();d.LoadContext($"Session #S{s.Id:0000} — {Service(b)}",$"{b.PetName} / {room ?? "Unknown room"}",reason:"Requires verified active assignment and server validation.");SessionDialogPreview.Open(this,d,back=>d.CancelRequested+=back);});if(status=="IN_PROGRESS")Button(Actions,"Complete Session",true,()=>{var d=new COMPLETE_SESSION_DIALOG();d.LoadContext($"Session #S{s.Id:0000} — {Service(b)}",$"{b.PetName} / {room ?? "Unknown room"}",reason:"Requires server validation.");SessionDialogPreview.Open(this,d,back=>d.CancelRequested+=back);},green:true);Hint.Text=status is "WAITING" or "IN_PROGRESS"?"Service actions require authenticated staff and server validation.":"Read-only record.";}
   else{if(status=="WAITING")Button(Actions,"Cancel Session",true,()=>{var d=new CANCEL_SESSION_DIALOG();d.LoadContext($"Session #S{s.Id:0000} — {Service(b)}",$"{b.PetName} / Booking #{b.BookingCode}");SessionDialogPreview.Open(this,d,back=>d.CancelRequested+=back);},red:true);if(assigned&&(status is "WAITING" or "IN_PROGRESS"))Button(Actions,"Send Reminder",true,()=>{var d=new SEND_REMINDER_DIALOG();d.LoadContext(staff??"Unknown staff",$"Session #S{s.Id:0000} — {Service(b)}");SessionDialogPreview.Open(this,d,back=>d.CancelRequested+=back);});Hint.Text="Offline preview: session changes and assignment notifications are not implemented yet.";}
  }
  private void Back_Click(object sender,RoutedEventArgs e)=>BackRequested?.Invoke();
 }
}

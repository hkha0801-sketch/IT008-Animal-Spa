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
 public partial class SESSION_GROUP_DETAIL : UserControl
 {
  public event Action? BackRequested;
  public event Action<UserControl, Action<Action>>? DialogRequested;
  private void OpenDialog(UserControl dialog, Action<Action> onBack) { if(DialogRequested != null) DialogRequested(dialog,onBack); else SessionDialogPreview.Open(this,dialog,onBack); }
  public event Action<long>? SessionRequested;
  public SESSION_GROUP_DETAIL(){InitializeComponent();}
  public void LoadGroup(long id){
   var store=BookingWorkflowStore.Current;var b=store.GetBooking(id);var sessions=store.GetSessions().Where(s=>s.BookingId==id).OrderBy(s=>s.StartTime).ThenBy(s=>s.Id).ToList();var rooms=store.GetRooms();var staff=store.GetStaffMembers();
   Body.Children.Clear();Actions.Children.Clear();Subtitle.Text="Booking #"+b.BookingCode;
   var top=Card(Body,blue:true);Heading(top,"#"+b.BookingCode+" — "+b.CustomerName,b.Status);top.Children.Add(Text(Pet(b)));top.Children.Add(Text(sessions.Count==0?"NO SESSIONS":sessions.All(s=>State(s)=="CANCELLED")?"ALL CANCELLED":sessions.All(Ended)?(b.Status=="CONFIRMED"?"READY TO CLOSE":"CLOSED"):"ACTIVE",14,true));int done=sessions.Count(Ended);top.Children.Add(Text($"Finished: {done}/{sessions.Count} sessions",14,true));
   var bar=new Grid{Height=10,Margin=new Thickness(0,8,0,2)};foreach(var g in sessions.GroupBy(State)){int col=bar.ColumnDefinitions.Count;bar.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(g.Count(),GridUnitType.Star)});var piece=new Border{Background=Color(g.Key)};Grid.SetColumn(piece,col);bar.Children.Add(piece);}top.Children.Add(bar);
   foreach(var s in sessions){var state=State(s);var card=Card(Body);Heading(card,Service(b),state);card.Children.Add(Text($"Session #S{s.Id:0000}",12));var fields=new UniformGrid{Columns=2};Field(fields,"Room",rooms.FirstOrDefault(r=>r.Id==s.RoomId)?.Name);Field(fields,"Assigned Staff",state=="CANCELLED"?"No active assignment":staff.FirstOrDefault(a=>a.Id==s.StaffId)?.Name??"No active assignment");card.Children.Add(fields);var foot=new DockPanel();var buttons=new StackPanel{Orientation=Orientation.Horizontal};DockPanel.SetDock(buttons,Dock.Right);foot.Children.Add(buttons);Button(buttons,"View Session",true,()=>SessionRequested?.Invoke(s.Id));foot.Children.Add(Text(Time(s),12));card.Children.Add(foot);}
   bool ended=sessions.Count>0&&done==sessions.Count;bool cancelled=ended&&sessions.All(s=>State(s)=="CANCELLED");
   Hint.Text=sessions.Count==0?"No sessions handed over.":!ended?"All sessions must end before closing the booking.":cancelled?"All recorded sessions cancelled. Target: CANCELLED.":"All recorded sessions ended. At least one completed.";
   if(b.Status=="CONFIRMED"){
    if(cancelled) Button(Actions,"Cancel Booking",true,()=>{var d=new CANCEL_BOOKING_DIALOG();d.LoadBooking(b);d.SetGroupPreview();OpenDialog(d,back=>d.CancelRequested+=back);},red:true);
    else Button(Actions,"Complete Booking",ended&&sessions.Any(s=>State(s)=="COMPLETED"),()=>{var d=new COMPLETE_BOOKING_DIALOG();d.LoadContext($"Booking #{b.BookingCode} — {b.PetName}","All recorded sessions ended; at least one completed.");OpenDialog(d,back=>d.CancelRequested+=back);},reason:"All sessions must end before closing the booking.");
    if(ended)Hint.Text+=" Closure requires service-line handover validation (not yet available).";
   }
  }
  public void LoadRemoteGroup(ReceptionistBooking b,ApiSessionGroup group,Action<bool> close,Action? createInvoice=null){
   Body.Children.Clear();Actions.Children.Clear();Subtitle.Text="Booking #"+b.BookingCode;
   var top=Card(Body,blue:true);Heading(top,"#"+b.BookingCode+" — "+b.CustomerName,group.BookingStatus);top.Children.Add(Text(Pet(b)));top.Children.Add(Text($"Finished: {group.Completed+group.Cancelled}/{group.Sessions.Length} sessions",14,true));
   var bar=new Grid{Height=10,Margin=new Thickness(0,8,0,2)};foreach(var g in group.Sessions.GroupBy(x=>x.Status)){int col=bar.ColumnDefinitions.Count;bar.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(g.Count(),GridUnitType.Star)});var piece=new Border{Background=Color(g.Key)};Grid.SetColumn(piece,col);bar.Children.Add(piece);}top.Children.Add(bar);
   foreach(var s in group.Sessions.OrderBy(x=>x.ExpectedStartAt).ThenBy(x=>x.Id)){var card=Card(Body);Heading(card,b.Services.FirstOrDefault(x=>x.BookingDetailId==s.BookingDetailId)?.ServiceName??$"Service line #{s.BookingDetailId}",s.Status);card.Children.Add(Text($"Session #S{s.Id:0000}",12));var fields=new UniformGrid{Columns=2};Field(fields,"Room",s.RoomName);Field(fields,"Assigned Staff",s.AssignedStaffIds.Length==0?"No active assignment":string.Join(", ",s.AssignedStaffIds.Select(x=>$"#{x}")));card.Children.Add(fields);var foot=new DockPanel();var buttons=new StackPanel{Orientation=Orientation.Horizontal};DockPanel.SetDock(buttons,Dock.Right);foot.Children.Add(buttons);Button(buttons,"View Session",true,()=>SessionRequested?.Invoke(s.Id));foot.Children.Add(Text($"{s.ExpectedStartAt?.ToLocalTime():dd/MM HH:mm} – {s.ExpectedFinishAt?.ToLocalTime():dd/MM HH:mm}",12));card.Children.Add(foot);}
   Hint.Text=group.CanCompleteBooking?"All sessions ended; booking can be completed.":group.CanCancelBookingNow?"All sessions cancelled; booking can be cancelled.":"Closure depends on server validation.";
   if(group.BookingStatus=="COMPLETED" && group.CanCreateInvoice && createInvoice!=null){Hint.Text="Booking completed; create or view its invoice.";Button(Actions,"Create / View Invoice",true,createInvoice);}
   if(group.BookingStatus=="CONFIRMED"){
    if(group.CanCancelBookingNow)Button(Actions,"Cancel Booking",true,()=>{var d=new CANCEL_BOOKING_DIALOG();d.LoadBooking(b);d.EnableRemoteGroupCancel();d.ConfirmRequested+=()=>close(false);OpenDialog(d,back=>d.CancelRequested+=back);},red:true);
    else Button(Actions,"Complete Booking",group.CanCompleteBooking,()=>{var d=new COMPLETE_BOOKING_DIALOG();d.LoadContext($"Booking #{b.BookingCode} — {b.PetName}","All sessions ended; at least one completed.",true);d.ConfirmRequested+=()=>close(true);OpenDialog(d,back=>d.CancelRequested+=back);},reason:"Backend has not authorized closure.");
   }
  }
  private void Back_Click(object sender,RoutedEventArgs e)=>BackRequested?.Invoke();
 }
}

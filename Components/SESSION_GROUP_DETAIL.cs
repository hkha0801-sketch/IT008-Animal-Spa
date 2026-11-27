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
  private void Back_Click(object sender,RoutedEventArgs e)=>BackRequested?.Invoke();
 }
}

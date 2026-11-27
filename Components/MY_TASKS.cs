using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Animal_Spa.Services;
using static Animal_Spa.Components.SessionPresentation;
namespace Animal_Spa.Components
{
 public partial class MY_TASKS : UserControl
 {
  private long? _staffId;
  private string _filter="ALL";
  public event Action<long>? SessionRequested;
  public event Action? RefreshRequested;
  private ApiMyTask[]? _remote;
  private string? _remoteNotice;
  public void LoadRemote(ApiMyTask[] rows,string? notice=null){_remote=rows;_remoteNotice=notice;Render();}
  private void RenderRemote(){
   if(_remoteNotice!=null){Card(TaskCards).Children.Add(Text(_remoteNotice,16,true));CountText.Text="—";return;}
   var q=SearchBox.Text.Trim();var rows=_remote!.Where(x=>(_filter=="ALL"||x.Status==_filter)&&$"#S{x.ServiceSessionId:0000} Service line #{x.BookingDetailId} {x.RoomName}".Contains(q,StringComparison.OrdinalIgnoreCase)).OrderBy(x=>x.ExpectedStartAt).ToArray();
   foreach(var s in rows){var card=Card(TaskCards);var row=new DockPanel();Mascot(row,"Other");var info=new StackPanel();Heading(info,$"Service line #{s.BookingDetailId}",s.Status);info.Children.Add(Text($"#S{s.ServiceSessionId:0000} · —"));info.Children.Add(Text($"{s.RoomName} · {s.ExpectedStartAt?.ToLocalTime():dd/MM HH:mm} – {s.ExpectedFinishAt?.ToLocalTime():HH:mm}"));row.Children.Add(info);card.Children.Add(row);var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,12,0,0)};card.Children.Add(actions);Button(actions,"View Detail",true,()=>SessionRequested?.Invoke(s.ServiceSessionId));}
   if(rows.Length==0)Card(TaskCards).Children.Add(Text("No assigned sessions found.",16,true));CountText.Text=$"Showing {rows.Length} assigned sessions";
  }
  public MY_TASKS(){InitializeComponent();Render();}
  // Identity must come from a trusted authentication context; never infer from username or seed data.
  public void LoadStaff(long? verifiedStaffId){_staffId=verifiedStaffId;Render();}
  private void Search_Changed(object sender,TextChangedEventArgs e){if(TaskCards!=null)Render();}
  private void Filter_Click(object sender,RoutedEventArgs e){if(sender is Button b && b.Tag is string tag){_filter=tag;Render();}}
  private void Refresh_Click(object sender,RoutedEventArgs e){if(_remote!=null)RefreshRequested?.Invoke();else Render();}
  private void Render(){
   if(TaskCards==null||Filters==null||CountText==null)return;
   TaskCards.Children.Clear();
   foreach(Button b in Filters.Children){bool active=(string)b.Tag==_filter;b.Background=Paint(active?"#449BE0":"#EEF5FA");b.Foreground=active?Brushes.White:Paint("#142735");}
   if(_remote!=null){RenderRemote();return;}
   var store=BookingWorkflowStore.Current;
   if(!_staffId.HasValue||_staffId.Value<=0||!store.GetStaffMembers().Any(x=>x.Id==_staffId.Value&&x.IsActive)){
    Card(TaskCards).Children.Add(Text("Staff identity not verified. Assigned sessions are unavailable.",16,true));CountText.Text="Showing 0 assigned sessions";return;
   }
   string query=SearchBox.Text.Trim();int count=0;
   var rooms=store.GetRooms();
   // Legacy store has no assignment history. Cancelled sessions cannot be authorized for staff.
   foreach(var s in store.GetSessions().Where(x=>x.StaffId==_staffId.Value&&State(x)!="CANCELLED").OrderBy(x=>x.StartTime).ThenBy(x=>x.Id)){
    string state=State(s);if(_filter!="ALL"&&_filter!=state)continue;
    var booking=store.GetBooking(s.BookingId);string service=Service(booking);string code=$"#S{s.Id:0000}";
    if(!($"{service} {booking.PetName} {code}".Contains(query,StringComparison.OrdinalIgnoreCase)))continue;
    count++;var card=Card(TaskCards);var row=new DockPanel();Mascot(row,booking.PetSpecies);var info=new StackPanel();Heading(info,service,state);info.Children.Add(Text($"{code} · {booking.PetName}"));info.Children.Add(Text($"{rooms.FirstOrDefault(x=>x.Id==s.RoomId)?.Name??"Unknown room"}  •  {Time(s)}",14,false,Paint("#526D80")));row.Children.Add(info);card.Children.Add(row);
    var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,12,0,0)};card.Children.Add(actions);Button(actions,"View Detail",true,()=>Request(s.Id));
   }
   if(count==0)Card(TaskCards).Children.Add(Text(_filter=="CANCELLED"?"Cancelled assignment history is not available in the offline model.":"No assigned sessions found.",16,true));
   CountText.Text=$"Showing {count} assigned sessions";
  }
  private void Request(long id){var s=BookingWorkflowStore.Current.GetSessions().FirstOrDefault(x=>x.Id==id);if(_staffId.HasValue&&_staffId.Value>0&&s!=null&&s.StaffId==_staffId.Value&&State(s)!="CANCELLED")SessionRequested?.Invoke(id);else Render();}
 }
}

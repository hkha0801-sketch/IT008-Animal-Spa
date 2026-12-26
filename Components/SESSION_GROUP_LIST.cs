using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Animal_Spa.Services;
namespace Animal_Spa.Components
{
 public partial class SESSION_GROUP_LIST : UserControl
 {
  public event Action<long>? ViewRequested;
  public event Action<long, ApiAssignment>? ReminderRequested;

  private DockPanel GroupFooter(long bookingId, ApiSessionGroup? group = null)
  {
   var foot = new DockPanel();
   var view = new Button { Content = "View Group", Height = 32, Padding = new Thickness(14, 0, 14, 0) };
   view.Click += (_, _) => ViewRequested?.Invoke(bookingId);
   DockPanel.SetDock(view, Dock.Right);
   foot.Children.Add(view);

   var recipients = new List<ApiAssignment>();
   if (group != null && _api != null)
   {
    foreach (var session in group.Sessions.Where(s => s.Status == "WAITING"))
     foreach (var staff in session.AssignedStaffIds.Distinct())
      if (_api.KnownAssignment(session.Id, staff) is { } row) recipients.Add(row);
   }
   string reason = group == null ? "Sign in to send reminders." :
       group.Waiting == 0 ? "No waiting sessions." : "No active assignment ID available for a waiting session.";
   var bell = SessionPresentation.ReminderButton(foot, "Send Reminder", recipients.Count > 0, reason: reason);
   DockPanel.SetDock(bell, Dock.Right);
   bell.Click += (_, _) =>
   {
    if (recipients.Count == 1) { ReminderRequested?.Invoke(bookingId, recipients[0]); return; }
    var menu = new ContextMenu { PlacementTarget = bell, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
    foreach (var row in recipients)
    {
     var item = new MenuItem { Header = $"{row.StaffName} · Session #S{row.ServiceSessionId:0000}" };
     item.Click += (_, _) => ReminderRequested?.Invoke(bookingId, row);
     menu.Items.Add(item);
    }
    menu.IsOpen = true;
   };
   return foot;
  }
  private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(15) };
  private string _filter = "all";
  private int _limit = 4;
  private bool _ready;
  private PetSpaApi? _api;
  private bool _loading;
  public void UseApi(PetSpaApi api)=>_api=api;
  public SESSION_GROUP_LIST() {
   InitializeComponent(); _ready=true;
   _timer.Tick += (_,_) => Refresh();
   Loaded += (_,_) => UpdateTimer(); Unloaded += (_,_) => _timer.Stop();
   IsVisibleChanged += (_,_) => UpdateTimer();
  }
  private void UpdateTimer() { if(IsLoaded && IsVisible) { Refresh(); _timer.Start(); } else _timer.Stop(); }
  private void Refresh_Click(object sender,RoutedEventArgs e) => Refresh();
  private void Search_Changed(object sender,TextChangedEventArgs e) { _limit=4; if(_ready) Refresh(); }
  private void Filter_Click(object sender,RoutedEventArgs e) { if(sender is Button { Tag: string tag }) { _filter=tag; _limit=4; Refresh(); } }
  private void More_Click(object sender,RoutedEventArgs e) { _limit+=4; Refresh(); }
  private static Brush Paint(string hex) => (Brush)new BrushConverter().ConvertFromString(hex)!;
  private static TextBlock Text(string value, int size=13, bool bold=false, Brush? color=null) => new() { Text=value, FontSize=size, FontWeight=bold?FontWeights.Bold:FontWeights.Normal, Foreground=color??Paint("#142735"), TextWrapping=TextWrapping.Wrap };
  private async System.Threading.Tasks.Task RefreshRemote(){
   _loading=true;
   try {
    var groups=await _api!.GetSessionGroupsAsync();
    var items=new System.Collections.Generic.List<(ApiSessionGroup Group, Animal_Spa.Models.ReceptionistBooking Booking)>();
    foreach(var g in groups){var b=await _api.GetBookingAsync(g.BookingId);items.Add((g,await _api.MapBookingAsync(b)));}
    foreach(var button in new[]{AllFilter,ActiveFilter,ReadyFilter,CancelledFilter}){bool selected=(string)button.Tag==_filter;button.Background=Paint(selected?"#449BE0":"#EEF5FA");button.Foreground=selected?Brushes.White:Paint("#142735");}
    TotalGroups.Text=items.Count.ToString();ActiveGroups.Text=items.Count(x=>x.Group.Waiting+x.Group.InProgress>0).ToString();ReadyGroups.Text=items.Count(x=>x.Group.CanCompleteBooking).ToString();
    string q=Search.Text.Trim();var filtered=items.Where(x=>(_filter=="all"||(_filter=="active"?x.Group.Waiting+x.Group.InProgress>0:_filter=="cancelled"?x.Group.Sessions.Length>0&&x.Group.Cancelled==x.Group.Sessions.Length:x.Group.CanCompleteBooking))&&(x.Booking.BookingCode+" "+x.Booking.CustomerName+" "+x.Booking.PetName).Contains(q,StringComparison.OrdinalIgnoreCase)).ToList();
    Rows.Children.Clear();foreach(var item in filtered.Take(_limit)){var g=item.Group;var b=item.Booking;var panel=new StackPanel();var head=new DockPanel();var state=Text(g.CanCancelBookingNow?"ALL CANCELLED":g.CanCompleteBooking?"READY TO CLOSE":g.Waiting+g.InProgress>0?"ACTIVE":g.BookingStatus,12,true);DockPanel.SetDock(state,Dock.Right);head.Children.Add(state);var img=new Image{Width=42,Height=44,Margin=new Thickness(0,0,10,0),Source=new BitmapImage(new Uri("/Animal-Spa;component/Asset/animal/CAT.png",UriKind.Relative))};DockPanel.SetDock(img,Dock.Left);head.Children.Add(img);var info=new StackPanel();info.Children.Add(Text("#"+b.BookingCode+" — "+b.CustomerName,16,true));info.Children.Add(Text("Pet: "+b.PetName));head.Children.Add(info);panel.Children.Add(head);
     var progress=new Grid{Height=8,Margin=new Thickness(0,8,0,5)};foreach(var part in new[]{(g.Completed,"#28765B"),(g.InProgress,"#397FB8"),(g.Waiting,"#946C19"),(g.Cancelled,"#AA514B")}){if(part.Item1<=0)continue;int col=progress.ColumnDefinitions.Count;progress.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(part.Item1,GridUnitType.Star)});var bar=new Border{Background=Paint(part.Item2),CornerRadius=new CornerRadius(2)};Grid.SetColumn(bar,col);progress.Children.Add(bar);}panel.Children.Add(progress);
     var foot=GroupFooter(b.Id,g);foot.Children.Add(Text($"COMPLETED: {g.Completed}  •  WORKING: {g.InProgress}  •  WAITING: {g.Waiting}  •  CANCELLED: {g.Cancelled}",11));panel.Children.Add(foot);Rows.Children.Add(new Border{Background=Brushes.White,CornerRadius=new CornerRadius(9),Padding=new Thickness(12),Margin=new Thickness(0,0,0,10),Child=panel});}
    if(filtered.Count==0)Rows.Children.Add(Text("No current session groups found.",15));Count.Text=$"Auto refresh: 15 seconds • Showing {Math.Min(_limit,filtered.Count)} of {filtered.Count} groups";More.IsEnabled=filtered.Count>_limit;
   }catch(Exception ex){Rows.Children.Clear();TotalGroups.Text=ActiveGroups.Text=ReadyGroups.Text="—";Count.Text="Unable to load session groups: "+ex.Message;More.IsEnabled=false;}finally{_loading=false;}
  }
  public async void Refresh() {
   if(!_ready||_loading)return;
   if(_api!=null){await RefreshRemote();return;}
   foreach(var button in new[]{AllFilter,ActiveFilter,ReadyFilter,CancelledFilter}) { bool selected=(string)button.Tag==_filter;button.Background=Paint(selected?"#449BE0":"#EEF5FA");button.Foreground=selected?Brushes.White:Paint("#142735"); }
   Rows.Children.Clear();
   try {
    var store=BookingWorkflowStore.Current;
    var groups=store.GetSessions().GroupBy(s=>s.BookingId).Join(store.GetBookings(),g=>g.Key,b=>b.Id,(g,b)=>new { Booking=b, Done=g.Count(s=>s.Status=="COMPLETED"), Working=g.Count(s=>s.Status is "IN_PROGRESS" or "WORKING"), Waiting=g.Count(s=>s.Status is "WAITING" or "ASSIGNED"), Cancelled=g.Count(s=>s.Status=="CANCELLED"), Total=g.Count() }).OrderBy(g=>g.Booking.Id).ToList();
    // ASSIGNED is a legacy waiting state. Unknown states are never considered terminal.
    var items=groups.Select(g=>new { Group=g, Ready=g.Done>0 && g.Done+g.Cancelled==g.Total && g.Booking.Status=="CONFIRMED", AllCancelled=g.Cancelled==g.Total, Active=g.Done+g.Cancelled<g.Total }).ToList();
    TotalGroups.Text=items.Count.ToString(); ActiveGroups.Text=items.Count(g=>g.Active).ToString(); ReadyGroups.Text=items.Count(g=>g.Ready).ToString();
    string q=Search.Text.Trim(); var filtered=items.Where(x=>(_filter=="all"||(_filter=="active"?x.Active:_filter=="cancelled"?x.AllCancelled:x.Ready)) && (x.Group.Booking.BookingCode+" "+x.Group.Booking.CustomerName+" "+x.Group.Booking.PetName).Contains(q,StringComparison.OrdinalIgnoreCase)).ToList();
    foreach(var item in filtered.Take(_limit)) {
     var g=item.Group;var b=g.Booking;var panel=new StackPanel();var head=new DockPanel();
     var state=Text(item.AllCancelled?"ALL CANCELLED":item.Ready?"READY TO CLOSE":item.Active?"ACTIVE":"CLOSED",12,true,Paint(item.AllCancelled?"#AA514B":item.Active?"#397FB8":"#28765B"));DockPanel.SetDock(state,Dock.Right);head.Children.Add(state);
     var img=new Image { Width=42,Height=44,Margin=new Thickness(0,0,10,0),Source=new BitmapImage(new Uri("/Animal-Spa;component/Asset/animal/CAT.png",UriKind.Relative)) };DockPanel.SetDock(img,Dock.Left);head.Children.Add(img);
     var info=new StackPanel();info.Children.Add(Text("#"+b.BookingCode+" — "+b.CustomerName,16,true));info.Children.Add(Text("Pet: "+b.PetName,13,false,Paint("#526D80")));head.Children.Add(info);panel.Children.Add(head);
     var progress=new Grid{Height=8,Margin=new Thickness(0,8,0,5)};
     int unknown=g.Total-g.Done-g.Working-g.Waiting-g.Cancelled;
     foreach(var part in new[]{(g.Done,"#28765B"),(g.Working,"#397FB8"),(g.Waiting,"#946C19"),(g.Cancelled,"#AA514B"),(unknown,"#9AA9B5")}) { if(part.Item1<=0)continue;int col=progress.ColumnDefinitions.Count;progress.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(part.Item1,GridUnitType.Star)});var bar=new Border{Background=Paint(part.Item2),CornerRadius=new CornerRadius(2)};Grid.SetColumn(bar,col);progress.Children.Add(bar); }
     panel.Children.Add(progress);var foot=GroupFooter(b.Id);var stats=Text($"COMPLETED: {g.Done}  •  WORKING: {g.Working}  •  WAITING: {g.Waiting}  •  CANCELLED: {g.Cancelled}"+(unknown>0?$"  •  UNKNOWN: {unknown}":""),11,false,Paint("#526D80"));stats.VerticalAlignment=VerticalAlignment.Center;foot.Children.Add(stats);panel.Children.Add(foot);
     Rows.Children.Add(new Border{Background=Brushes.White,CornerRadius=new CornerRadius(9),Padding=new Thickness(12),Margin=new Thickness(0,0,0,10),Child=panel});
    }
    if(filtered.Count==0)Rows.Children.Add(Text("No session groups found.",15));
    Count.Text=$"Auto refresh: 15 seconds • Showing {Math.Min(_limit,filtered.Count)} of {filtered.Count} groups";More.IsEnabled=filtered.Count>_limit;
   } catch(Exception ex) { TotalGroups.Text=ActiveGroups.Text=ReadyGroups.Text="—";Count.Text="Unable to load session groups: "+ex.Message;More.IsEnabled=false; }
  }
 }
}

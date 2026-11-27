using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Animal_Spa.Services;
using static Animal_Spa.Components.SessionPresentation;
namespace Animal_Spa.Components
{
 public record StaffNotificationSnapshot(long StaffId,long SessionId,string Title,string Description,string Time,bool IsRead);
 public partial class NOTIFICATIONS : UserControl
 {
  private ApiNotification[]? _remote;
  public event Action<ApiNotification>? RemoteNotificationRequested;
  private string? _remoteNotice;
  public void LoadRemote(ApiNotification[] rows,string? notice=null){_remote=rows;_remoteNotice=notice;Render();}
  private void RenderRemote(){if(_remoteNotice!=null){Empty.Visibility=Visibility.Visible;EmptyTitle.Text=_remoteNotice;EmptyDescription.Text="";return;}var shown=_remote!.Where(n=>_filter=="ALL"||(_filter=="READ"?n.IsRead:!n.IsRead)).ToArray();Empty.Visibility=shown.Length==0?Visibility.Visible:Visibility.Collapsed;EmptyTitle.Text=_remote!.Length==0?"No notifications yet":"No matching notifications";EmptyDescription.Text="New assignments and reminders will appear here.";foreach(var n in shown){var card=Card(Cards);((Border)Cards.Children[Cards.Children.Count-1]).Background=Paint(n.IsRead?"#FFFFFF":"#DCECF9");var row=new DockPanel();Mascot(row,"Cat");var info=new StackPanel();info.Children.Add(Text(n.Title,20,true));info.Children.Add(Text(n.Message));info.Children.Add(Text(n.CreatedAt.ToLocalTime().ToString("dd/MM/yyyy HH:mm")+" · "+(n.IsRead?"Read":"Unread"),13,false,Paint("#526D80")));row.Children.Add(info);card.Children.Add(row);var buttons=new StackPanel{HorizontalAlignment=HorizontalAlignment.Right};card.Children.Add(buttons);Button(buttons,"View Session",true,()=>RemoteNotificationRequested?.Invoke(n));}}
  private long? _staffId; private string _filter="ALL"; private bool _providerAvailable;
  private StaffNotificationSnapshot[] _items=Array.Empty<StaffNotificationSnapshot>();
  public event Action? BackRequested; public event Action? RefreshRequested; public event Action<long>? SessionRequested;
  public NOTIFICATIONS(){InitializeComponent();Render();}
  public void LoadStaff(long? verifiedStaffId,IEnumerable<StaffNotificationSnapshot>? items=null){_staffId=verifiedStaffId;_providerAvailable=items!=null;_items=verifiedStaffId.HasValue&&verifiedStaffId.Value>0&&items!=null?items.Where(x=>x.StaffId==verifiedStaffId.Value).ToArray():Array.Empty<StaffNotificationSnapshot>();Render();}
  private void Back_Click(object sender,RoutedEventArgs e)=>BackRequested?.Invoke();
  private void Refresh_Click(object sender,RoutedEventArgs e){RefreshRequested?.Invoke();Render();}
  private void Filter_Click(object sender,RoutedEventArgs e){if(sender is Button b&&b.Tag is string s){_filter=s;Render();}}
  private bool CanOpen(long id)=>_staffId.HasValue&&_staffId.Value>0&&BookingWorkflowStore.Current.GetStaffMembers().Any(x=>x.Id==_staffId.Value&&x.IsActive)&&BookingWorkflowStore.Current.GetSessions().Any(x=>x.Id==id&&x.StaffId==_staffId.Value&&State(x)!="CANCELLED");
  private void Render(){Cards.Children.Clear();foreach(Button b in Filters.Children){bool active=(string)b.Tag==_filter;b.Background=Paint(active?"#449BE0":"#EEF5FA");b.Foreground=active?Brushes.White:Paint("#142735");}
   if(_remote!=null){RenderRemote();return;}
   bool valid=_staffId.HasValue&&_staffId.Value>0&&BookingWorkflowStore.Current.GetStaffMembers().Any(x=>x.Id==_staffId.Value&&x.IsActive);
   var shown=valid?_items.Where(x=>_filter=="ALL"||(_filter=="READ"?x.IsRead:!x.IsRead)).ToArray():Array.Empty<StaffNotificationSnapshot>();
   Empty.Visibility=shown.Length==0?Visibility.Visible:Visibility.Collapsed;
   EmptyTitle.Text=!valid||!_providerAvailable||_items.Length==0?"No notifications yet":"No matching notifications";
   EmptyDescription.Text="New assignments and reminders will appear here.";
   foreach(var n in shown){var card=Card(Cards);((Border)Cards.Children[Cards.Children.Count-1]).Background=Paint(n.IsRead?"#FFFFFF":"#DCECF9");var row=new DockPanel();Mascot(row,"Cat");var info=new StackPanel();info.Children.Add(Text(n.Title,20,true));info.Children.Add(Text(n.Description));info.Children.Add(Text(n.Time+"  ·  "+(n.IsRead?"Read":"Unread"),13,false,Paint("#526D80")));row.Children.Add(info);card.Children.Add(row);var buttons=new StackPanel{HorizontalAlignment=HorizontalAlignment.Right};card.Children.Add(buttons);Button(buttons,"View Session",CanOpen(n.SessionId),()=>{if(CanOpen(n.SessionId))SessionRequested?.Invoke(n.SessionId);});}
  }
 }
}

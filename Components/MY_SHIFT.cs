using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static Animal_Spa.Components.SessionPresentation;
namespace Animal_Spa.Components
{
 public record StaffShiftSnapshot(long StaffId, string Id, string StaffName, DateTime Date, string ScheduledStart, string ScheduledEnd, string State, string? ActualStart, string? ActualEnd);
 public partial class MY_SHIFT : UserControl
 {
  private StaffShiftSnapshot? _shift;
  public void LoadRemote(long id, StaffShiftSnapshot? shift,string notice){LoadStaff(id,shift);Notice.Text=notice;}
  public event Action? BackRequested;
  public event Action? ShiftActionRequested;
  public MY_SHIFT(){InitializeComponent();LoadStaff(null);}
  public void LoadStaff(long? verifiedStaffId, StaffShiftSnapshot? shift=null){
   _shift=verifiedStaffId.HasValue && verifiedStaffId.Value>0 && shift?.StaffId==verifiedStaffId.Value ? shift:null;
   Render();
  }
  public void LoadOfflineDemo(StaffShiftSnapshot shift){ _shift=shift.StaffId==0?shift:null; Render(); }
  private void Render(){
   Hours.Text=_shift==null?"—":$"{_shift.ScheduledStart} – {_shift.ScheduledEnd}";
   Status.Text=_shift?.State??"UNAVAILABLE"; Status.Foreground=Paint(Status.Text=="SCHEDULED"?"#946C19":Status.Text is "WORKING" or "COMPLETED"?"#28765B":"#526D80");
   while(Fields.Children.Count>1)Fields.Children.RemoveAt(1);
   foreach(var item in new (string,string?)[]{("Shift ID",_shift?.Id),("Staff",_shift?.StaffName),("Date",_shift?.Date.ToString("dd/MM/yyyy")),("Scheduled Start",_shift?.ScheduledStart),("Scheduled End",_shift?.ScheduledEnd),("Actual Start",_shift?.ActualStart),("Actual End",_shift?.ActualEnd)}){
    var row=new DockPanel{Margin=new Thickness(0,8,0,8)};var val=Text(item.Item2??"—",16,true);DockPanel.SetDock(val,Dock.Right);row.Children.Add(val);row.Children.Add(Text(item.Item1,15,false,Paint("#526D80")));Fields.Children.Add(row);
   }
   Notice.Text=_shift==null?"Shift data unavailable. No permitted staff shift list is connected.":"Offline preview: actual times use the local computer clock.";
   ShiftAction.Visibility=_shift?.State is "SCHEDULED" or "WORKING"?Visibility.Visible:Visibility.Collapsed;
   ShiftAction.Content=_shift?.State=="WORKING"?"End Shift":"Start Shift";ShiftAction.Background=Paint(_shift?.State=="WORKING"?"#419B76":"#449BE0");ShiftAction.IsEnabled=_shift?.State is "SCHEDULED" or "WORKING";
  }
  private void Back_Click(object sender,RoutedEventArgs e)=>BackRequested?.Invoke();
  private void Shift_Click(object sender,RoutedEventArgs e){if(_shift?.State is "SCHEDULED" or "WORKING") ShiftActionRequested?.Invoke();}
 }
}

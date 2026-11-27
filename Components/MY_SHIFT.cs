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
  public event Action? BackRequested;
  public MY_SHIFT(){InitializeComponent();LoadStaff(null);}
  public void LoadStaff(long? verifiedStaffId, StaffShiftSnapshot? shift=null){
   _shift=verifiedStaffId.HasValue && verifiedStaffId.Value>0 && shift?.StaffId==verifiedStaffId.Value ? shift:null;
   Hours.Text=_shift==null?"—":$"{_shift.ScheduledStart} – {_shift.ScheduledEnd}";
   Status.Text=_shift?.State??"UNAVAILABLE"; Status.Foreground=Paint(Status.Text=="SCHEDULED"?"#946C19":Status.Text is "WORKING" or "COMPLETED"?"#28765B":"#526D80");
   while(Fields.Children.Count>1)Fields.Children.RemoveAt(1);
   foreach(var item in new (string,string?)[]{("Shift ID",_shift?.Id),("Staff",_shift?.StaffName),("Date",_shift?.Date.ToString("dd/MM/yyyy")),("Scheduled Start",_shift?.ScheduledStart),("Scheduled End",_shift?.ScheduledEnd),("Actual Start",_shift?.ActualStart),("Actual End",_shift?.ActualEnd)}){
    var row=new DockPanel{Margin=new Thickness(0,8,0,8)};var val=Text(item.Item2??"—",16,true);DockPanel.SetDock(val,Dock.Right);row.Children.Add(val);row.Children.Add(Text(item.Item1,15,false,Paint("#526D80")));Fields.Children.Add(row);
   }
   Notice.Text=_shift==null?"Shift data is unavailable. Authentication and a shift provider are required.":"Actual times are recorded by the server.";
   ShiftAction.Visibility=_shift?.State is "SCHEDULED" or "WORKING"?Visibility.Visible:Visibility.Collapsed;
   ShiftAction.Content=_shift?.State=="WORKING"?"End Shift":"Start Shift";ShiftAction.Background=Paint(_shift?.State=="WORKING"?"#419B76":"#449BE0");ShiftAction.IsEnabled=_shift?.State is "SCHEDULED" or "WORKING";
  }
  private void Back_Click(object sender,RoutedEventArgs e)=>BackRequested?.Invoke();
  private void Shift_Click(object sender,RoutedEventArgs e){if(_shift==null)return;
   if(_shift.State=="SCHEDULED"){var d=new START_SHIFT_DIALOG();d.LoadContext($"Shift {_shift.Id}",$"Scheduled: {_shift.ScheduledStart} – {_shift.ScheduledEnd}",false);SessionDialogPreview.Open(this,d,a=>d.CancelRequested+=a);}
   else if(_shift.State=="WORKING"){var d=new END_SHIFT_DIALOG();d.LoadContext($"Shift {_shift.Id}","Status: WORKING",false);SessionDialogPreview.Open(this,d,a=>d.CancelRequested+=a);}
  }
 }
}

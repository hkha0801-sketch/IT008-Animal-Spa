using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Animal_Spa.Models;
namespace Animal_Spa.Components;
public partial class CHOOSE_ROOM_STAFF {
 private ResourceAvailabilityItem[] _remoteRooms=Array.Empty<ResourceAvailabilityItem>(),_remoteStaff=Array.Empty<ResourceAvailabilityItem>();
 private int _remotePage;
 private Action<long,long>? _remoteChoice;
 private long? _fixedRoom;
 private bool _remoteConfirming;
 public void PrepareRemoteChoice(string context, IEnumerable<ResourceAvailabilityItem> resources, Action<long,long> onChoice,long? fixedRoom=null,string? roomName=null){
  _remoteMode=true;_remotePage=0;_remoteChoice=onChoice;_fixedRoom=fixedRoom;_remoteConfirming=false;
  _remoteRooms=resources.Where(x=>!x.IsStaff&&x.Status=="Available").ToArray();_remoteStaff=resources.Where(x=>x.IsStaff&&x.Status=="Available").ToArray();
  _selectedRoomId=fixedRoom;_selectedStaffId=null;SelectedRoom=roomName??"";SelectedStaff="";BookingContextText.Text=context;SaveSessionButton.Content="Confirm selection";ConfirmBookingButton.Content="Next choices";RenderRemoteChoices();
 }
 private int RemotePageCount=>Math.Max(1,Math.Max((_remoteRooms.Length+2)/3,(_remoteStaff.Length+2)/3));
 private void NextRemoteChoices(){_remotePage=(_remotePage+1)%RemotePageCount;RenderRemoteChoices();}
 private void RenderRemoteChoices(){
  ResetRooms();ResetStaff();
  var rooms=new[]{(Room1Button,Room1StatusDot,Room1StatusText,Room1Outer,Room1Inner),(Room2Button,Room2StatusDot,Room2StatusText,Room2Outer,Room2Inner),(Room3Button,Room3StatusDot,Room3StatusText,Room3Outer,Room3Inner)};
  var staff=new[]{(StaffAButton,StaffAStatusDot,StaffAStatusText,StaffAOuter,StaffAInner),(StaffBButton,StaffBStatusDot,StaffBStatusText,StaffBOuter,StaffBInner),(StaffCButton,StaffCStatusDot,StaffCStatusText,StaffCOuter,StaffCInner)};
  for(int i=0;i<3;i++){
   var r=_fixedRoom.HasValue?null:_remoteRooms.ElementAtOrDefault(_remotePage*3+i);var a=_remoteStaff.ElementAtOrDefault(_remotePage*3+i);
   SetRemoteCard(rooms[i].Item1,rooms[i].Item2,rooms[i].Item3,r);SetRemoteCard(staff[i].Item1,staff[i].Item2,staff[i].Item3,a);
   if(r!=null&&r.Id==_selectedRoomId){rooms[i].Item1.BorderBrush=rooms[i].Item4.Stroke=_selectedBorder;rooms[i].Item5.Fill=_selectedDot;}
   if(a!=null&&a.Id==_selectedStaffId){staff[i].Item1.BorderBrush=staff[i].Item4.Stroke=_selectedBorder;staff[i].Item5.Fill=_selectedDot;}
  }
  SelectedRoomText.Text=string.IsNullOrEmpty(SelectedRoom)?"Chưa chọn":SelectedRoom;SelectedStaffText.Text=string.IsNullOrEmpty(SelectedStaff)?"Chưa chọn":SelectedStaff;
  ConfirmBookingButton.IsEnabled=!_remoteConfirming&&RemotePageCount>1;SaveSessionButton.IsEnabled=!_remoteConfirming&&_selectedRoomId.HasValue&&_selectedStaffId.HasValue;
  var unavailable=_remoteStaff.Length==0||(!_fixedRoom.HasValue&&_remoteRooms.Length==0);
  ShowFeedback(unavailable?"No available room or staff for this time. Go back to revise the schedule.":$"Choices {_remotePage+1}/{RemotePageCount}. "+(_fixedRoom.HasValue?"Room fixed; choose staff.":"Choose available room and staff."),unavailable);
 }
 private static void SetRemoteCard(Button b,Ellipse dot,TextBlock status,ResourceAvailabilityItem? item){
  b.Tag=item;b.IsEnabled=item!=null;dot.Fill=item!=null?Brushes.LimeGreen:Brushes.Gray;status.Text=item==null?"—":"Available";
  if(b.Content is Grid grid&&grid.Children.OfType<StackPanel>().FirstOrDefault() is StackPanel p&&p.Children.OfType<TextBlock>().FirstOrDefault() is TextBlock t)t.Text=item?.Name??"—";
 }
 private void SelectRemoteResource(object sender,bool staff){if(_remoteConfirming||sender is not Button{IsEnabled:true,Tag:ResourceAvailabilityItem item})return;if(staff){_selectedStaffId=item.Id;SelectedStaff=item.Name;}else if(!_fixedRoom.HasValue){_selectedRoomId=item.Id;SelectedRoom=item.Name;}RenderRemoteChoices();}
 private void ConfirmRemoteChoice(){if(_remoteConfirming||!_selectedRoomId.HasValue||!_selectedStaffId.HasValue)return;_remoteConfirming=true;SaveSessionButton.IsEnabled=false;ConfirmBookingButton.IsEnabled=false;_remoteChoice?.Invoke(_selectedRoomId.Value,_selectedStaffId.Value);}
 public void ResumeRemoteChoice(){_remoteConfirming=false;RenderRemoteChoices();}
}

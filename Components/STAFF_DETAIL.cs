using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Animal_Spa.Models;
using Animal_Spa.Services;
namespace Animal_Spa.Components { public partial class STAFF_DETAIL : UserControl { public STAFF_DETAIL(){ InitializeComponent(); }
public event Action? BackRequested; private void Back_Click(object s,RoutedEventArgs e)=>BackRequested?.Invoke();public void LoadResource(ResourceAvailabilityItem item){ResourceName.Text=item.Name;ResourceStatus.Text="● "+item.Status;ResourceStatus.Foreground=new SolidColorBrush((Color)ColorConverter.ConvertFromString(item.Status switch {"Available"=>"#28765B","Busy"=>"#946C19","Unavailable"=>"#AA514B",_=>"#526D80"}));ResourceId.Text=(item.IsStaff?"Staff ID: ST":"Room ID: R")+item.Id.ToString("000");Extra.Text=item.IsRemote?item.ExtraInfo:item.IsStaff?"Shift: Not available":"Status: "+(item.IsActive?"Active":"Inactive");Period.Text=$"{item.Start.LocalDateTime:dd/MM/yyyy} · Selected time: {item.Start.LocalDateTime:HH:mm} – {item.End.LocalDateTime:HH:mm}";Reason.Text=item.Reason;Sessions.Children.Clear();foreach(var line in item.Sessions.DefaultIfEmpty(item.IsRemote?"Session details are not provided by the availability API.":"No conflicting sessions in the selected time.")){Sessions.Children.Add(new Border{Background=new SolidColorBrush(Color.FromRgb(238,245,250)),CornerRadius=new CornerRadius(6),Padding=new Thickness(10),Margin=new Thickness(0,0,0,8),Child=new TextBlock{Text=line,TextWrapping=TextWrapping.Wrap}});}}
}}

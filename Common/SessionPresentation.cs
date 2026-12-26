using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Animal_Spa.Models;
namespace Animal_Spa.Components
{
 internal static class SessionPresentation
 {
  internal static Brush Paint(string hex)=>(Brush)new BrushConverter().ConvertFromString(hex)!;
  internal static string State(SpaServiceSession s)=>s.Status switch {"ASSIGNED"=>"WAITING","WORKING"=>"IN_PROGRESS",_=>s.Status};
  internal static bool Ended(SpaServiceSession s)=>State(s) is "COMPLETED" or "CANCELLED";
  internal static Brush Color(string s)=>Paint(s switch {"COMPLETED"=>"#28765B","CANCELLED"=>"#AA514B","WAITING"=>"#946C19","IN_PROGRESS"=>"#397FB8",_=>"#526D80"});
  internal static TextBlock Text(string text,int size=14,bool bold=false,Brush? color=null)=>new(){Text=text,FontSize=size,FontWeight=bold?FontWeights.Bold:FontWeights.Normal,Foreground=color??Paint("#142735"),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,2,0,2)};
  internal static StackPanel Card(Panel parent,string? title=null,bool blue=false){var panel=new StackPanel();if(title!=null)panel.Children.Add(Text(title,17,true));parent.Children.Add(new Border{Background=blue?Paint("#ABC8E5"):Brushes.White,CornerRadius=new CornerRadius(8),Padding=new Thickness(14),Margin=new Thickness(0,0,0,12),Child=panel});return panel;}
  internal static void Field(Panel p,string title,string? value){var panel=new StackPanel{Margin=new Thickness(0,3,8,8)};panel.Children.Add(Text(title,12,true));panel.Children.Add(new Border{Background=Paint("#EEF5FA"),CornerRadius=new CornerRadius(4),Padding=new Thickness(8),Child=Text(string.IsNullOrWhiteSpace(value)?"—":value)});p.Children.Add(panel);}
  internal static Button Button(Panel p,string label,bool enabled,Action? action=null,bool red=false,bool green=false,string? reason=null){var b=new Button{Content=label,IsEnabled=enabled,Background=Paint(red?"#C65D59":green?"#419B76":"#449BE0"),Foreground=Brushes.White,ToolTip=enabled?null:reason??"Not supported by the current offline data model."};ToolTipService.SetShowOnDisabled(b,true);if(action!=null)b.Click+=(_,_)=>action();p.Children.Add(b);return b;}
  internal static Button ReminderButton(Panel parent, string label, bool enabled, Action? action = null, string? reason = null)
  {
   var bell = new Button { IsEnabled = enabled, ToolTip = enabled ? label : reason };
   bell.SetResourceReference(FrameworkElement.StyleProperty, "ReminderBell");
   System.Windows.Automation.AutomationProperties.SetName(bell, label);
   if (action != null) bell.Click += (_, _) => action();
   parent.Children.Add(bell);
   return bell;
  }

  internal static void Heading(Panel p,string title,string status){var row=new DockPanel();var tag=Text(status,12,true,Color(status));DockPanel.SetDock(tag,Dock.Right);row.Children.Add(tag);row.Children.Add(Text(title,19,true));p.Children.Add(row);}
  internal static void Mascot(DockPanel p,string species){string file=species.Equals("Dog",StringComparison.OrdinalIgnoreCase)?"DOG":species.Equals("Hamster",StringComparison.OrdinalIgnoreCase)?"HAMSTER":"CAT";var img=new Image{Width=58,Height=64,Margin=new Thickness(0,0,12,0),Source=new BitmapImage(new Uri("/Animal-Spa;component/Asset/animal/"+file+".png",UriKind.Relative))};DockPanel.SetDock(img,Dock.Left);p.Children.Add(img);}
  internal static string Pet(ReceptionistBooking b)=>b.PetName+(string.IsNullOrWhiteSpace(b.PetSpecies)?"":" — "+b.PetSpecies)+(b.Services.Select(l=>l.WeightRange).Distinct().Count()==1&&!string.IsNullOrWhiteSpace(b.Services[0].WeightRange)?" / "+b.Services[0].WeightRange:"");
  internal static string Service(ReceptionistBooking b)=>b.Services.Count==1?b.Services[0].ServiceName:"Booking services (legacy combined session)";
  internal static string Time(SpaServiceSession s)=>$"{s.StartTime.LocalDateTime:HH:mm} – {s.EndTime.LocalDateTime:HH:mm}";
 }
}

using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Animal_Spa.Models;
namespace Animal_Spa.Components
{
    public partial class BOOKING_DETAIL : UserControl
    {
        public event Action? BackRequested;
        public event Action<long,string>? ActionRequested;
        private long _id;
        private static readonly Brush Pale = new SolidColorBrush(Color.FromRgb(238,245,250));
        public BOOKING_DETAIL(){ InitializeComponent(); }
        public void LoadBooking(ReceptionistBooking b, bool handedOver)
        {
            _id=b.Id; Subtitle.Text="Booking #"+b.BookingCode; BookingCode.Text="#"+b.BookingCode;
            StatusText.Text="● "+b.Status;
            StatusText.Foreground=b.Status switch { "PENDING"=>Brushes.DarkGoldenrod,"CANCELLED"=>Brushes.IndianRed,"COMPLETED" or "PAID"=>Brushes.SeaGreen,_=>Brushes.SteelBlue };
            Fields.Children.Clear(); ServiceRows.Children.Clear(); Actions.Children.Clear(); Hint.Text="";
            AddField("Customer",b.CustomerName); AddField("Pet",b.PetName+(string.IsNullOrWhiteSpace(b.PetSpecies)?"":" — "+b.PetSpecies)); AddField("Contact Phone",b.ContactPhone);
            AddField("Booking Date",b.BookingTime.LocalDateTime.ToString("dd/MM/yyyy")); AddField("Start Time",b.BookingTime.LocalDateTime.ToString("HH:mm")); AddField("Note",b.Note);
            foreach(var line in b.Services){var row=new DockPanel();var price=new TextBlock{Text=$"{line.UnitPrice:N0}đ",FontWeight=FontWeights.Bold,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(8,0,0,0)};DockPanel.SetDock(price,Dock.Right);row.Children.Add(price);var info=new StackPanel();info.Children.Add(new TextBlock{Text=line.ServiceName,FontWeight=FontWeights.Bold});info.Children.Add(new TextBlock{Text=string.IsNullOrWhiteSpace(line.AnimalType)?$"{line.DurationMinutes} min":line.AnimalType+" / "+line.WeightRange,Foreground=Brushes.SlateGray});row.Children.Add(info);ServiceRows.Children.Add(new Border{Background=Pale,CornerRadius=new CornerRadius(6),Padding=new Thickness(12),Margin=new Thickness(0,0,0,8),Child=row});}
            Total.Text=b.TotalText;
            switch(b.Status){
                case "PENDING": AddAction("Cancel Booking","cancel",Brushes.IndianRed); AddAction("Edit Booking","edit"); AddAction("Edit Services","services"); AddAction("Check-in","checkin"); break;
                case "CONFIRMED": if(handedOver){Hint.Text="Manage completion or cancellation in Session Group.";AddAction("View Session Group","group",enabled:handedOver);}else AddAction("Choose Room & Staff","assign");break;
                case "COMPLETED": AddAction("Create / View Invoice","invoice",enabled:false);AddAction("View Session Group","group",enabled:handedOver);break;
                case "PAID": AddAction("View Invoice","invoice",enabled:false);AddAction("View Session Group","group",enabled:handedOver);break;
                case "CANCELLED": Hint.Text="Read-only booking record";break;
                default: Hint.Text="Legacy status — read-only booking record";break;
            }
            if(Actions.Children.Count>0 && (b.Status is "COMPLETED" or "PAID")) Hint.Text="Invoice module is not implemented yet.";

        }
        public void DisableRemotePendingActions(bool handedOver=false, bool confirmed=false){if(Hint.Text=="Invoice module is not implemented yet.") Hint.Text="Open the invoice to manage payment.";if(confirmed && !handedOver) AddAction("Edit Services","services"); foreach(Button b in Actions.Children)if(b.Content?.ToString() is "Create / View Invoice" or "View Invoice"){b.IsEnabled=true;b.ToolTip=null;}else if(b.Content?.ToString() is not ("Cancel Booking" or "Check-in" or "Edit Booking" or "Edit Services" or "Choose Room & Staff" or "View Session Group") || (handedOver && (b.Content?.ToString() is "Edit Booking" or "Edit Services"))){b.IsEnabled=false;b.ToolTip="API integration pending.";}}
        private void AddField(string label,string value){var s=new StackPanel{Margin=new Thickness(0,0,8,12)};s.Children.Add(new TextBlock{Text=label,FontWeight=FontWeights.Bold});s.Children.Add(new Border{Background=Pale,CornerRadius=new CornerRadius(5),Padding=new Thickness(8),Child=new TextBlock{Text=string.IsNullOrWhiteSpace(value)?"—":value}});Fields.Children.Add(s);}
        private void AddAction(string label,string action,Brush? color=null,bool enabled=true){var b=new Button{Content=label,IsEnabled=enabled,ToolTip=enabled?null:"Module not implemented yet"};if(color!=null)b.Background=color;b.Click+=(_,_)=>ActionRequested?.Invoke(_id,action);Actions.Children.Add(b);}
        private void Back_Click(object sender,RoutedEventArgs e)=>BackRequested?.Invoke();
    }
}

using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Animal_Spa.Models;
using Animal_Spa.Services;
namespace Animal_Spa.Components { public partial class BOOKING_RESULT : UserControl { public BOOKING_RESULT(){ InitializeComponent(); }
private long _id; public event Action? CloseRequested; public event Action<long>? ViewRequested; public event Action<long>? CheckInRequested;
public void LoadBooking(ReceptionistBooking b){ _id=b.Id; CheckInButton.IsEnabled=b.Status=="PENDING"; Details.Children.Clear(); foreach(var pair in new[]{("Booking ID",b.BookingCode),("Customer",b.CustomerName),("Pet",b.PetName),("Status",b.Status)}) { var row=new DockPanel{Margin=new Thickness(0,5,0,5)}; var value=new TextBlock{Text=pair.Item2,FontWeight=FontWeights.Bold,TextAlignment=TextAlignment.Right}; DockPanel.SetDock(value,Dock.Right);row.Children.Add(value);row.Children.Add(new TextBlock{Text=pair.Item1});Details.Children.Add(row); }}
private void CheckIn_Click(object s,RoutedEventArgs e)=>CheckInRequested?.Invoke(_id);
private void Close_Click(object s,RoutedEventArgs e)=>CloseRequested?.Invoke(); private void View_Click(object s,RoutedEventArgs e)=>ViewRequested?.Invoke(_id);
}}

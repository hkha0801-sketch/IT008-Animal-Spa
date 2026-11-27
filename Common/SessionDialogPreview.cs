using System;
using System.Windows;
using System.Windows.Controls;
namespace Animal_Spa.Components
{
 internal static class SessionDialogPreview
 {
  internal static void Open(UserControl owner, UserControl dialog, Action<Action> onBack)
  {
   var window = new Window { Content = dialog, Width = 490, Height = 300,
    WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize,
    WindowStartupLocation = WindowStartupLocation.CenterOwner, ShowInTaskbar = false };
   var parent = Window.GetWindow(owner); if (parent != null) window.Owner = parent;
   onBack(window.Close); window.ShowDialog();
  }
 }
}

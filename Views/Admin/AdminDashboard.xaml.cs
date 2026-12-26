using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Animal_Spa.Views.Admin;

public partial class AdminDashboard : UserControl
{
    private sealed record Account(string Name, string Role)
    {
        public bool Active { get; set; } = true;
    }

    private readonly Account[] _staff =
    {
        new("Admin", "Admin"),
        new("Minh Anh", "Manager"),
        new("Khánh Linh", "Receptionist"),
        new("Tuấn Minh", "Staff"),
        new("Ngọc Hà", "Staff") { Active = false }
    };
    private readonly (string Name, string Phone, string Pets)[] _customers =
    {
        ("Võ Hải", "090 *** 0647", "Milo · Dog"),
        ("Kha Bùi", "091 *** 0312", "Bicky · Cat, Lucky · Dog"),
        ("Ngọc Anh", "093 *** 0257", "Luna · Cat")
    };
    private readonly Dictionary<string, string> _roles = new()
    {
        ["Admin"] = "System administration and customer profiles within assigned permissions.",
        ["Manager"] = "Services, staff, shifts, rooms, booking operations and invoice discounts.",
        ["Receptionist"] = "Customers, appointments, room allocation, service sessions and payment collection.",
        ["Staff"] = "Assigned sessions, personal shifts and notifications.",
        ["Customer"] = "Personal profile, registered pets and service browsing."
    };
    private readonly List<string> _activity = new() { "Signed in as admin" };
    private string _page = "OVERVIEW";
    private static readonly Brush Blue = new SolidColorBrush(Color.FromRgb(68,155,224));
    private static readonly Brush Pale = new SolidColorBrush(Color.FromRgb(171,200,229));

    public AdminDashboard()
    {
        InitializeComponent();
        Open("OVERVIEW");
    }

    private void Logout_Click(object sender, RoutedEventArgs e)
    {
        if (Window.GetWindow(this) is MainWindow main) main.SignOut();
    }

    private void Navigate_Click(object sender, RoutedEventArgs e) => Open((string)((Button)sender).Tag);
    private void Clear_Click(object sender, RoutedEventArgs e) => Search.Clear();
    private void Search_Changed(object sender, TextChangedEventArgs e)
    {
        if (Cards != null) Render();
    }

    private void Open(string page)
    {
        _page = page;
        foreach (Button tile in NavigationTiles.Children)
        {
            bool selected = Equals(tile.Tag, page);
            tile.Background = selected ? Blue : Pale;
            tile.Foreground = selected ? Brushes.White : Foreground;
        }
        TitleText.Text = page == "OVERVIEW" ? "ADMIN DASHBOARD" : page;
        Subtitle.Text = page switch
        {
            "ACCOUNTS" => "Find a demo account by name or role",
            "CUSTOMERS" => "Search sample profiles by customer, phone or pet",
            "ROLES" => "Role descriptions · Read only",
            _ => "System overview and recent activity"
        };
        SearchBar.Visibility = page is "ACCOUNTS" or "CUSTOMERS" ? Visibility.Visible : Visibility.Collapsed;
        Search.Clear();
        ContentScroll.ScrollToTop();
        Render();
    }

    private static TextBlock Label(string text, int size, bool bold = false) => new()
    {
        Text = text, FontSize = size, FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
        TextWrapping = TextWrapping.Wrap
    };

    private void Metric(string title, int count, string icon)
    {
        var panel = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
        panel.Children.Add(new Image { Source = new System.Windows.Media.Imaging.BitmapImage(
            new Uri($"/Animal-Spa;component/Asset/animal/{icon}.png", UriKind.Relative)), Height = 70 });
        var value = Label(count.ToString(), 33, true);
        value.TextAlignment = TextAlignment.Center;
        panel.Children.Add(value);
        panel.Children.Add(Label(title, 16));
        Metrics.Children.Add(new Border { Background = Brushes.White, CornerRadius = new CornerRadius(12), Margin = new Thickness(6), Child = panel });
    }

    private void Card(string title, string description, string? action = null, Action? onClick = null, bool warning = false)
    {
        var panel = new DockPanel();
        if (action != null && onClick != null)
        {
            var button = new Button { Content = action, VerticalAlignment = VerticalAlignment.Center, MinWidth = 108, Margin = new Thickness(10,0,0,0) };
            if (warning) button.Background = new SolidColorBrush(Color.FromRgb(190,79,75));
            button.Click += (_, _) => onClick();
            DockPanel.SetDock(button, Dock.Right);
            panel.Children.Add(button);
        }
        var info = new StackPanel();
        info.Children.Add(Label(title, 19, true));
        var note = Label(description, 15);
        note.Foreground = Brushes.SlateGray;
        info.Children.Add(note);
        panel.Children.Add(info);
        Cards.Children.Add(new Border { Background = Brushes.White, CornerRadius = new CornerRadius(10),
            Margin = new Thickness(0,0,0,12), Padding = new Thickness(18), Child = panel });
    }

    private void Render()
    {
        Metrics.Children.Clear();
        Metric("Staff accounts", _staff.Length, "DOG");
        Metric("Active accounts", _staff.Count(a => a.Active), "CAT");
        Metric("Customers", _customers.Length, "HAMSTER");
        Cards.Children.Clear();
        bool Match(string value) => value.Contains(Search.Text.Trim(), StringComparison.OrdinalIgnoreCase);
        switch (_page)
        {
            case "ACCOUNTS":
                foreach (var account in _staff.Where(a => Match(a.Name + " " + a.Role)))
                {
                    string state = account.Active ? "Active" : "Inactive";
                    Card(account.Name, $"{account.Role}  •  {state}", account.Role == "Admin" ? null :
                        account.Active ? "Deactivate" : "Activate", () => Toggle(account), account.Active);
                }
                break;
            case "CUSTOMERS":
                foreach (var c in _customers.Where(c => Match($"{c.Name} {c.Phone} {c.Pets}")))
                    Card(c.Name, $"{c.Phone}\nPets · {c.Pets}");
                break;
            case "ROLES":
                foreach (var role in _roles) Card(role.Key, role.Value);
                break;
            default:
                Card("Staff accounts", $"{_staff.Count(a => !a.Active)} inactive · Review access by role", "Accounts", () => Open("ACCOUNTS"));
                Card("Customer directory", "Look up customer and pet profiles", "Customers", () => Open("CUSTOMERS"));
                Card("Role guide", "Review the five roles in Animal Spa", "Roles", () => Open("ROLES"));
                Cards.Children.Add(Label("RECENT ACTIVITY", 17, true));
                foreach (string entry in _activity.Take(5)) Card(entry, "Local demo");
                break;
        }
        if (Cards.Children.Count == 0) Cards.Children.Add(Label("No results found.", 16));
    }

    private void Toggle(Account account)
    {
        if (account.Role == "Admin") return;
        string verb = account.Active ? "Deactivate" : "Activate";
        if (MessageBox.Show(Window.GetWindow(this), $"{verb} {account.Name} in this demo?", "Admin",
            MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        account.Active = !account.Active;
        _activity.Insert(0, $"{DateTime.Now:HH:mm}  ·  {account.Name} {(account.Active ? "activated" : "deactivated")}");
        Render();
    }
}

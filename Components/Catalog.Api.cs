using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Animal_Spa.Services;
using Animal_Spa.Models;

namespace Animal_Spa.Components;

internal static class CatalogVisuals
{
    internal static string Range(ApiServiceOption o) => (o.MinWeight, o.MaxWeight) switch {
        (null,null) => "Any weight", (null, decimal hi) => $"≤ {hi:G} kg", (decimal lo,null) => $"≥ {lo:G} kg", (decimal lo,decimal hi) => $"{lo:G} – {hi:G} kg" };
    internal static string Price(ApiServiceOption o) => o.UnitPrice.ToString("#,0.##", CultureInfo.GetCultureInfo("vi-VN")) + "đ";
    internal static string Duration(ApiServiceOption[] options) => options.Length == 0 ? "—" : options.Min(o=>o.DurationMinutes)==options.Max(o=>o.DurationMinutes) ? $"{options.Min(o=>o.DurationMinutes)} min" : $"{options.Min(o=>o.DurationMinutes)}–{options.Max(o=>o.DurationMinutes)} min";
    internal static Image Icon(string species, double size) => new() { Width=size, Height=size, Source=new BitmapImage(new Uri("pack://application:,,,/Animal-Spa;component/Asset/animal/"+(species=="DOG"?"DOG.png":species=="CAT"?"CAT.png":"BEAR.png"))), Stretch=Stretch.Uniform };
    internal static TextBlock Label(string value, double size=14) => new() { Text=value, FontSize=size, TextWrapping=TextWrapping.Wrap, TextAlignment=TextAlignment.Center };
    internal static Button Card(Style style, string name, string description, string species) {
        var stack=new StackPanel { VerticalAlignment=VerticalAlignment.Center };
        stack.Children.Add(Icon(species,84)); var title=Label(name,18); title.FontWeight=FontWeights.Bold; title.Margin=new Thickness(0,8,0,4); stack.Children.Add(title); stack.Children.Add(Label(description,13));
        var select=Label("Select"); select.Foreground=Brushes.White; select.FontWeight=FontWeights.Bold;
        stack.Children.Add(new Border { Background=new SolidColorBrush(Color.FromRgb(68,155,224)), CornerRadius=new CornerRadius(5), Padding=new Thickness(9,5,9,5), HorizontalAlignment=HorizontalAlignment.Center, Margin=new Thickness(0,10,0,0), Child=select });
        return new Button { Style=style, Content=stack };
    }
    internal static Button Option(ApiServiceOption o) => new() { Content=$"{o.Species}  |  {Range(o)}\n{Price(o)}  ·  {o.DurationMinutes} min", Background=new SolidColorBrush(Color.FromRgb(171,200,229)), Padding=new Thickness(5), Margin=new Thickness(2), MinHeight=55, FontSize=13 };
}
public partial class CATEGORY
{
    public event Action<ApiCategory>? RemoteCategorySelected;
    public void LoadApiCategories(ApiCategory[] categories) {
        CatalogCards.Children.Clear(); NextButton.IsEnabled=false;
        foreach(var c in categories) { var card=CatalogVisuals.Card((Style)Resources["Card"], c.Name,c.Description??"", "DOG"); card.Click+=(_,_)=>RemoteCategorySelected?.Invoke(c); CatalogCards.Children.Add(card); }
        if(categories.Length==0) CatalogCards.Children.Add(CatalogVisuals.Label("No active categories"));
    }
}
public partial class SERVICE_LIST
{
    public event Action<ApiService>? RemoteServiceSelected;
    public void LoadApiServices(ApiCategory category, ApiService[] services, IReadOnlyDictionary<long,ApiServiceOption[]> options) {
        LoadApiServiceCards(category.Name,services,options);
    }
    public void LoadApiServiceCards(string categoryName, ApiService[] services, IReadOnlyDictionary<long,ApiServiceOption[]> options) {
        CategoryNameText.Text=categoryName; CatalogCards.Children.Clear(); NextButton.IsEnabled=false;
        foreach(var s in services) { var card=CatalogVisuals.Card((Style)Resources["Card"],s.ServiceName,CatalogVisuals.Duration(options[s.Id]),"CAT"); card.Tag=s.ServiceName; card.Click+=(_,_)=>RemoteServiceSelected?.Invoke(s); CatalogCards.Children.Add(card); }
        if(services.Length==0 && !_directBrowse) CatalogCards.Children.Add(CatalogVisuals.Label("No active services"));
        ServiceSearch_Changed(this,null!);
    }
}
public partial class SERVICE_DETAIL
{
    public void LoadApiService(ApiService service, ApiServiceOption[] options) {
        ServiceNameText.Text=service.ServiceName; DescriptionText.Text=service.Description??""; DurationText.Text=CatalogVisuals.Duration(options);
        ResetSelection(); LegacyPrices.Visibility=Visibility.Collapsed; RemotePrices.Visibility=Visibility.Visible; RemotePrices.Children.Clear(); ChooseButton.Visibility=Visibility.Collapsed;
        foreach(var o in options) { var b=CatalogVisuals.Option(o); b.Click+=(_,_)=>{ AnimalTypeText.Text=o.Species; WeightText.Text=CatalogVisuals.Range(o); PriceText.Text=CatalogVisuals.Price(o); SelectedAnimalIcon.Source=CatalogVisuals.Icon(o.Species,48).Source; }; RemotePrices.Children.Add(b); }
        if(options.Length==0) RemotePrices.Children.Add(CatalogVisuals.Label("No active service options"));
    }
}
public partial class SELECT_SERVICE_OPTION
{
    public void LoadApiService(ApiService service, ApiServiceOption[] options, PetDetailItem selectedPet, long existingOptionId=0) {
        chosen=null; selected=null; pet=selectedPet; AddButton.IsEnabled=false; ServiceName.Text=service.ServiceName; PetName.Text=pet.Name+" / "+pet.Type; WeightLabel.Text="—"; Summary.Text="Selected: —"; PriceLabel.Text=""; PetIcon.Source=CatalogVisuals.Icon(pet.Type,84).Source; LegacyPriceHeader.Visibility=Visibility.Collapsed; PriceRows.Children.Clear();
        bool valid=decimal.TryParse(pet.Weight,NumberStyles.Number,CultureInfo.InvariantCulture,out var weight) && weight>0;
        foreach(var o in options.Where(o=>string.Equals(o.Species,pet.Type,StringComparison.OrdinalIgnoreCase))) {
            var b=CatalogVisuals.Option(o); b.IsEnabled=(o.MinWeight==null && o.MaxWeight==null) || (valid && (o.MinWeight==null || weight>=o.MinWeight.Value) && (o.MaxWeight==null || weight<=o.MaxWeight.Value));
            b.Click+=(_,_)=>{ if(selected!=null) selected.BorderBrush=Brushes.Transparent; selected=b; b.BorderBrush=Brushes.DodgerBlue; b.BorderThickness=new Thickness(3); WeightLabel.Text=CatalogVisuals.Range(o); Summary.Text="Selected: "+o.Species+" / "+WeightLabel.Text; PriceLabel.Text=CatalogVisuals.Price(o); chosen=new BookingServiceItem { ServiceId=service.Id, ServiceOptionId=o.Id, ServiceName=service.ServiceName, Description=service.Description??"", Duration=$"{o.DurationMinutes} min", AnimalType=o.Species, Weight=WeightLabel.Text, PriceText=PriceLabel.Text, PriceValue=o.UnitPrice }; AddButton.IsEnabled=true; }; PriceRows.Children.Add(b); if(b.IsEnabled && o.Id==existingOptionId)b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }
        if(PriceRows.Children.Count==0) PriceRows.Children.Add(CatalogVisuals.Label("No options for this pet"));
    }
}

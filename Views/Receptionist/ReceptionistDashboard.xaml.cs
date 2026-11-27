using System;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Animal_Spa.Models;
using Animal_Spa.Services;

namespace Animal_Spa.Views.Receptionist
{
    /// <summary>
    /// Shell dành cho lễ tân: dùng lại các component có thật và không hiển thị
    /// CHOOSE_ROOM_STAFF nếu chưa được gọi từ một booking cụ thể.
    /// </summary>
    public partial class ReceptionistDashboard : UserControl
    {
        private long? _activeBookingId;
        private bool _bookingMode;
        private PetDetailItem? _selectedPet;
        private int _selectedPetCustomerId;
        private const string DefaultHeader = "Chọn chức năng ở menu bên trái để bắt đầu.";
        private static readonly Brush ActiveBackground = new SolidColorBrush(Color.FromRgb(64, 151, 211));
        private static readonly Brush NormalBackground = Brushes.Transparent;

        public ReceptionistDashboard()
        {
            InitializeComponent();
            if (DesignerProperties.GetIsInDesignMode(this)) return;

            CustomerList.ViewDetailRequested += ShowCustomerDetail;
            CustomerList.AddCustomerRequested += ShowAddCustomer;
            AddCustomer.CancelRequested += HideAddCustomer;
            CustomerDetail.AddPetRequested += ShowAddPet;
            CustomerDetail.EditCustomerRequested += ShowEditCustomer;
            CustomerDetail.PetRequested += ShowEditPet;
            CustomerDetail.DeactivateCustomerRequested += ShowDeactivateCustomer;
            AddPet.DeactivatePetRequested += ShowDeactivatePet;
            AddPet.CancelRequested += HideAddPet;

            Category.CategorySelected += ShowServiceCategory;
            Category.BackRequested += () => Navigate("home");
            Service.BackRequested += () => BackToCategories_Click(this, new RoutedEventArgs());
            Service.ServiceSelected += ShowServiceDetail;
            ServiceDetail.ServiceChosen += AddServiceToBooking;
            ServiceDetail.CloseRequested += HideServiceDetail;

            Booking.SaveRequested += CreateBookingFromCart;
            Booking.AddServiceRequested += SelectPetBeforeServices;
            Booking.AssignSessionRequested += ShowRoomStaff;
            RoomStaff.CancelRequested += ReturnToBooking;
            RoomStaff.Confirmed += FinishSession;
            BookingList.ViewRequested += ShowBookingDetail;
            BookingDetail.BackRequested += () => OpenBookingManagement_Click(this,new RoutedEventArgs());
            BookingDetail.ActionRequested += HandleBookingAction;
            Availability.DetailRequested += item => { Availability.Visibility=Visibility.Collapsed; if(item.IsStaff){StaffDetail.LoadResource(item);StaffDetail.Visibility=Visibility.Visible;}else{RoomDetail.LoadResource(item);RoomDetail.Visibility=Visibility.Visible;} };
            RoomDetail.BackRequested += BackToAvailability;
            StaffDetail.BackRequested += BackToAvailability;
            SessionGroups.ViewRequested += ShowSessionGroupPreview;
            SessionGroupDetail.BackRequested += () => { if(_groupFromBooking) ShowBookingDetail(_groupId); else ShowSessionGroupList(); };
            SessionGroupDetail.SessionRequested += ShowSessionDetail;
            SessionDetail.BackRequested += () => ShowGroup(_groupId);
            Navigate("home");
        }

        private void Navigate_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button { Tag: string page }) return;
            // Clicking a main menu item should open its first screen, not a hidden child view.
            switch (page)
            {
                case "customers": OpenCustomers_Click(sender, e); break;
                case "services": _bookingMode = false; BackToCategories_Click(sender,e); break;
                case "bookings" when RoomStaff.Visibility == Visibility.Visible:
                    ReturnToBooking(); break;
                case "sessiongroups": ShowSessionGroupList(); break;
                case "bookinglist": OpenBookingManagement_Click(sender,e); break;
                case "resources": BackToAvailability(); Availability.Refresh(); Navigate("resources"); break;
                case "bookings": BookingDetail.Visibility=Visibility.Collapsed; BookingList.Visibility=Visibility.Collapsed; Booking.Visibility=Visibility.Visible; Booking.ShowCreateTab(); Navigate("bookings"); break;
                default: Navigate(page); break;
            }
        }

        private void Navigate(string page)
        {
            HomeSection.Visibility = Visibility.Collapsed;
            CustomersSection.Visibility = Visibility.Collapsed;
            PetsSection.Visibility = Visibility.Collapsed;
            ServicesSection.Visibility = Visibility.Collapsed;
            BookingsSection.Visibility = Visibility.Collapsed;
            ResourcesSection.Visibility = Visibility.Collapsed;
            ReportsSection.Visibility = Visibility.Collapsed;
            SessionGroupsSection.Visibility = Visibility.Collapsed;

            (StackPanel section, Button nav, string title, string description) target = page switch
            {
                "customers" => (CustomersSection, CustomersNavButton, "Khách hàng", "Danh sách, chi tiết, thêm khách hàng và thú cưng (dữ liệu mẫu)."),
                "pets" => (PetsSection, PetsNavButton, "Thú cưng", "Chưa có danh sách thú cưng độc lập."),
                "services" => (ServicesSection, ServicesNavButton, "Danh mục và dịch vụ", "Chọn danh mục → xem dịch vụ → xem chi tiết."),
                "bookings" => (BookingsSection, BookingsNavButton, "Booking & Service Session", "Tạo lịch hẹn, xác nhận/hủy booking và phân công ca dịch vụ."),
                "resources" => (ResourcesSection, ResourcesNavButton, "Phòng & nhân viên", "Read-only room and staff availability."),
                "sessiongroups" => (SessionGroupsSection, SessionGroupsNavButton, "Session Group", "Monitor and manage service sessions."),
                "reports" => (ReportsSection, ReportsNavButton, "Báo cáo", "Chưa có component báo cáo."),
                _ => (HomeSection, HomeNavButton, "Tổng quan lễ tân", DefaultHeader),
            };

            target.section.Visibility = Visibility.Visible;
            PageTitle.Text = target.title;
            PageDescription.Text = target.description;
            foreach (Button b in new[] { HomeNavButton, CustomersNavButton, PetsNavButton,
                       ServicesNavButton, BookingsNavButton, ResourcesNavButton, ReportsNavButton, SessionGroupsNavButton })
            {
                b.Background = b == target.nav ? ActiveBackground : NormalBackground;
                b.Foreground = Brushes.White;
            }
            ScrollTop();
        }

        private void ScrollTop() => Dispatcher.BeginInvoke(
            new Action(() => ContentScroll.ScrollToTop()), DispatcherPriority.Loaded);

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            new LoginViews().Show();
            Window.GetWindow(this)?.Close();
        }

        private void OpenCustomers_Click(object sender, RoutedEventArgs e)
        {
            CustomerList.Visibility = Visibility.Visible;
            CustomerDetail.Visibility = Visibility.Collapsed;
            AddCustomer.Visibility = Visibility.Collapsed;
            AddPet.Visibility = Visibility.Collapsed;
            Navigate("customers");
        }

        private void ShowAddCustomer()
        {
            AddCustomer.PrepareForAdd();
            CustomerList.Visibility = Visibility.Collapsed;
            CustomerDetail.Visibility = Visibility.Collapsed;
            AddPet.Visibility = Visibility.Collapsed;
            AddCustomer.Visibility = Visibility.Visible;
            Navigate("customers");
        }

        private void HideAddCustomer()
        {
            if (AddCustomer.Mode == "EDIT" && CustomerDetail.CurrentCustomerId is int id) ShowCustomerDetail(id);
            else OpenCustomers_Click(this, new RoutedEventArgs());
        }
        private void ShowEditCustomer(Animal_Spa.Models.CustomerDetailItem customer)
        {
            ShowAddCustomer();
            AddCustomer.LoadCustomer(customer, false);
        }
        private void ShowEditPet(Animal_Spa.Models.PetDetailItem pet)
        {
            if (CustomerDetail.CurrentCustomerId is int id)
            {
                ShowAddPet(id);
                AddPet.LoadPet(id, pet, false);
                AddPet.EnableDeactivation(!Animal_Spa.Common.ProfileStatusDemo.IsPetInactive(pet.Id));
            }
        }

        private Window CreateDeactivateWindow(UserControl content)
        {
            var window = new Window
            {
                Owner = Window.GetWindow(this), Content = content, Width = 490, Height = 295,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize,
                AllowsTransparency = true, Background = Brushes.Transparent, ShowInTaskbar = false
            };
            window.PreviewKeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Escape) { e.Handled = true; window.Close(); } };
            return window;
        }

        private void ShowDeactivateCustomer(CustomerDetailItem customer)
        {
            if (Animal_Spa.Common.ProfileStatusDemo.IsCustomerInactive(customer.Id)) return;
            var dialog = new Animal_Spa.Components.DEACTIVATE_CUSTOMER();
            dialog.LoadProfile(customer.Name);
            var window = CreateDeactivateWindow(dialog);
            dialog.CancelRequested += () => window.Close();
            dialog.ConfirmRequested += () => window.DialogResult = true;
            if (window.ShowDialog() != true) return;
            Animal_Spa.Common.ProfileStatusDemo.DeactivateCustomer(customer.Id);
            ShowCustomerDetail(customer.Id);
        }

        private void ShowDeactivatePet(PetDetailItem pet)
        {
            if (CustomerDetail.CurrentCustomerId is not int id || Animal_Spa.Common.ProfileStatusDemo.IsPetInactive(pet.Id)) return;
            var dialog = new Animal_Spa.Components.DEACTIVATE_PET();
            dialog.LoadProfile(pet.Name);
            var window = CreateDeactivateWindow(dialog);
            dialog.CancelRequested += () => window.Close();
            dialog.ConfirmRequested += () => window.DialogResult = true;
            if (window.ShowDialog() != true) return;
            Animal_Spa.Common.ProfileStatusDemo.DeactivatePet(pet.Id);
            ShowCustomerDetail(id);
        }

        private void ShowCustomerDetail(int customerId)
        {
            CustomerDetail.LoadCustomer(customerId);
            if (Booking.BookingItems.Count == 0 && Booking.SelectedCustomerId != customerId)
            {
                _selectedPet = null;
                Booking.ClearSchedule();
            }
            if (Booking.BookingItems.Count == 0) Booking.SetCustomer(customerId, CustomerDetail.CurrentCustomerName);
            CustomerList.Visibility = Visibility.Collapsed;
            AddCustomer.Visibility = Visibility.Collapsed;
            AddPet.Visibility = Visibility.Collapsed;
            CustomerDetail.Visibility = Visibility.Visible;
            Navigate("customers");
        }

        private void ShowAddPet(int customerId)
        {
            AddPet.PrepareForCustomer(customerId);
            CustomerList.Visibility = Visibility.Collapsed;
            CustomerDetail.Visibility = Visibility.Collapsed;
            AddCustomer.Visibility = Visibility.Collapsed;
            AddPet.Visibility = Visibility.Visible;
            Navigate("customers");
        }

        private void HideAddPet()
        {
            AddPet.Visibility = Visibility.Collapsed;
            CustomerDetail.Visibility = Visibility.Visible;
            Navigate("customers");
        }

        private bool HasValidPet() => _selectedPet != null && _selectedPetCustomerId == Booking.SelectedCustomerId &&
            !Animal_Spa.Common.ProfileStatusDemo.IsPetInactive(_selectedPet.Id) &&
            !Animal_Spa.Common.ProfileStatusDemo.IsCustomerInactive(_selectedPetCustomerId);

        private void SelectPetBeforeServices()
        {
            _bookingMode = true;
            if (Booking.BookingItems.Count > 0)
            {
                if (HasValidPet()) BackToCategories_Click(this, new RoutedEventArgs());
                else MessageBox.Show("The selected profile is inactive. Cancel the draft before continuing.");
                return;
            }
            var picker = new Animal_Spa.Components.SELECT_CUSTOMER();
            picker.LoadCustomers(CustomerList.Customers);
            var customerWindow = CreateDeactivateWindow(picker); customerWindow.Width=1050; customerWindow.Height=640;
            CustomerListItem? selectedCustomer=null;
            picker.CancelRequested += () => customerWindow.Close();
            picker.CustomerSelected += c => { selectedCustomer=c; customerWindow.DialogResult=true; };
            if(customerWindow.ShowDialog()!=true || selectedCustomer==null) return;
            var customer = Animal_Spa.Components.CUSTOMER_DETAIL.BuildMockCustomer(selectedCustomer.Id);
            var dialog = new Animal_Spa.Components.SELECT_PET();
            dialog.LoadCustomer(customer);
            var window = CreateDeactivateWindow(dialog);
            window.Width = 850; window.Height = 480;
            PetDetailItem? chosen = null;
            dialog.CancelRequested += () => window.Close();
            dialog.ConfirmRequested += pet => { chosen = pet; window.DialogResult = true; };
            if (window.ShowDialog() != true || chosen == null) return;
            Booking.SetCustomer(customer.Id, customer.Name);
            _selectedPet = chosen;
            _selectedPetCustomerId = customer.Id;
            Booking.SetPet(chosen);
            BackToCategories_Click(this, new RoutedEventArgs());
        }

        private void BackToCategories_Click(object sender, RoutedEventArgs e)
        {
            Category.Visibility = Visibility.Visible;
            ServiceResults.Visibility = Visibility.Collapsed;
            ServiceDetails.Visibility = Visibility.Collapsed;
            Navigate("services");
        }

        private void BackToServices_Click(object sender, RoutedEventArgs e) => HideServiceDetail();

        private void ShowServiceCategory(string category)
        {
            Service.LoadCategory(category);
            Category.Visibility = Visibility.Collapsed;
            ServiceResults.Visibility = Visibility.Visible;
            ServiceDetails.Visibility = Visibility.Collapsed;
            Navigate("services");
        }

        private void ShowServiceDetail(string name, string description, string duration)
        {
            if (_bookingMode) {
                if (!HasValidPet()) { SelectPetBeforeServices(); return; }
                var option = new Animal_Spa.Components.SELECT_SERVICE_OPTION();
                option.LoadService(name, description, duration, _selectedPet!, ServiceDetail.GetPricing(name));
                var window=CreateDeactivateWindow(option); window.Width=880; window.Height=780;
                BookingServiceItem? picked=null;
                option.BackRequested += () => window.Close();
                option.ServiceChosen += item => {picked=item;window.DialogResult=true;};
                if(window.ShowDialog()==true && picked!=null) AddServiceToBooking(picked);
                return;
            }
            ServiceDetail.SetCustomerBrowseMode();
            ServiceDetail.LoadService(name, description, duration);
            Category.Visibility = Visibility.Collapsed;
            ServiceResults.Visibility = Visibility.Collapsed;
            ServiceDetails.Visibility = Visibility.Visible;
            Navigate("services");
        }

        private void HideServiceDetail()
        {
            Category.Visibility = Visibility.Collapsed;
            ServiceResults.Visibility = Visibility.Visible;
            ServiceDetails.Visibility = Visibility.Collapsed;
            Navigate("services");
        }

        private void AddServiceToBooking(BookingServiceItem item)
        {
            if (!HasValidPet()) { SelectPetBeforeServices(); return; }
            if (!string.Equals(item.AnimalType, _selectedPet!.Type, StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show("Choose a pricing option matching the selected pet species.");
                return;
            }
            BookingDetail.Visibility = Visibility.Collapsed;
            BookingList.Visibility = Visibility.Collapsed;
            Booking.AddService(item);
            Booking.ShowCreateTab();
            RoomStaff.Visibility = Visibility.Collapsed;
            Booking.Visibility = Visibility.Visible;
            Navigate("bookings");
        }

        private void OpenBookingManagement_Click(object sender, RoutedEventArgs e)
        {
            Booking.Visibility = Visibility.Collapsed;
            RoomStaff.Visibility = Visibility.Collapsed;
            BookingDetail.Visibility = Visibility.Collapsed;
            BookingList.Visibility = Visibility.Visible;
            BookingList.Refresh();
            Navigate("bookings");
        }

        private void CreateBookingFromCart()
        {
            if (Booking.BookingItems.Count == 0) return;
            if (!HasValidPet()) { MessageBox.Show("Select an active registered pet before saving."); return; }
            if (!Booking.TryGetSchedule(out string pet, out DateTimeOffset start,
                    out string note, out string error))
            {
                MessageBox.Show(error, "Thông tin lịch hẹn chưa hợp lệ",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            try
            {
                var services = Booking.BookingItems.Select(item => new BookingLine
                {
                    ServiceName = item.ServiceName,
                    DurationMinutes = ParseDuration(item.Duration),
                    UnitPrice = item.PriceValue, AnimalType = item.AnimalType, WeightRange = item.Weight
                }).ToList();
                ReceptionistBooking created = BookingWorkflowStore.Current.AddBooking(
                    Booking.SelectedCustomerId, Booking.SelectedCustomerName,
                    pet, start, services, note, Booking.ContactPhone, _selectedPet!.Id, _selectedPet.Type);

                Booking.ClearBooking();
                Booking.ClearSchedule();
                _selectedPet = null;
                Booking.ShowCreateTab();
                var result = new Animal_Spa.Components.BOOKING_RESULT();
                result.LoadBooking(created);
                var resultWindow = CreateDeactivateWindow(result); resultWindow.Width=600; resultWindow.Height=440;
                result.CloseRequested += () => resultWindow.Close();
                result.ViewRequested += id => { resultWindow.DialogResult=true; ShowBookingDetail(id); };
                resultWindow.ShowDialog();
            }
            catch (Exception ex) when (ex is BookingWorkflowException ||
                ex is IOException || ex is UnauthorizedAccessException)
            {
                MessageBox.Show(ex.Message, "Không thể tạo booking",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BackToAvailability(){ RoomDetail.Visibility=Visibility.Collapsed; StaffDetail.Visibility=Visibility.Collapsed; Availability.Visibility=Visibility.Visible; }

        private void ShowRoomStaff(long bookingId)
        {
            try
            {
                // Prepare first: a failure must not hide BOOKING.
                RoomStaff.PrepareBooking(bookingId);
                _activeBookingId = bookingId;
                Booking.Visibility = Visibility.Collapsed;
                BookingDetail.Visibility = Visibility.Collapsed;
                BookingList.Visibility = Visibility.Collapsed;
                RoomStaff.Visibility = Visibility.Visible;
                Navigate("bookings");
            }
            catch (Exception ex) when (ex is BookingWorkflowException ||
                ex is IOException || ex is UnauthorizedAccessException)
            {
                MessageBox.Show(ex.Message, "Không mở được ROOM & STAFF",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ReturnToBooking()
        {
            var id=_activeBookingId; _activeBookingId=null;
            if(id.HasValue) ShowBookingDetail(id.Value); else OpenBookingManagement_Click(this,new RoutedEventArgs());
        }

        private void FinishSession(long bookingId)
        {
            _activeBookingId=null; ShowBookingDetail(bookingId);
        }

        private void ShowBookingDetail(long id)
        {
            try {
                var store=BookingWorkflowStore.Current;
                BookingDetail.LoadBooking(store.GetBooking(id),store.GetSessions().Any(session=>session.BookingId==id));
                Booking.Visibility=BookingList.Visibility=RoomStaff.Visibility=Visibility.Collapsed;
                BookingDetail.Visibility=Visibility.Visible; Navigate("bookings");
            } catch(Exception ex) { MessageBox.Show(ex.Message); }
        }

        private void HandleBookingAction(long id,string action)
        {
            try {
                var store=BookingWorkflowStore.Current; var b=store.GetBooking(id);
                if(action=="group") { _groupFromBooking=true; ShowGroup(id); return; }
                if(action=="assign") { ShowRoomStaff(id); return; }
                if(b.Status!=BookingStatuses.Pending) return;
                if(action=="checkin") {
                    var dialog=new Animal_Spa.Components.CHECK_IN_DIALOG();dialog.LoadBooking(b);var w=CreateDeactivateWindow(dialog);
                    dialog.CancelRequested+=()=>w.Close();dialog.ConfirmRequested+=()=>w.DialogResult=true;
                    if(w.ShowDialog()==true) store.Confirm(id);
                } else if(action=="cancel") {
                    var dialog=new Animal_Spa.Components.CANCEL_BOOKING_DIALOG();dialog.LoadBooking(b);var w=CreateDeactivateWindow(dialog);
                    dialog.CancelRequested+=()=>w.Close();dialog.ConfirmRequested+=()=>w.DialogResult=true;
                    if(w.ShowDialog()==true) store.Cancel(id);
                } else if(action=="edit") EditBookingFields(b);
                else if(action=="services") EditBookingServices(b);
                ShowBookingDetail(id);
            } catch(Exception ex) { MessageBox.Show(ex.Message,"Booking",MessageBoxButton.OK,MessageBoxImage.Warning); }
        }

        private long _groupId;
        private bool _groupFromBooking;
        private void ShowSessionGroupList(){
            _groupFromBooking=false; SessionGroupDetail.Visibility=SessionDetail.Visibility=Visibility.Collapsed;
            SessionGroups.Visibility=Visibility.Visible; Navigate("sessiongroups"); SessionGroups.Refresh();
        }
        private void ShowSessionGroupPreview(long id){_groupFromBooking=false;ShowGroup(id);}
        private void ShowGroup(long id){
            try { SessionGroupDetail.LoadGroup(id);_groupId=id;SessionGroups.Visibility=SessionDetail.Visibility=Visibility.Collapsed;SessionGroupDetail.Visibility=Visibility.Visible;Navigate("sessiongroups"); }
            catch(Exception ex){MessageBox.Show(ex.Message);}
        }
        private void ShowSessionDetail(long id){
            try { SessionDetail.LoadSession(id);SessionGroupDetail.Visibility=SessionGroups.Visibility=Visibility.Collapsed;SessionDetail.Visibility=Visibility.Visible;ScrollTop(); }
            catch(Exception ex){MessageBox.Show(ex.Message);}
        }

        private void EditBookingFields(ReceptionistBooking b)
        {
            var panel=new StackPanel{Margin=new Thickness(20)};
            panel.Children.Add(new TextBlock{Text="EDIT BOOKING — #"+b.BookingCode,FontSize=24,FontWeight=FontWeights.Bold});
            panel.Children.Add(new TextBlock{Text=b.CustomerName+" / "+b.PetName,Margin=new Thickness(0,8,0,12)});
            var date=new DatePicker{SelectedDate=b.BookingTime.LocalDateTime.Date};
            var time=new TextBox{Text=b.BookingTime.LocalDateTime.ToString("HH:mm")};var phone=new TextBox{Text=b.ContactPhone};var note=new TextBox{Text=b.Note,AcceptsReturn=true,MinHeight=70,TextWrapping=TextWrapping.Wrap};
            foreach(var pair in new (string,Control)[]{("Booking date",date),("Start time (HH:mm)",time),("Contact phone",phone),("Booking notes",note)}) { panel.Children.Add(new TextBlock{Text=pair.Item1,Margin=new Thickness(0,8,0,2)});panel.Children.Add(pair.Item2); }
            var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,16,0,0)};panel.Children.Add(buttons);
            var cancel=new Button{Content="Cancel",Margin=new Thickness(4)};var save=new Button{Content="Save Changes",Margin=new Thickness(4)};buttons.Children.Add(cancel);buttons.Children.Add(save);
            var w=new Window{Owner=Window.GetWindow(this),Title="Edit Booking",Width=540,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner,Content=panel};
            cancel.Click+=(_,_)=>w.Close();save.Click+=(_,_)=>{try{if(!date.SelectedDate.HasValue||!TimeSpan.TryParseExact(time.Text.Trim(),@"hh\:mm",System.Globalization.CultureInfo.InvariantCulture,out var t))throw new BookingWorkflowException("Enter a valid date and HH:mm.");var start=new DateTimeOffset(DateTime.SpecifyKind(date.SelectedDate.Value.Date+t,DateTimeKind.Local));BookingWorkflowStore.Current.UpdatePending(b.Id,start,phone.Text,note.Text);w.DialogResult=true;}catch(Exception ex){MessageBox.Show(ex.Message);}};w.ShowDialog();
        }

        private void EditBookingServices(ReceptionistBooking b)
        {
            var draft=b.Services.ToList();var panel=new StackPanel{Margin=new Thickness(18)};panel.Children.Add(new TextBlock{Text="EDIT SERVICES — #"+b.BookingCode,FontSize=24,FontWeight=FontWeights.Bold});panel.Children.Add(new TextBlock{Text=b.CustomerName+" / "+b.PetName});
            var rows=new StackPanel{Margin=new Thickness(0,12,0,12)};panel.Children.Add(new ScrollViewer{Content=rows,MaxHeight=310,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});var total=new TextBlock{FontWeight=FontWeights.Bold};panel.Children.Add(total);
            var add=new Button{Content="+ Add Service",Margin=new Thickness(0,10,0,0)};panel.Children.Add(add);var save=new Button{Content="Save Changes",Margin=new Thickness(0,10,0,0)};var cancel=new Button{Content="Cancel",Margin=new Thickness(0,6,0,0)};panel.Children.Add(save);panel.Children.Add(cancel);
            var w=new Window{Owner=Window.GetWindow(this),Title="Edit Services",Width=620,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner,Content=panel};
            void Render(){rows.Children.Clear();foreach(var line in draft){var row=new DockPanel{Margin=new Thickness(0,4,0,4)};var remove=new Button{Content="Remove"};DockPanel.SetDock(remove,Dock.Right);row.Children.Add(remove);remove.Click+=(_,_)=>{draft.Remove(line);Render();};row.Children.Add(new TextBlock{Text=line.ServiceName+" · "+line.UnitPrice.ToString("N0")+"đ",TextWrapping=TextWrapping.Wrap});rows.Children.Add(row);}total.Text="Estimated total: "+draft.Sum(l=>l.UnitPrice).ToString("N0")+"đ";save.IsEnabled=draft.Count>0;}
            var customer=Animal_Spa.Components.CUSTOMER_DETAIL.BuildMockCustomer((int)b.CustomerId);
            var pet=b.PetId.HasValue?customer.Pets.FirstOrDefault(p=>p.Id==b.PetId.Value):null;
            add.IsEnabled=pet!=null&&!Animal_Spa.Common.ProfileStatusDemo.IsPetInactive(pet.Id)&&!Animal_Spa.Common.ProfileStatusDemo.IsCustomerInactive(customer.Id);add.ToolTip=add.IsEnabled?null:"Legacy or inactive pet — cannot add services without a verified pet ID.";
            add.Click+=(_,_)=>{var picked=PickServiceForEdit(w,pet!);if(picked!=null){draft.Add(new BookingLine{ServiceName=picked.ServiceName,DurationMinutes=ParseDuration(picked.Duration),UnitPrice=picked.PriceValue,AnimalType=picked.AnimalType,WeightRange=picked.Weight});Render();}};
            cancel.Click+=(_,_)=>w.Close();save.Click+=(_,_)=>{try{BookingWorkflowStore.Current.UpdatePending(b.Id,services:draft);w.DialogResult=true;}catch(Exception ex){MessageBox.Show(ex.Message);}};Render();w.ShowDialog();
        }

        private BookingServiceItem? PickServiceForEdit(Window owner,PetDetailItem pet)
        {
            var category=new Animal_Spa.Components.CATEGORY();category.SetCustomerMode();var list=new Animal_Spa.Components.SERVICE_LIST();list.SetCustomerMode();var option=new Animal_Spa.Components.SELECT_SERVICE_OPTION();
            var w=new Window{Owner=owner,Title="Select Service",Width=850,Height=780,WindowStartupLocation=WindowStartupLocation.CenterOwner};BookingServiceItem? picked=null;
            void Show(UserControl control){w.Content=new ScrollViewer{Content=control,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};}
            // Detach the previous control from its scroll viewer before reusing it.
            void Switch(UserControl control){if(w.Content is ScrollViewer old)old.Content=null;Show(control);}
            category.BackRequested+=()=>w.Close();category.CategorySelected+=name=>{list.LoadCategory(name);Switch(list);};list.BackRequested+=()=>Switch(category);
            list.ServiceSelected+=(name,description,duration)=>{option.LoadService(name,description,duration,pet,ServiceDetail.GetPricing(name));Switch(option);};option.BackRequested+=()=>Switch(list);option.ServiceChosen+=item=>{picked=item;w.DialogResult=true;};Show(category);return w.ShowDialog()==true?picked:null;
        }

        private static int ParseDuration(string text)
        {
            var match = System.Text.RegularExpressions.Regex.Match(
                text ?? "", @"^\s*(\d+)\s*mins?\s*$",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (!match.Success || !int.TryParse(match.Groups[1].Value, out int minutes) || minutes <= 0)
                throw new BookingWorkflowException($"Thời lượng dịch vụ không hợp lệ: {text}");
            return minutes;
        }
    }
}

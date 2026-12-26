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
        private ReceptionistBooking? _editing;
        private Animal_Spa.Components.BOOKING? _editForm;
        private BookingServiceItem? _editLine;
        private PetDetailItem? EditPet() => _editing is { PetId: int id } b && !Animal_Spa.Common.ProfileStatusDemo.IsCustomerInactive((int)b.CustomerId) && !Animal_Spa.Common.ProfileStatusDemo.IsPetInactive(id) ? Animal_Spa.Components.CUSTOMER_DETAIL.BuildMockCustomer((int)b.CustomerId).Pets.FirstOrDefault(p=>p.Id==id) : null;
        private void EndEdit() { _editing=null; _editForm=null; _editLine=null; BookingEditHost.Content=null; BookingEditHost.Visibility=Visibility.Collapsed; }

        private PetDetailItem? _selectedPet;
        private int _selectedPetCustomerId;
        private CustomerDetailItem? _pickerCustomer;
        private static readonly Brush ActiveBackground = new SolidColorBrush(Color.FromRgb(64, 151, 211));
        private static readonly Brush NormalBackground = new SolidColorBrush(Color.FromRgb(171, 200, 229));

        private PetSpaApi? _api;
        private CatalogFlow? _catalog;
        public ReceptionistDashboard() : this(null, null) { }
        public ReceptionistDashboard(PetSpaApi? api, ApiCustomer[]? customers)
        {
            InitializeComponent();
            if (DesignerProperties.GetIsInDesignMode(this)) return;

            _api = api;
            SetBookingCustomer(null);
            if (api != null)
            {
                CustomerList.LoadApiCustomers(api.Session.User.FullName, (customers ?? Array.Empty<ApiCustomer>()).Where(c=>c.Status=="ACTIVE").Select(c=>new CustomerListItem{Id=checked((int)c.Id),Name=c.FullName,Phone=c.Phone,PetCount=c.Pets?.Length ?? 0}));
                CustomerList.ViewDetailRequested += id => LeaveCustomerEdit(() => OpenCustomerFromList(id));
                CustomerDirectory.CustomerSelected += c => LeaveCustomerEdit(() => ShowRemoteCustomer(c.Id));
                CustomerDirectory.CancelRequested += () => Navigate("home");
                AddCustomer.UseApiMode(); AddPet.UseApiMode();
                CustomerDetail.ViewCustomerRequested += c => LeaveCustomerEdit(() => ShowRemoteCustomerForm(c));
                CustomerDetail.EditCustomerRequested += c => LeaveCustomerEdit(() => ShowRemoteCustomerForm(c));
                CustomerDetail.PetRequested += p => LeaveCustomerEdit(() => { if(CustomerDetail.CurrentCustomerId is int id) { AddPet.LoadPet(id,p,p.IsInactive); AddPet.EnableDeactivation(!p.IsInactive); AddCustomer.Visibility=Visibility.Collapsed; AddPet.Visibility=Visibility.Visible; } });
                AddCustomer.UseCompactLayout(); AddPet.UseCompactLayout();
                CustomerList.AddCustomerRequested += () => LeaveCustomerEdit(() => StartAddingCustomer(() => { AddCustomer.PrepareForAdd(); CustomerDirectory.Visibility=CustomerDetail.Visibility=AddPet.Visibility=Visibility.Collapsed; AddCustomer.Visibility=Visibility.Visible; Navigate("customers"); }));
                CustomerDetail.AddPetRequested += id => LeaveCustomerEdit(() => { AddPet.PrepareForCustomer(id); AddCustomer.Visibility=Visibility.Collapsed; AddPet.Visibility=Visibility.Visible; });
                AddCustomer.SaveRequested += c => ConfirmCustomerSave(c);
                AddPet.SaveRequested += ConfirmPetSave;
                AddCustomer.DeactivateRequested += c => { var d=new Animal_Spa.Components.DEACTIVATE_CUSTOMER(); d.LoadProfile(c.Name); ShowRemoteConfirm(d, back => d.CancelRequested += back, confirm => d.ConfirmRequested += confirm, async () => { await api.DeactivateCustomerAsync(c.Id); return 0L; }); };
                AddPet.DeactivatePetRequested += p => { if(CustomerDetail.CurrentCustomerId is int id) { var d=new Animal_Spa.Components.DEACTIVATE_PET(); d.LoadProfile(p.Name); ShowRemoteConfirm(d, back => d.CancelRequested += back, confirm => d.ConfirmRequested += confirm, async () => { await api.DeactivatePetAsync(p.Id); return id; }); } };

                AddCustomer.CancelRequested += () => AddCustomer.Visibility=Visibility.Collapsed;
                AddPet.CancelRequested += () => AddPet.Visibility=Visibility.Collapsed;
                Category.SetCustomerMode(); Service.SetCustomerMode();
                _catalog=new CatalogFlow(api,Category,Service,ServiceDetail,
                    ()=>{Category.Visibility=Visibility.Visible; ServiceResults.Visibility=ServiceDetails.Visibility=SelectOption.Visibility=Visibility.Collapsed; Navigate("services");},
                    ()=>{Category.Visibility=ServiceDetails.Visibility=SelectOption.Visibility=Visibility.Collapsed; ServiceResults.Visibility=Visibility.Visible; Navigate("services");},
                    ()=>{Category.Visibility=ServiceResults.Visibility=SelectOption.Visibility=Visibility.Collapsed; ServiceDetails.Visibility=Visibility.Visible; Navigate("services");});
                Category.BackRequested+=()=>{if(_editing!=null){_editLine=null;ShowEditForm();return;}if(_bookingMode && Booking.BookingItems.Count>0)OpenBookingDraft();else if(_bookingMode)OpenBookingPicker();else Navigate("home");};
                WireRemoteBooking();
                WireRemoteSessions(api);
                Availability.UseApi(api);
                Availability.DetailRequested += ShowResourceDetail;
                RoomDetail.BackRequested += BackToAvailability;
                StaffDetail.BackRequested += BackToAvailability;
                WireRemoteBilling();
                Navigate("home"); return;
            }
            BillingNavButton.IsEnabled=false; BillingNavButton.ToolTip="Sign in to use live Billing.";
            CustomerList.ViewDetailRequested += id => LeaveCustomerEdit(() => OpenCustomerFromList(id));
            CustomerList.AddCustomerRequested += () => LeaveCustomerEdit(() => StartAddingCustomer(ShowAddCustomer));
            CustomerDirectory.CustomerSelected += item => LeaveCustomerEdit(() => ShowCustomerDetail(item.Id));
            CustomerDirectory.CancelRequested += () => Navigate("home");
            AddCustomer.CancelRequested += HideAddCustomer;
            AddCustomer.SaveRequested += ConfirmCustomerSave;
            AddCustomer.DeactivateRequested += ShowDeactivateCustomer;
            AddPet.SaveRequested += ConfirmPetSave;
            AddCustomer.UseCompactLayout(); AddPet.UseCompactLayout();
            CustomerDetail.AddPetRequested += id => LeaveCustomerEdit(() => ShowAddPet(id));
            CustomerDetail.EditCustomerRequested += c => LeaveCustomerEdit(() => ShowEditCustomer(c));
            CustomerDetail.PetRequested += p => LeaveCustomerEdit(() => ShowEditPet(p));
            CustomerDetail.DeactivateCustomerRequested += ShowDeactivateCustomer;
            AddPet.DeactivatePetRequested += ShowDeactivatePet;
            AddPet.CancelRequested += HideAddPet;

            Category.CategorySelected += ShowServiceCategory;
            Category.BackRequested += BackFromCategory;
            Service.BackRequested += () => BackToCategories_Click(this, new RoutedEventArgs());
            Service.ServiceSelected += ShowServiceDetail;
            ServiceDetail.CloseRequested += HideServiceDetail;

            Booking.SaveRequested += CreateBookingFromCart;
            Booking.AddServiceRequested += SelectPetBeforeServices;
            SelectPet.CancelRequested += BackFromBookingServices;
            Booking.CancelRequested += CancelDraft;
            BookingResult.CloseRequested += () => { _bookingMode = false; Navigate("home"); };
            BookingResult.ViewRequested += ShowBookingDetail;
            SelectPet.ConfirmRequested += OnPetSelected;
            SelectPet.SelectionChanged += () => BookingServices.IsEnabled=false;
            BookingServices.ServiceSelected += AddDemoBookingService;
            BookingServices.BackRequested += BackFromBookingServices;
            BookingResult.CheckInRequested += id => HandleBookingAction(id,"checkin");
            SelectOption.BackRequested += HideServiceDetail;
            SelectOption.ServiceChosen += AddServiceToBooking;
            Booking.AssignSessionRequested += ShowRoomStaff;
            RoomStaff.CancelRequested += ReturnToBooking;
            RoomStaff.Confirmed += FinishSession;
            BookingList.ViewRequested += ShowBookingDetail;
            BookingList.ActionRequested += HandleBookingAction;
            BookingDetail.BackRequested += () => OpenBookingManagement_Click(this,new RoutedEventArgs());
            BookingDetail.ActionRequested += HandleBookingAction;
            Availability.DetailRequested += ShowResourceDetail;
            RoomDetail.BackRequested += BackToAvailability;
            StaffDetail.BackRequested += BackToAvailability;
            SessionGroups.ViewRequested += ShowSessionGroupPreview;
            SessionGroupDetail.BackRequested += () => { if(_groupFromBooking) ShowBookingDetail(_groupId); else ShowSessionGroupList(); };
            SessionGroupDetail.SessionRequested += ShowSessionDetail;
            SessionDetail.BackRequested += () => ShowGroup(_groupId);
            SessionDetail.DialogRequested += ShowSessionDialog;
            SessionGroupDetail.DialogRequested += ShowSessionDialog;
            Navigate("home");
        }

        private void ShowRemoteConfirm(UserControl dialog, Action<Action> wireBack, Action<Action> wireConfirm, Func<System.Threading.Tasks.Task<long>> write)
        {
            DeactivateHost.Content=dialog; DeactivateHost.Visibility=Visibility.Visible;
            wireBack(() => { DeactivateHost.Content=null; DeactivateHost.Visibility=Visibility.Collapsed; });
            wireConfirm(() => RunRemoteWrite(write));
        }
        private async void RunRemoteWrite(Func<System.Threading.Tasks.Task<long>> write, Action? after = null, string? expectedAddress = null)
        {
            if (_api == null) return;
            var window=Window.GetWindow(this); if(window!=null) window.IsEnabled=false;
            bool saved=false;
            try {
                long id=await write(); saved=true;
                DeactivateHost.Content=null; DeactivateHost.Visibility=Visibility.Collapsed;
                AddCustomer.Visibility=AddPet.Visibility=CustomerDetail.Visibility=CustomerDirectory.Visibility=Visibility.Collapsed;
                Navigate("home");
                var customers=await _api.GetCustomersAsync();
                CustomerList.LoadApiCustomers(_api.Session.User.FullName,customers.Where(c=>c.Status=="ACTIVE").Select(c=>new CustomerListItem{Id=checked((int)c.Id),Name=c.FullName,Phone=c.Phone,PetCount=c.Pets?.Length ?? 0}));
                SetBookingCustomer(id > 0 ? checked((int)id) : null);
                if(id>0) { var profile=await _api.GetCustomerAsync(id); CustomerDetail.LoadApiCustomer(profile); CustomerDetail.Visibility=Visibility.Visible; Navigate("customers");
                    if (expectedAddress != null && profile.Address != expectedAddress) { MessageBox.Show("Customer saved, but the server did not return the requested Address. Check backend support.","Customer API"); return; } }
                after?.Invoke();
            } catch(Exception ex) { MessageBox.Show(saved ? "Saved on server; refresh failed. Reopen customer list. " + ex.Message : ex.Message,"Customer API"); }
            finally { if(window!=null) window.IsEnabled=true; }
        }
        private void ShowRemoteCustomerForm(CustomerDetailItem customer)
        { AddCustomer.LoadCustomer(customer,false); AddCustomer.EnableDeactivation(true); AddPet.Visibility=Visibility.Collapsed; AddCustomer.Visibility=Visibility.Visible; }
        private async void ShowRemoteCustomer(int id)
        {
            if (_api == null) return;
            var window = Window.GetWindow(this);
            if(window != null) window.IsEnabled=false;
            try {
                var profile=await _api.GetCustomerAsync(id);
                CustomerDetail.LoadApiCustomer(profile);
                SetBookingCustomer(id);
                CustomerDirectory.Visibility=AddCustomer.Visibility=AddPet.Visibility=Visibility.Collapsed;
                CustomerDetail.Visibility=Visibility.Visible; Navigate("customers");
            } catch(Exception ex) { MessageBox.Show(ex.Message,"Customer API"); }
            finally { if(window != null) window.IsEnabled=true; }
        }
        private void Navigate_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button { Tag: string page }) return;
            if (page != "bookings" && Booking.BookingItems.Count > 0 &&
                !LeaveBookingDraft("Discard the draft and leave Booking?")) return;
            LeaveCustomerEdit(() => NavigateFromMenu(sender,e,page));
        }
        private void NavigateFromMenu(object sender, RoutedEventArgs e, string page)
        {
            if (_api != null) {
                _scheduleSessionId=null; _handoffBooking=null; _handoffPlans.Clear(); _remotePickerBack=null;
                if(_editing!=null){EndEdit();remoteEditPet=null;_bookingMode=false;}
                if (page == "customers") { CustomerDirectory.LoadCustomers(CustomerList.Customers, showInactive:true); CustomerDirectory.Visibility=Visibility.Visible; CustomerDetail.Visibility=AddCustomer.Visibility=AddPet.Visibility=Visibility.Collapsed; Navigate("customers"); }
                else if(page=="services") { _bookingMode=false; _catalog?.OpenAll(); }
                else if(page=="bookings") OpenBookingPicker();
                else if(page=="bookinglist") { _bookingMode=false; RemoteBookingList(); }
                else if(page=="resources") { OpenAvailability(); }
                else if(page=="sessiongroups") { OpenRemoteGroups(); }
                else if(page=="billing") { _bookingMode=false; OpenRemoteBilling(); }
                else if(page=="home") Navigate("home");
                return;
            }
            if (_editing != null) { EndEdit(); _bookingMode = false; }
            // Clicking a main menu item should open its first screen, not a hidden child view.
            switch (page)
            {
                case "customers": OpenCustomers_Click(sender, e); break;
                case "services": _bookingMode = false; Service.LoadAllDemoServices(); Category.Visibility=ServiceDetails.Visibility=SelectOption.Visibility=Visibility.Collapsed; ServiceResults.Visibility=Visibility.Visible; Navigate("services"); break;
                case "sessiongroups": ShowSessionGroupList(); break;
                case "bookinglist": OpenBookingManagement_Click(sender,e); break;
                case "resources": OpenAvailability(); break;
                case "bookings": OpenBookingPicker(); break;
                case "home": _bookingMode = false; Navigate("home"); break;
                default: Navigate(page); break;
            }
        }

        private void Navigate(string page)
        {
            if (page != "billing") ClearBillingDialog();
            if (page != "sessiongroups") { SessionDialogHost.Content = null; SessionDialogHost.Visibility = Visibility.Collapsed; }
            if (page != "customers") { DeactivateHost.Content = null; DeactivateHost.Visibility = Visibility.Collapsed; }
            HomeSection.Visibility = Visibility.Collapsed;
            CustomersSection.Visibility = Visibility.Collapsed;
            ServicesSection.Visibility = Visibility.Collapsed;
            BookingsSection.Visibility = Visibility.Collapsed;
            ResourcesSection.Visibility = Visibility.Collapsed;
            BillingSection.Visibility = Visibility.Collapsed;
            SessionGroupsSection.Visibility = Visibility.Collapsed;

            (FrameworkElement section, Button nav) target = page switch
            {
                "customers" => (CustomersSection, CustomersNavButton),
                "services" => (ServicesSection, _editing != null ? BookingListNavButton : _bookingMode ? BookingsNavButton : ServicesNavButton),
                "bookings" => (BookingsSection, BookingsNavButton),
                "bookinglist" => (BookingsSection, BookingListNavButton),
                "resources" => (ResourcesSection, ResourcesNavButton),
                "sessiongroups" => (SessionGroupsSection, SessionGroupsNavButton),
                "billing" => (BillingSection, BillingNavButton),
                _ => (HomeSection, ClearNavButton),
            };
            target.section.Visibility = Visibility.Visible;
            foreach (Button b in new[] { CustomersNavButton, ServicesNavButton, BookingsNavButton,
                       BookingListNavButton, ResourcesNavButton, BillingNavButton, SessionGroupsNavButton })
                b.Background = b == target.nav ? ActiveBackground : NormalBackground;
            ScrollTop();
        }

        private void ScrollTop() => Dispatcher.BeginInvoke(
            new Action(() => ContentScroll.ScrollToTop()), DispatcherPriority.Loaded);

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            if (Window.GetWindow(this) is MainWindow main) { main.SignOut(); return; }
            new LoginViews().Show();
            Window.GetWindow(this)?.Close();
        }

        private void OpenCustomers_Click(object sender, RoutedEventArgs e)
        {
            CustomerDirectory.LoadCustomers(CustomerList.Customers, showInactive: true);
            CustomerDirectory.Visibility = Visibility.Visible;
            CustomerDetail.Visibility = AddCustomer.Visibility = AddPet.Visibility = Visibility.Collapsed;
            Navigate("customers");
        }
        private Window CreateDeactivateWindow(UserControl content)
        {
            var window = new Window
            {
                Owner = Window.GetWindow(this), Content = content, Width = 490, Height = 300,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize,
                AllowsTransparency = true, Background = Brushes.Transparent, ShowInTaskbar = false
            };
            window.PreviewKeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Escape) { e.Handled = true; window.Close(); } };
            return window;
        }

        private Action? _afterCustomerSave;
        private bool _customerSaveApproved;
        private string AskCustomerSave(bool leaving)
        {
            var dialog = new Animal_Spa.Components.SAVE_CUSTOMER(leaving);
            CreateDeactivateWindow(dialog).ShowDialog();
            return dialog.Choice;
        }
        private void LeaveCustomerEdit(Action next)
        {
            if (CustomersSection.Visibility != Visibility.Visible || AddCustomer.Visibility != Visibility.Visible) { LeavePetEdit(next); return; }
            if (!AddCustomer.HasChanges) { if (AddCustomer.Mode == "EDIT") AddCustomer.Visibility=Visibility.Collapsed; next(); return; }
            var choice = AskCustomerSave(true);
            if (choice == "Discard") { AddCustomer.Visibility=Visibility.Collapsed; next(); }
            else if (choice == "Save") {
                _afterCustomerSave=next; _customerSaveApproved=true;
                try { AddCustomer.RequestSave(); } finally { _customerSaveApproved=false; _afterCustomerSave=null; }
            }
        }
        private void ConfirmCustomerSave(CustomerDetailItem c)
        {
            if (!_customerSaveApproved && AskCustomerSave(false)!="Save") return;
            var next=_afterCustomerSave;
            if (_api != null) RunRemoteWrite(async () => { var result=await _api.SaveCustomerAsync(c); return result.Id; },next,c.Address);
            else { SaveCustomer(c); next?.Invoke(); }
        }
        private Action? _afterPetSave;
        private bool _petSaveApproved;
        private string AskPetSave(bool leaving)
        {
            var dialog = new Animal_Spa.Components.SAVE_PET(leaving);
            CreateDeactivateWindow(dialog).ShowDialog();
            return dialog.Choice;
        }
        private void LeavePetEdit(Action next)
        {
            if (CustomersSection.Visibility != Visibility.Visible || AddPet.Visibility != Visibility.Visible) { next(); return; }
            if (!AddPet.HasChanges) { if (AddPet.Mode == "EDIT") AddPet.Visibility=Visibility.Collapsed; next(); return; }
            var choice = AskPetSave(true);
            if (choice == "Discard") { AddPet.Visibility=Visibility.Collapsed; next(); }
            else if (choice == "Save") {
                _afterPetSave=next; _petSaveApproved=true;
                try { AddPet.RequestSave(); } finally { _petSaveApproved=false; _afterPetSave=null; }
            }
        }
        private void ConfirmPetSave(int id, PetDetailItem pet)
        {
            if (!_petSaveApproved && AskPetSave(false)!="Save") return;
            var next=_afterPetSave;
            if (_api != null) RunRemoteWrite(async () => { await _api.SavePetAsync(id,pet); return id; },next);
            else { SavePet(id,pet); next?.Invoke(); }
        }
        private void CloseDeactivate() { DeactivateHost.Content = null; DeactivateHost.Visibility = Visibility.Collapsed; }
        private void ShowAddCustomer()
        {
            CloseDeactivate(); CustomerDirectory.Visibility = Visibility.Collapsed;
            if (CustomerDetail.CurrentCustomerId is int id && !Animal_Spa.Common.ProfileStatusDemo.IsCustomerInactive(id)) CustomerDetail.Visibility = Visibility.Visible;
            else { var first = CustomerList.Customers.FirstOrDefault(c => !Animal_Spa.Common.ProfileStatusDemo.IsCustomerInactive(c.Id));
                if (first != null) { CustomerDetail.LoadCustomer(first.Id); CustomerDetail.Visibility = Visibility.Visible; }
                else CustomerDetail.Visibility = Visibility.Collapsed; }
            AddCustomer.PrepareForAdd(); AddPet.Visibility = Visibility.Collapsed; AddCustomer.Visibility = Visibility.Visible;
            Navigate("customers");
        }
        private void HideAddCustomer() { AddCustomer.Visibility = Visibility.Collapsed; if (CustomerDetail.Visibility != Visibility.Visible) Navigate("home"); }
        private void ShowEditCustomer(CustomerDetailItem customer)
        {
            ShowAddCustomer(); AddCustomer.LoadCustomer(customer, false);
            AddCustomer.EnableDeactivation(!Animal_Spa.Common.ProfileStatusDemo.IsCustomerInactive(customer.Id));
        }
        private void ShowEditPet(PetDetailItem pet)
        {
            if (CustomerDetail.CurrentCustomerId is int id && !Animal_Spa.Common.ProfileStatusDemo.IsCustomerInactive(id)) { ShowAddPet(id); AddPet.LoadPet(id, pet, false); AddPet.EnableDeactivation(!Animal_Spa.Common.ProfileStatusDemo.IsPetInactive(pet.Id) && !Animal_Spa.Common.ProfileStatusDemo.IsCustomerInactive(id)); }
        }
        private void ShowInlineDeactivate(UserControl dialog, Action confirm, Action<Action,Action> wire)
        {
            var profile = CustomerDetail.Visibility; var customer = AddCustomer.Visibility; var pet = AddPet.Visibility; var directory = CustomerDirectory.Visibility;
            CustomerDetail.Visibility = AddCustomer.Visibility = AddPet.Visibility = CustomerDirectory.Visibility = Visibility.Collapsed;
            DeactivateHost.Content = dialog; DeactivateHost.Visibility = Visibility.Visible;
            wire(() => { CloseDeactivate(); CustomerDetail.Visibility = profile; AddCustomer.Visibility = customer; AddPet.Visibility = pet; CustomerDirectory.Visibility = directory; },
                 () => { confirm(); CloseDeactivate(); Navigate("home"); });
            Navigate("customers");
        }
        private void ShowDeactivateCustomer(CustomerDetailItem customer)
        {
            if (Animal_Spa.Common.ProfileStatusDemo.IsCustomerInactive(customer.Id)) return;
            var dialog = new Animal_Spa.Components.DEACTIVATE_CUSTOMER(); dialog.LoadProfile(customer.Name);
            ShowInlineDeactivate(dialog, () => { Animal_Spa.Common.ProfileStatusDemo.DeactivateCustomer(customer.Id); RefreshCustomerList(customer); }, (cancel, confirm) => { dialog.CancelRequested += cancel; dialog.ConfirmRequested += confirm; });
        }
        private void ShowDeactivatePet(PetDetailItem pet)
        {
            if (CustomerDetail.CurrentCustomer is not { } customer || Animal_Spa.Common.ProfileStatusDemo.IsPetInactive(pet.Id)) return;
            var dialog = new Animal_Spa.Components.DEACTIVATE_PET(); dialog.LoadProfile(pet.Name);
            ShowInlineDeactivate(dialog, () => { Animal_Spa.Common.ProfileStatusDemo.DeactivatePet(pet.Id); RefreshCustomerList(customer); }, (cancel, confirm) => { dialog.CancelRequested += cancel; dialog.ConfirmRequested += confirm; });
        }
        private void RefreshCustomerList(CustomerDetailItem c)
        {
            var rows = CustomerList.Customers; var old = rows.FirstOrDefault(x => x.Id == c.Id);
            var row = new CustomerListItem { Id = c.Id, Name = c.Name, Phone = c.Phone, PetCount = c.Pets.Count(p => !Animal_Spa.Common.ProfileStatusDemo.IsPetInactive(p.Id)) };
            if (old == null) rows.Add(row); else rows[rows.IndexOf(old)] = row;
            SetBookingCustomer(CustomerList.SelectedCustomerId);
        }
        private void SaveCustomer(CustomerDetailItem c)
        {
            if (c.Id == 0) c.Id = CustomerList.Customers.Select(x => x.Id).DefaultIfEmpty(0).Max()+1;
            if (Animal_Spa.Common.ProfileStatusDemo.IsCustomerInactive(c.Id)) return;
            Animal_Spa.Components.CUSTOMER_DETAIL.SaveProfile(c); RefreshCustomerList(c); ShowCustomerDetail(c.Id);
        }
        private void SavePet(int id, PetDetailItem pet)
        {
            if (Animal_Spa.Common.ProfileStatusDemo.IsCustomerInactive(id) || Animal_Spa.Common.ProfileStatusDemo.IsPetInactive(pet.Id)) return;
            var c = Animal_Spa.Components.CUSTOMER_DETAIL.BuildMockCustomer(id);
            if (pet.Id == 0) { pet.Id = CustomerList.Customers.SelectMany(x => Animal_Spa.Components.CUSTOMER_DETAIL.BuildMockCustomer(x.Id).Pets).Select(x => x.Id).DefaultIfEmpty(0).Max()+1; c.Pets.Add(pet); }
            else { var index=c.Pets.FindIndex(p=>p.Id==pet.Id); if(index<0) return; c.Pets[index]=pet; }
            pet.AnimalIcon = "/Animal-Spa;component/Asset/animal/" + (pet.Type.Equals("Cat",StringComparison.OrdinalIgnoreCase) ? "CAT.png" : "DOG.png");
            Animal_Spa.Components.CUSTOMER_DETAIL.SaveProfile(c); RefreshCustomerList(c); ShowCustomerDetail(id);
        }
        private void ShowCustomerDetail(int customerId)
        {
            CloseDeactivate(); CustomerDirectory.Visibility = Visibility.Collapsed;
            CustomerDetail.LoadCustomer(customerId);
            SetBookingCustomer(customerId);
            if (Booking.BookingItems.Count == 0 && !HasValidPet() && Booking.SelectedCustomerId != customerId) { _selectedPet = null; Booking.ClearSchedule(); }
            if (Booking.BookingItems.Count == 0 && !HasValidPet()) Booking.SetCustomer(customerId, CustomerDetail.CurrentCustomerName);
            AddCustomer.Visibility = AddPet.Visibility = Visibility.Collapsed; CustomerDetail.Visibility = Visibility.Visible;
            Navigate("customers");
        }
        private void ShowAddPet(int customerId)
        {
            if (Animal_Spa.Common.ProfileStatusDemo.IsCustomerInactive(customerId)) return;
            CloseDeactivate(); CustomerDirectory.Visibility = Visibility.Collapsed; AddPet.PrepareForCustomer(customerId);
            CustomerDetail.Visibility = Visibility.Visible; AddCustomer.Visibility = Visibility.Collapsed; AddPet.Visibility = Visibility.Visible; Navigate("customers");
        }
        private void HideAddPet() { AddPet.Visibility = Visibility.Collapsed; CustomerDetail.Visibility = Visibility.Visible; Navigate("customers"); }

        private bool HasValidPet() => _selectedPet != null && _selectedPetCustomerId == Booking.SelectedCustomerId &&
            !Animal_Spa.Common.ProfileStatusDemo.IsPetInactive(_selectedPet.Id) &&
            !Animal_Spa.Common.ProfileStatusDemo.IsCustomerInactive(_selectedPetCustomerId);

        private void SelectPetBeforeServices()
        {
            _bookingMode = true;
            if (Booking.BookingItems.Count > 0 || HasValidPet())
            {
                if (HasValidPet()) { SelectPet.RestoreSelection(_selectedPet!.Id); ShowBookingServices(); }
                else MessageBox.Show("The selected profile is inactive. Cancel the draft before continuing.");
                return;
            }
            OpenBookingPicker();
        }

        private void BackFromCategory()
        {
            if (_editing != null) { ShowEditForm(); return; }
            if (!_bookingMode) { Navigate("home"); return; }
            if (Booking.BookingItems.Count > 0 && HasValidPet()) OpenBookingDraft();
            else { _selectedPet = null; OpenBookingPicker(); }
        }
        private bool ConfirmDiscardDraft(string question)
        {
            if (Booking.BookingItems.Count == 0) return true;
            var dialog = new Animal_Spa.Components.DISCARD_BOOKING_DIALOG();
            dialog.LoadDraft(question, Booking.SelectedCustomerName, _selectedPet?.Name ?? "—",
                Booking.BookingItems.Count);
            var window = CreateDeactivateWindow(dialog);
            dialog.CancelRequested += () => window.DialogResult = false;
            dialog.ConfirmRequested += () => window.DialogResult = true;
            return window.ShowDialog() == true;
        }

        private bool LeaveBookingDraft(string question)
        {
            if (!ConfirmDiscardDraft(question)) return false;
            Booking.ClearBooking();
            Booking.ClearSchedule();
            _selectedPet = null;
            _pickerCustomer = null;
            _bookingMode = false;
            return true;
        }

        private void CancelDraft()
        {
            if (LeaveBookingDraft("Discard this booking draft?")) Navigate("home");
        }

        private void OpenCustomerFromList(int id)
        {
            var question = Booking.SelectedCustomerId == id
                ? "Discard the draft and view this customer?"
                : "Discard the draft and change customer?";
            if (Booking.BookingItems.Count > 0 && !LeaveBookingDraft(question)) return;
            if (_api != null) ShowRemoteCustomer(id);
            else ShowCustomerDetail(id);
        }

        private void StartAddingCustomer(Action open)
        {
            if (Booking.BookingItems.Count == 0 ||
                LeaveBookingDraft("Discard the draft and add a customer?")) open();
        }

        private void HideBookingChildren()
        {
            BookingEditHost.Visibility = BookingDialogHost.Visibility = Visibility.Collapsed; BookingDialogHost.Content=null;
            Booking.Visibility = BookingList.Visibility = BookingDetail.Visibility = RoomStaff.Visibility = SelectPet.Visibility = BookingResult.Visibility = BookingServices.Visibility = PickerLayout.Visibility = Visibility.Collapsed;
        }

        private void OpenBookingDraft()
        {
            _bookingMode = true;
            HideBookingChildren();
            Booking.Visibility = Visibility.Visible;
            Booking.ShowCreateTab();
            Navigate("bookings");
        }

        private void SetBookingCustomer(int? id)
        {
            CustomerList.SelectCustomer(id);
            BookingsNavButton.IsEnabled = CustomerList.SelectedCustomerId.HasValue;
            BookingsNavButton.Opacity = BookingsNavButton.IsEnabled ? 1 : 0.5;
            BookingsNavButton.ToolTip = BookingsNavButton.IsEnabled ? null : "Select a customer first";
        }

        private async void OpenBookingPicker()
        {
            if (CustomerList.SelectedCustomerId is not int id) return;
            if (Booking.BookingItems.Count > 0 && Booking.SelectedCustomerId != id &&
                !ConfirmDiscardDraft("Discard the draft and change customer?")) return;

            if (_api == null)
                ShowPetPicker(Animal_Spa.Components.CUSTOMER_DETAIL.BuildMockCustomer(id));
            else
                await RemoteBookingRun(async () => ShowPetPicker(await _api.GetCustomerAsync(id)));
        }

        private void ShowPetPicker(CustomerDetailItem customer)
        {
            if (customer.Id != CustomerList.SelectedCustomerId) return;
            var previous = customer.Pets.FirstOrDefault(p => p.Id == _selectedPet?.Id && !p.IsInactive);
            if (Booking.SelectedCustomerId != customer.Id || previous == null ||
                previous.Type != _selectedPet?.Type || previous.Weight != _selectedPet?.Weight)
            {
                if (Booking.BookingItems.Count > 0 && Booking.SelectedCustomerId == customer.Id &&
                    !ConfirmDiscardDraft("Pet details changed. Discard the draft?")) return;
                Booking.ClearBooking();
                Booking.ClearSchedule();
                _selectedPet = null;
            }
            _bookingMode = true;
            _pickerCustomer = customer;
            HideBookingChildren();
            SelectPet.LoadCustomer(customer);
            if (_selectedPet != null && previous != null)
            {
                _selectedPet = previous;
                Booking.SetCustomer(customer.Id, customer.Name);
                Booking.SetPet(previous);
                SelectPet.RestoreSelection(previous.Id);
            }
            BookingServices.ClearBookingServices();
            BookingServices.IsEnabled = false;
            PickerLayout.Visibility = SelectPet.Visibility = BookingServices.Visibility = Visibility.Visible;
            Navigate("bookings");
        }

        private void OnPetSelected(PetDetailItem chosen)
        {
            var customer = _pickerCustomer;
            if (customer == null || Animal_Spa.Common.ProfileStatusDemo.IsCustomerInactive(customer.Id) || Animal_Spa.Common.ProfileStatusDemo.IsPetInactive(chosen.Id)) return;
            if (Booking.BookingItems.Count>0 && _selectedPet?.Id!=chosen.Id && !ConfirmDiscardDraft("Discard the draft and change pet?")) { SelectPet.RestoreSelection(_selectedPet!.Id); BookingServices.IsEnabled=true; return; }
            if (Booking.SelectedCustomerId != customer.Id || _selectedPet?.Id != chosen.Id) { Booking.ClearBooking(); Booking.ClearSchedule(); Booking.InitializeSchedule(customer.Phone); }
            Booking.SetCustomer(customer.Id, customer.Name);
            _selectedPet = chosen;
            _selectedPetCustomerId = customer.Id;
            Booking.SetPet(chosen);
            ShowBookingServices();
        }

        private void BackFromBookingServices() { if(Booking.BookingItems.Count>0) OpenBookingDraft(); else CancelDraft(); }
        private void ShowBookingServices() { HideBookingChildren(); PickerLayout.Visibility=SelectPet.Visibility=BookingServices.Visibility=Visibility.Visible; BookingServices.IsEnabled=true; if(_api==null){BookingServices.LoadAllDemoServices(); BookingServices.SetBookingMode();} Navigate("bookings"); }
        private void BackToCategories_Click(object sender, RoutedEventArgs e)
        {
            Service.SetDirectBrowse(false);
            Category.OpenOnCardClick = true;
            Service.OpenOnCardClick = true;
            SelectOption.Visibility = Visibility.Collapsed;
            Category.Visibility = Visibility.Visible;
            ServiceResults.Visibility = Visibility.Collapsed;
            ServiceDetails.Visibility = Visibility.Collapsed;
            Navigate("services");
        }

        private void BackToServices_Click(object sender, RoutedEventArgs e) => HideServiceDetail();

        private void ShowServiceCategory(string category)
        {
            SelectOption.Visibility = Visibility.Collapsed;
            Service.LoadCategory(category);
            Category.Visibility = Visibility.Collapsed;
            ServiceResults.Visibility = Visibility.Visible;
            ServiceDetails.Visibility = Visibility.Collapsed;
            Navigate("services");
        }

        private void ShowServiceDetail(string name, string description, string duration)
        {
            if (_editing != null) { var pet=EditPet(); if(pet==null){MessageBox.Show("Active registered pet required.");ShowEditForm();return;} SelectOption.LoadService(name,description,duration,pet,ServiceDetail.GetPricing(name)); Category.Visibility=ServiceResults.Visibility=ServiceDetails.Visibility=Visibility.Collapsed;SelectOption.Visibility=Visibility.Visible;Navigate("services");return; }
            ServiceDetail.LoadService(name, description, duration);
            Category.Visibility = Visibility.Collapsed;
            ServiceResults.Visibility = Visibility.Collapsed;
            ServiceDetails.Visibility = Visibility.Visible;
            Navigate("services");
        }

        private void HideServiceDetail()
        {
            if(_bookingMode && _editing==null && _selectedPet!=null){ShowBookingServices();return;}
            if (_editing != null && _editLine != null) { _editLine=null; ShowEditForm(); return; }
            SelectOption.Visibility = Visibility.Collapsed;
            Category.Visibility = Visibility.Collapsed;
            ServiceResults.Visibility = Visibility.Visible;
            ServiceDetails.Visibility = Visibility.Collapsed;
            Navigate("services");
        }

        private void AddDemoBookingService(string name, string description, string duration)
        {
            if (!HasValidPet()) return;
            var pet = _selectedPet!;
            if (!BookingPricing.TryWeight(pet.Weight, out var kg))
            {
                MessageBox.Show("Update the pet's weight before booking.");
                return;
            }
            string range = kg < 10 ? "Under 10kg" : "Over 10kg";
            if (!ServiceDetail.GetPricing(name).TryGetValue($"{pet.Type}|{range}", out var price))
            {
                MessageBox.Show("No matching price for this pet.");
                return;
            }
            AddServiceToBooking(new BookingServiceItem {
                ServiceName = name, Description = description, Duration = duration,
                AnimalType = pet.Type, Weight = range, PriceText = price,
                PriceValue = decimal.Parse(price.TrimEnd('đ'), System.Globalization.CultureInfo.GetCultureInfo("vi-VN"))
            });
        }

        private void AddServiceToBooking(BookingServiceItem item)
        {
            if (_editing != null && _editForm != null) { if (_editLine != null) { int index=_editForm.BookingItems.IndexOf(_editLine); if(index>=0) _editForm.BookingItems[index]=item; } else _editForm.AddService(item); _editLine=null; ShowEditForm(); return; }
            if (!HasValidPet()) { SelectPetBeforeServices(); return; }
            if (!string.Equals(item.AnimalType, _selectedPet!.Type, StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show("Choose a pricing option matching the selected pet species.");
                return;
            }
            if(Booking.BookingItems.Any(x=>x.ServiceName==item.ServiceName && x.Weight==item.Weight && x.AnimalType==item.AnimalType)){MessageBox.Show("This option is already in the booking.");return;}
            HideBookingChildren();
            Booking.AddService(item);
            Booking.ShowCreateTab();
            RoomStaff.Visibility = Visibility.Collapsed;
            Booking.Visibility = Visibility.Visible;
            Navigate("bookings");
        }

        private void OpenBookingManagement_Click(object sender, RoutedEventArgs e)
        {
            HideBookingChildren();
            BookingList.Visibility = Visibility.Visible;
            BookingList.Refresh();
            Navigate("bookinglist");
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
                var result = BookingResult;
                result.LoadBooking(created);
                BookingList.Refresh();
                HideBookingChildren();
                result.Visibility = Visibility.Visible;
                _bookingMode = false;
                Navigate("bookings");
            }
            catch (Exception ex) when (ex is BookingWorkflowException ||
                ex is IOException || ex is UnauthorizedAccessException)
            {
                MessageBox.Show(ex.Message, "Không thể tạo booking",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OpenAvailability()
        {
            _bookingMode = false;
            BackToAvailability();
            Availability.Refresh();
        }

        private void ShowResourceDetail(ResourceAvailabilityItem item)
        {
            if(_api!=null&&_scheduleSessionId.HasValue){ChooseRemoteSchedule(item);return;}
            if (item.IsStaff) StaffDetail.LoadResource(item);
            else RoomDetail.LoadResource(item);
            Availability.Visibility = Visibility.Collapsed;
            RoomDetail.Visibility = item.IsStaff ? Visibility.Collapsed : Visibility.Visible;
            StaffDetail.Visibility = item.IsStaff ? Visibility.Visible : Visibility.Collapsed;
            Navigate("resources");
        }

        private void BackToAvailability()
        {
            RoomDetail.Visibility = StaffDetail.Visibility = Visibility.Collapsed;
            Availability.Visibility = Visibility.Visible;
            // Keep the existing query, filters and cards when returning from detail.
            Navigate("resources");
        }

        private void ShowRoomStaff(long bookingId)
        {
            try
            {
                // Prepare first: a failure must not hide BOOKING.
                RoomStaff.PrepareBooking(bookingId);
                _activeBookingId = bookingId;
                HideBookingChildren();
                RoomStaff.Visibility = Visibility.Visible;
                Navigate("bookinglist");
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
                HideBookingChildren();
                BookingDetail.Visibility=Visibility.Visible; Navigate("bookinglist");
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
                    var dialog=new Animal_Spa.Components.CHECK_IN_DIALOG(); dialog.LoadBooking(b);
                    ShowBookingDialog(dialog,id,()=>store.Confirm(id), (back,confirm)=>{dialog.CancelRequested+=back;dialog.ConfirmRequested+=confirm;});
                } else if(action=="cancel") {
                    var dialog=new Animal_Spa.Components.CANCEL_BOOKING_DIALOG(); dialog.LoadBooking(b);
                    ShowBookingDialog(dialog,id,()=>store.Cancel(id), (back,confirm)=>{dialog.CancelRequested+=back;dialog.ConfirmRequested+=confirm;});
                } else if(action=="edit" || action=="services") EditBookingFields(b);

            } catch(Exception ex) { MessageBox.Show(ex.Message,"Booking",MessageBoxButton.OK,MessageBoxImage.Warning); }
        }

        private void ShowSessionDialog(UserControl dialog, Action<Action> onBack)
        {
            bool fromList = SessionGroups.Visibility == Visibility.Visible;
            bool fromDetail = SessionDetail.Visibility == Visibility.Visible;
            SessionGroups.Visibility = SessionGroupDetail.Visibility = SessionDetail.Visibility = Visibility.Collapsed;
            SessionDialogHost.Content = dialog;
            SessionDialogHost.Visibility = Visibility.Visible;
            onBack(() => {
                if (!ReferenceEquals(SessionDialogHost.Content, dialog)) return;
                SessionDialogHost.Content = null; SessionDialogHost.Visibility = Visibility.Collapsed;
                if (fromList) SessionGroups.Visibility = Visibility.Visible;
                else if (fromDetail) SessionDetail.Visibility = Visibility.Visible;
                else SessionGroupDetail.Visibility = Visibility.Visible;
                ScrollTop();
            });
            ScrollTop();
        }
        private void ClearSessionDialog() { SessionDialogHost.Content = null; SessionDialogHost.Visibility = Visibility.Collapsed; }
        private long _groupId;
        private bool _groupFromBooking;
        private void ShowSessionGroupList(){
            ClearSessionDialog(); _groupFromBooking=false; SessionGroupDetail.Visibility=SessionDetail.Visibility=Visibility.Collapsed;
            SessionGroups.Visibility=Visibility.Visible; Navigate("sessiongroups"); SessionGroups.Refresh();
        }
        private void ShowSessionGroupPreview(long id){_groupFromBooking=false;ShowGroup(id);}
        private void ShowGroup(long id){
            try { ClearSessionDialog(); SessionGroupDetail.LoadGroup(id);_groupId=id;SessionGroups.Visibility=SessionDetail.Visibility=Visibility.Collapsed;SessionGroupDetail.Visibility=Visibility.Visible;Navigate("sessiongroups"); }
            catch(Exception ex){MessageBox.Show(ex.Message);}
        }
        private void ShowSessionDetail(long id){
            try { ClearSessionDialog(); SessionDetail.LoadSession(id);SessionGroupDetail.Visibility=SessionGroups.Visibility=Visibility.Collapsed;SessionDetail.Visibility=Visibility.Visible;ScrollTop(); }
            catch(Exception ex){MessageBox.Show(ex.Message);}
        }

        private void ShowBookingDialog(UserControl dialog,long id,Action commit,Action<Action,Action> wire)
        {
            HideBookingChildren(); BookingDialogHost.Content=dialog; BookingDialogHost.Visibility=Visibility.Visible; Navigate("bookinglist");
            wire(()=>ShowBookingDetail(id),()=>{try{commit();BookingList.Refresh();ShowBookingDetail(id);}catch(Exception ex){MessageBox.Show(ex.Message);}});
        }
        private void ShowEditForm()
        {
            HideBookingChildren(); BookingEditHost.Content=_editForm; BookingEditHost.Visibility=Visibility.Visible; Navigate("bookinglist");
        }
        private void EditBookingFields(ReceptionistBooking b)
        {
            EndEdit(); _editing=b; _bookingMode=true;
            _editForm=new Animal_Spa.Components.BOOKING(); _editForm.LoadForEdit(b);
            _editForm.CancelRequested+=()=>{EndEdit();_bookingMode=false;ShowBookingDetail(b.Id);};
            _editForm.AddServiceRequested+=()=>{if(EditPet()==null){MessageBox.Show("Active registered pet required.");return;} _editLine=null;BackToCategories_Click(this,new RoutedEventArgs());};
            _editForm.EditOptionRequested+=line=>PickServiceForEdit(line);
            _editForm.SaveRequested+=()=>{
                try {
                    if(_editForm==null || ! _editForm.TryGetSchedule(out _,out var time,out var note,out var error,true)){MessageBox.Show("Enter valid booking date and time.");return;}
                    // Preserve seconds of an unchanged historical appointment.
                    if(time.LocalDateTime.ToString("yyyy-MM-dd HH:mm")==b.BookingTime.LocalDateTime.ToString("yyyy-MM-dd HH:mm"))time=b.BookingTime;
                    var lines=_editForm.BookingItems.Select(i=>new BookingLine{ServiceName=i.ServiceName,DurationMinutes=ParseDuration(i.Duration),UnitPrice=i.PriceValue,AnimalType=i.AnimalType,WeightRange=i.Weight}).ToList();
                    BookingWorkflowStore.Current.UpdatePending(b.Id,time,_editForm.ContactPhone,note,lines);
                    EndEdit(); _bookingMode=false; BookingList.Refresh(); ShowBookingDetail(b.Id);
                }catch(Exception ex){MessageBox.Show(ex.Message);}
            }; ShowEditForm();
        }
        private void PickServiceForEdit(BookingServiceItem line)
        {
            var pet=EditPet(); if(pet==null){MessageBox.Show("Active registered pet required.");return;}
            _editLine=line; SelectOption.LoadService(line.ServiceName,line.Description,line.Duration,pet,ServiceDetail.GetPricing(line.ServiceName),line);
            Category.Visibility=ServiceResults.Visibility=ServiceDetails.Visibility=Visibility.Collapsed;SelectOption.Visibility=Visibility.Visible;Navigate("services");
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

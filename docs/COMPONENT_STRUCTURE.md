# Component structure update
Source of truth: user-provided Animal-Spa(1).zip.
All nine UserControls remain directly in Components/ with uppercase names, paired NAME.xaml and NAME.cs files. BOOKING.Workflow.cs remains a partial class in the same folder. Namespace is Animal_Spa.Components; dashboard XAML aliases and static checks use the same namespace. Existing dashboard names and behavior remain unchanged. SDK-style WPF project automatically includes XAML and C# files regardless of code-behind filename; no explicit Compile/Page entries were necessary.
Static checks: DashboardStaticCheck.py, PdfComponentStaticCheck.py, FormComponentStaticCheck.py passed. Windows build/runtime not verified. Original upload image and workflow retained.
Distribution archive excludes .git and macOS metadata; use original repository for history.

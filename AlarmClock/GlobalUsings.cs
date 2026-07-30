// Resolve WPF vs WinForms name clashes (UseWPF + UseWindowsForms).
// Note: do not alias Color — TrayIconService needs System.Drawing.Color.
global using Application = System.Windows.Application;
global using MessageBox = System.Windows.MessageBox;
global using MessageBoxButton = System.Windows.MessageBoxButton;
global using MessageBoxImage = System.Windows.MessageBoxImage;
global using MessageBoxResult = System.Windows.MessageBoxResult;
global using UserControl = System.Windows.Controls.UserControl;
global using Point = System.Windows.Point;

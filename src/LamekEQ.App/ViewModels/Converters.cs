using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace LamekEQ.App.ViewModels;

public static class Converters
{
    /// <summary>true → Collapsed, false → Visible.</summary>
    public static IValueConverter InverseBoolToVis { get; } = new Lambda(v => v is true ? Visibility.Collapsed : Visibility.Visible);

    /// <summary>bool ↔ !bool, both ways.</summary>
    public static IValueConverter InverseBool { get; } = new TwoWayLambda(v => v is not true, v => v is not true);

    /// <summary>Card id → its content template ("Card.&lt;Id&gt;" in Cards.xaml).</summary>
    public static IValueConverter CardTemplate { get; } = new Lambda(v =>
        (object?)System.Windows.Application.Current.TryFindResource("Card." + v) ?? DependencyProperty.UnsetValue);

    /// <summary>Non-null → true.</summary>
    public static IValueConverter NotNull { get; } = new Lambda(v => v is not null);

    /// <summary>Non-null → Visible, null → Collapsed.</summary>
    public static IValueConverter NotNullToVisible { get; } = new Lambda(v => v is not null ? Visibility.Visible : Visibility.Collapsed);
    public static IValueConverter NotEmptyToVisible { get; } = new Lambda(v => v is string { Length: > 0 } ? Visibility.Visible : Visibility.Collapsed);

    /// <summary>[ApoInstalled, ApoAttached?] → Visible only when APO is installed but known to be absent on the device.</summary>
    public static IMultiValueConverter NotAttachedBanner { get; } = new MultiLambda(v =>
        v.Length == 2 && v[0] is true && v[1] is false ? Visibility.Visible : Visibility.Collapsed);

    private sealed class Lambda(Func<object?, object> f) : IValueConverter
    {
        public object Convert(object? value, Type t, object? p, CultureInfo c) => f(value);
        public object ConvertBack(object? value, Type t, object? p, CultureInfo c) => throw new NotSupportedException();
    }

    private sealed class TwoWayLambda(Func<object?, object> to, Func<object?, object> back) : IValueConverter
    {
        public object Convert(object? value, Type t, object? p, CultureInfo c) => to(value);
        public object ConvertBack(object? value, Type t, object? p, CultureInfo c) => back(value);
    }

    private sealed class MultiLambda(Func<object?[], object> f) : IMultiValueConverter
    {
        public object Convert(object?[] values, Type t, object? p, CultureInfo c) => f(values);
        public object[] ConvertBack(object? value, Type[] t, object? p, CultureInfo c) => throw new NotSupportedException();
    }
}

using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace FeederVisionPlacer.App.Converters;

/// <summary>
/// Bool值转颜色转换器
/// </summary>
public class BoolToColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is bool b && b)
            return new SolidColorBrush(Color.FromRgb(0x4C, 0xAF, 0x50)); // 绿色
        return new SolidColorBrush(Color.FromRgb(0xC6, 0x28, 0x28)); // 红色
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

/// <summary>
/// Bool值转料盘格子文本
/// </summary>
public class BoolToCellTextConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is bool b && b)
            return "●";
        return "";
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

/// <summary>
/// 偏移转换器 - 用于Canvas定位 (X + offset)
/// </summary>
public class OffsetConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is double d && parameter is string s && double.TryParse(s, out var offset))
            return d + offset;
        return value ?? 0.0;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

/// <summary>
/// 居中偏移转换器 - 用于Canvas定位 (value + offset)，将元素中心对齐到指定点
/// 参数格式: "offset" 或 "offset:size" (size为元素尺寸，用于自动居中)
/// </summary>
public class CenterOffsetConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is double d && parameter is string s)
        {
            // 支持 "offset" 或 "offset:size" 格式
            var parts = s.Split(':');
            if (parts.Length >= 1 && double.TryParse(parts[0], out var offset))
            {
                // 如果提供了元素尺寸，自动计算居中偏移
                if (parts.Length >= 2 && double.TryParse(parts[1], out var elementSize))
                {
                    return d - elementSize / 2.0 + offset;
                }
                return d + offset;
            }
        }
        return value ?? 0.0;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;

namespace Mimeo.DynamicUI.Extensions
{
    public static class PropertyInfoExtensions
    {
        public static (int? Min, int? Max) GetIntRangeBounds(this PropertyInfo? property)
            => GetRangeBounds(property, ConvertToInt);

        public static (decimal? Min, decimal? Max) GetDecimalRangeBounds(this PropertyInfo? property)
            => GetRangeBounds(property, ConvertToDecimal);

        private static (T? Min, T? Max) GetRangeBounds<T>(PropertyInfo? property, Func<object?, T?> converter) where T : struct
        {
            var rangeAttribute = property?.GetCustomAttribute<RangeAttribute>();
            if (rangeAttribute == null)
            {
                return (null, null);
            }

            return (converter(rangeAttribute.Minimum), converter(rangeAttribute.Maximum));
        }

        private static int? ConvertToInt(object? bound) => ConvertRangeBound(
            bound,
            int.MinValue,
            int.MaxValue,
            int.MinValue,
            int.MaxValue,
            d => (int)d,
            s => (int.TryParse(s, CultureInfo.InvariantCulture, out var parsed), parsed),
            c => c.ToInt32(CultureInfo.InvariantCulture));

        private static decimal? ConvertToDecimal(object? bound) => ConvertRangeBound(
            bound,
            (double)decimal.MinValue,
            (double)decimal.MaxValue,
            decimal.MinValue,
            decimal.MaxValue,
            d => (decimal)d,
            s => (decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed), parsed),
            c => c.ToDecimal(CultureInfo.InvariantCulture));

        private static T? ConvertRangeBound<T>(
            object? bound,
            double minDouble,
            double maxDouble,
            T minValue,
            T maxValue,
            Func<double, T> fromDouble,
            Func<string, (bool Success, T Value)> tryParse,
            Func<IConvertible, T> fromConvertible) where T : struct
        {
            if (bound is T typedValue)
            {
                return typedValue;
            }

            if (bound is double doubleValue)
            {
                if (double.IsNaN(doubleValue))
                {
                    return null;
                }
                if (doubleValue <= minDouble)
                {
                    return minValue;
                }
                if (doubleValue >= maxDouble)
                {
                    return maxValue;
                }
                try
                {
                    return fromDouble(doubleValue);
                }
                catch (OverflowException)
                {
                    return doubleValue < 0 ? minValue : maxValue;
                }
            }

            if (bound is string strValue)
            {
                var (success, parsed) = tryParse(strValue);
                if (success)
                {
                    return parsed;
                }
            }

            if (bound is IConvertible convertible)
            {
                try
                {
                    return fromConvertible(convertible);
                }
                catch
                {
                    return null;
                }
            }

            return null;
        }
    }
}

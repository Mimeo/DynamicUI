using Microsoft.Extensions.Localization;
using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using System.Reflection;

namespace Mimeo.DynamicUI.Extensions
{
    public static class StringLocalizerExtensions
    {
        public static string GetPropertyNameKey(Type? classType, string propertyName)
        {
            var className = classType?.IsGenericType == true
                ? classType.GetGenericTypeDefinition().Name.Split('`')[0]
                : classType?.Name;
            var langKey = (!string.IsNullOrEmpty(className) ? $"{className}_{propertyName}" : $"{propertyName}").ToLower();
            return langKey;
        }

        public static string GetPropertyNameKey(Expression<Func<object?>> expression)
        {
            var property = expression.GetSelectedProperty();
            return GetPropertyNameKey(property.ReflectedType, property.Name);
        }

        public static string GetPropertyNameKey<TObject>(Expression<Func<TObject, object?>> expression)
        {
            var property = expression.GetSelectedProperty();
            var propertyName = property.Name;
            var className = typeof(TObject).Name;
            var langKey = $"{className}_{propertyName}".ToLower();
            return langKey;
        }

        public static string GetPropertyName<TObject>(this IStringLocalizer stringLocalizer, Expression<Func<TObject, object?>> expression)
        {
            var langKey = GetPropertyNameKey(expression);
            return GetPropertyName(stringLocalizer, langKey, expression.GetSelectedProperty());
        }

        public static string GetPropertyName(this IStringLocalizer stringLocalizer, Expression<Func<object?>> expression)
        {
            var langKey = GetPropertyNameKey(expression);
            return GetPropertyName(stringLocalizer, langKey, expression.GetSelectedProperty());
        }

        public static string GetPropertyName(this IStringLocalizer stringLocalizer, FormFieldDefinition formFieldDefinition)
        {
            return GetPropertyName(stringLocalizer, formFieldDefinition.LanguageKey, formFieldDefinition.Property);
        }

        public static string GetPropertyDescription(this IStringLocalizer stringLocalizer, FormFieldDefinition formFieldDefinition)
        {
            return GetPropertyDescription(stringLocalizer, formFieldDefinition.LanguageKey, formFieldDefinition.Property);
        }

        public static string GetPropertyDescription(this IStringLocalizer stringLocalizer, Expression<Func<object?>> expression)
        {
            return GetPropertyDescription(stringLocalizer, GetPropertyNameKey(expression), expression.GetSelectedProperty());
        }

        private static string GetPropertyName(IStringLocalizer stringLocalizer, string langKey, PropertyInfo? property)
        {
            var translated = stringLocalizer[langKey];
            if (!translated.ResourceNotFound && translated.Value != langKey)
            {
                return translated.Value;
            }

            return property?.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? translated.Value;
        }

        private static string GetPropertyDescription(IStringLocalizer stringLocalizer, string langKey, PropertyInfo? property)
        {
            var descKey = langKey + "_desc";
            var translated = stringLocalizer[descKey];
            if (!translated.ResourceNotFound && translated.Value != descKey)
            {
                return translated.Value;
            }

            // Unlike the name, we only want to display the description if one's defined
            return property?.GetCustomAttribute<DisplayAttribute>()?.GetDescription() ?? "";
        }
    }
}

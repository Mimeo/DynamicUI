using System.Linq.Expressions;

namespace Mimeo.DynamicUI
{
    /// <summary>
    /// A form field whose UI will be implemented by the client application
    /// </summary>
    public class CustomFormFieldDefinition : FormFieldDefinition
    {
        public CustomFormFieldDefinition(Expression<Func<object?>> @for) : base(FormFieldType.Custom, @for)
        {
        }

        public CustomFormFieldDefinition(Expression<Func<object?>> @for, string? customKey) : base(FormFieldType.Custom, @for)
        {
            CustomKey = customKey;
        }

        /// <summary>
        /// An optional key used to look up the custom control in <c>CustomFormFieldTypes</c>.
        /// Defaults to <see cref="FormFieldDefinition.LanguageKey"/> if not set.
        /// </summary>
        public string? CustomKey { get; set; }
    }
}

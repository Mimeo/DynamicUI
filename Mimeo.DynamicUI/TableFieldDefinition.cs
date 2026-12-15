using Mimeo.DynamicUI.Extensions;
using System.Linq.Expressions;

namespace Mimeo.DynamicUI
{
    public class TableFieldDefinition : ListFieldDefinition<ViewModel>
    {
        public TableFieldDefinition(Expression<Func<List<ViewModel>>> @for)
            : base(FormFieldType.Table, @for)
        {
        }

        public TableFieldDefinition(Expression<Func<IEnumerable<ViewModel>>> @for)
            : base(FormFieldType.Table, LinqExtensions.Cast<IEnumerable<ViewModel>, object?>(@for))
        {
        }

        internal TableFieldDefinition(Expression<Func<object?>> @for)
            : base(FormFieldType.Table, @for)
        {
        }

        public static TableFieldDefinition Create<TViewModel>(Expression<Func<List<TViewModel>>> @for)
            where TViewModel : ViewModel
        {
            return new TableFieldDefinition(LinqExtensions.Cast<List<TViewModel>, object?>(@for));
        }

        public TableEditMode EditMode { get; set; }

        protected override void ValidateFormFieldType(FormFieldType formFieldType)
        {
            switch (formFieldType)
            {
                case FormFieldType.Table:
                    break;
                default:
                    throw new ArgumentException("formFieldType must be Table", nameof(formFieldType));
            }
        }
    }
}

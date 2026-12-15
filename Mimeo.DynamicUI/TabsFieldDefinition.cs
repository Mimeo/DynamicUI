using System.Linq.Expressions;

namespace Mimeo.DynamicUI
{
    public class TabsFieldDefinition : ListFieldDefinition<ViewModel>
    {
        public TabsFieldDefinition(Expression<Func<List<ViewModel>>> @for) : base(FormFieldType.Tabs, @for)
        {
        }

        public TabPositionValue TabPosition { get; set; } = TabPositionValue.Top;

        protected override void ValidateFormFieldType(FormFieldType formFieldType)
        {
            switch (formFieldType)
            {
                case FormFieldType.Tabs:
                    break;
                default:
                    throw new ArgumentException("formFieldType must be Tabs", nameof(formFieldType));
            }
        }

        public enum TabPositionValue
        {
            Top,
            TopRight,
            Bottom,
            BottomRight,
            Left,
            Right
        }
    }
}

using Mimeo.DynamicUI.Extensions;
using System.Linq.Expressions;

namespace Mimeo.DynamicUI
{
    public class IntegerFieldDefinition : FormFieldDefinition
    {
        public IntegerFieldDefinition(Expression<Func<int?>> @for)
            : base(FormFieldType.Integer, LinqExtensions.Cast<int?, object?>(@for))
        {
            (_rangeMin, _rangeMax) = @for.GetIntRangeBounds();
        }

        public IntegerFieldDefinition(Expression<Func<int>> @for)
            : base(FormFieldType.Integer, LinqExtensions.Cast<int, object?>(@for))
        {
            (_rangeMin, _rangeMax) = @for.GetIntRangeBounds();
        }

        public int? Min
        {
            get => _min ?? _rangeMin;
            set => _min = value;
        }
        private int? _min;
        private readonly int? _rangeMin;

        public int? Max
        {
            get => _max ?? _rangeMax;
            set => _max = value;
        }
        private int? _max;
        private readonly int? _rangeMax;
    }
}

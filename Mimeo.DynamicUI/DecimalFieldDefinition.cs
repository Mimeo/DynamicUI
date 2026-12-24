using Mimeo.DynamicUI.Extensions;
using System.Linq.Expressions;

namespace Mimeo.DynamicUI
{
    public class DecimalFieldDefinition : FormFieldDefinition
    {
        public DecimalFieldDefinition(Expression<Func<decimal?>> @for)
            : base(FormFieldType.Decimal, LinqExtensions.Cast<decimal?, object?>(@for))
        {
            (_rangeMin, _rangeMax) = @for.GetDecimalRangeBounds();
        }

        public DecimalFieldDefinition(Expression<Func<decimal>> @for)
            : base(FormFieldType.Decimal, LinqExtensions.Cast<decimal, object?>(@for))
        {
            (_rangeMin, _rangeMax) = @for.GetDecimalRangeBounds();
        }

        public int? DecimalPlaces { get; set; }

        public decimal? Min
        {
            get => _min ?? _rangeMin;
            set => _min = value;
        }
        private decimal? _min;
        private readonly decimal? _rangeMin;

        public decimal? Max
        {
            get => _max ?? _rangeMax;
            set => _max = value;
        }
        private decimal? _max;
        private readonly decimal? _rangeMax;
    }
}

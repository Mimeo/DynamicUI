using Mimeo.DynamicUI.Extensions;
using System.Linq.Expressions;

namespace Mimeo.DynamicUI
{
    public interface IListFieldDefinition
    {
        object? CreateNewItem();
    }

    public class ListFieldDefinition<T> : FormFieldDefinition, IListFieldDefinition
    {
        [Obsolete("Use overload with FormFieldType instead")]
        public ListFieldDefinition(Expression<Func<List<T>>> @for)
            : base(FormFieldType.List, LinqExtensions.Cast<List<T>, object?>(@for))
        {
        }

        public ListFieldDefinition(FormFieldType formFieldType, Expression<Func<List<T>>> @for)
            : base(formFieldType, LinqExtensions.Cast<List<T>, object?>(@for))
        {
            ValidateFormFieldType(formFieldType);
        }

        protected ListFieldDefinition(FormFieldType formFieldType, Expression<Func<object?>> @for)
            : base(formFieldType, @for)
        {
            ValidateFormFieldType(formFieldType);
        }

        protected virtual void ValidateFormFieldType(FormFieldType formFieldType)
        {
            switch (formFieldType)
            {
                case FormFieldType.Table:
                case FormFieldType.SectionList:
                case FormFieldType.ReorderableSectionList:
                    break;
                default:
                    throw new ArgumentException("formFieldType must be Table, SectionList, or ReorderableSectionList", nameof(formFieldType));
            }
        }

        public FormFieldType? ItemFormFieldType { get; set; }

        public Func<T>? NewItemCreator { get; set; }

        [Obsolete("Differentiate using FormFieldType instead")]
        public ListFieldPresentationMode PresentationMode
        {
            get => _presentationMode;
            set
            {
                _presentationMode = value;
                if (_presentationMode == ListFieldPresentationMode.Table)
                {
                    this.Type = FormFieldType.Table;
                }
                else if (_presentationMode == ListFieldPresentationMode.SectionList)
                {
                    this.Type = FormFieldType.SectionList;
                }
                else if (_presentationMode == ListFieldPresentationMode.ReorderableSectionList)
                {
                    this.Type = FormFieldType.ReorderableSectionList;
                }
            }
        }

        [Obsolete("Differentiate using FormFieldType instead")]
        private ListFieldPresentationMode _presentationMode = ListFieldPresentationMode.Table;

        /// <summary>
        /// For use with <see cref="FormFieldType.SectionList"/>, <see cref="FormFieldType.ReorderableSectionList"/>, or <see cref="FormFieldType.Tabs"/>,
        /// a form field that displays as the header of the section or tab
        /// </summary>
        [Obsolete("Inherit SectionViewModel and override GetHeaderFormField or GetHeaderName instead")]
        public Func<T, FormFieldDefinition>? HeaderField { get; set; }

        public FormFieldType GetItemFormFieldType()
        {
            return ItemFormFieldType ?? DetermineFormFieldType(typeof(T));
        }

        public T CreateNewItem()
        {
            if (NewItemCreator != null)
            {
                return NewItemCreator();
            }

            var itemType = PropertyType.IsGenericType ? PropertyType.GetGenericArguments()[0] : typeof(T);
            if (itemType == typeof(string))
            {
                return (T)(object)string.Empty;
            }

            return (T)Activator.CreateInstance(itemType)!;
        }

        object? IListFieldDefinition.CreateNewItem() => CreateNewItem();
    }

    [Obsolete("Differentiate using FormFieldType instead")]
    public enum ListFieldPresentationMode
    {
        Table,
        SectionList,
        ReorderableSectionList
    }
}

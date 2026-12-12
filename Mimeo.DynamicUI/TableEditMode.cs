namespace Mimeo.DynamicUI
{
    public enum TableEditMode
    {
        Unspecified = 0,

        /// <summary>
        /// A table with all fields directly editable is used.
        /// </summary>
        FullInline,

        /// <summary>
        /// A table showing all values read-only, and an edit button allows inline editing of one item at a time.
        /// </summary>
        IndividualInline,

        /// <summary>
        /// A table shows all values read-only, and an edit button opens a modal to edit with more detail.
        /// </summary>
        Dialog
    }
}

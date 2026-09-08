using System;
using UnityEngine;

namespace CircuiTrain.UI.Style
{
    /// <summary>
    /// Marks a serialized reference that is allowed to be left unassigned.
    ///
    /// <para>
    /// The shell's scene validator flags every null object reference on a <c>CircuiTrain.UI</c>
    /// component, because a forgotten reference shows up at runtime as a silently dead widget. Some
    /// references genuinely are optional though — a progress bar with no caption, a row with no
    /// badge — and those would otherwise report as failures forever. Marking them here keeps the
    /// validator's signal honest instead of training everyone to ignore it.
    /// </para>
    /// </summary>
    [AttributeUsage(AttributeTargets.Field, Inherited = true, AllowMultiple = false)]
    public sealed class OptionalReferenceAttribute : PropertyAttribute
    {
        /// <summary>Why this reference may be absent, shown in the validator's summary.</summary>
        public string Reason { get; }

        /// <param name="reason">Short explanation, e.g. "bars without a caption leave this null".</param>
        public OptionalReferenceAttribute(string reason = null)
        {
            Reason = reason;
        }
    }
}
